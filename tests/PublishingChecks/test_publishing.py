"""Offline checks for release gating and the set of packages sent to NuGet."""
from pathlib import Path
import importlib.util
import os
import io
import json
import sys
from unittest.mock import patch
import urllib.error
import subprocess
import tempfile
import unittest
import zipfile

ROOT = Path(__file__).resolve().parents[2]
spec = importlib.util.spec_from_file_location('release', ROOT / 'tools/prepare_nuget_release.py')
release = importlib.util.module_from_spec(spec)
spec.loader.exec_module(release)
sys.path.insert(0, str(ROOT / 'tools'))
import publish_nuget_release as publisher


class PublishGateChecks(unittest.TestCase):
    def decide(self, event, ref='refs/heads/main', manual='', auto=''):
        workflow = (ROOT / '.github/workflows/verify-nuget.yml').read_text()
        gate = workflow.split('      - name: Resolve publish decision\n', 1)[1].split('\n  # Only this main-only job', 1)[0]
        script = gate.split('        run: |\n', 1)[1]
        script = '\n'.join(line[10:] for line in script.splitlines())
        with tempfile.TemporaryDirectory() as directory:
            output = Path(directory) / 'output'
            env = dict(os.environ, EVENT_NAME=event, REF=ref, MANUAL_PUBLISH=manual,
                       AUTO_PUBLISH=auto, GITHUB_OUTPUT=str(output))
            subprocess.run(['bash', '-e', '-o', 'pipefail', '-c', script], env=env,
                           check=True, capture_output=True, text=True)
            return output.read_text().strip()

    def test_manual_opt_in_and_opt_out(self):
        self.assertEqual(self.decide('workflow_dispatch', manual='true'), 'publish=true')
        self.assertEqual(self.decide('workflow_dispatch', manual='false', auto='true'), 'publish=false')
        self.assertEqual(self.decide('workflow_dispatch'), 'publish=false')

    def test_auto_publish_requires_explicit_true(self):
        self.assertEqual(self.decide('push', auto='TRUE'), 'publish=true')
        for value in ['', 'false', '1', 'yes', 'true ', '$(exit 1)']:
            with self.subTest(value=value):
                self.assertEqual(self.decide('push', auto=value), 'publish=false')

    def test_prs_and_non_main_refs_never_publish(self):
        for event, ref in [('pull_request', 'refs/heads/main'), ('pull_request', 'refs/pull/6/merge'),
                           ('workflow_dispatch', 'refs/heads/feature'), ('push', 'refs/heads/feature'),
                           ('push', 'refs/tags/1.0.0'), ('release', 'refs/heads/main')]:
            with self.subTest(event=event, ref=ref):
                self.assertEqual(self.decide(event, ref, 'true', 'true'), 'publish=false')


class PackageFixtures:

    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.folder = Path(self.temp.name)
        for package in release.MAUI_IDS:
            self.package(package, '0.1.0-preview.20')
        self.package(release.UNO_ID, '0.1.0-preview.8')

    def package(self, package, version, platforms=('ios', 'android'), filename=None):
        path = self.folder / (filename or f'{package}.{version}.nupkg')
        with zipfile.ZipFile(path, 'w') as archive:
            archive.writestr('package.nuspec', f'<package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd"><metadata><id>{package}</id><version>{version}</version></metadata></package>')
            for platform in platforms:
                archive.writestr(f'lib/net10.0-{platform}/Example.dll', b'test fixture')
        return path

    def prepare(self, maui='0.1.0-preview.20', uno='0.1.0-preview.8'):
        return release.prepare(self.folder, maui, uno)


class ReleasePackageChecks(PackageFixtures, unittest.TestCase):
    def test_exact_package_set_order_and_prerelease(self):
        result = self.prepare()
        self.assertTrue(result['prerelease'])
        self.assertEqual([p['id'] for p in result['packages']], [*release.MAUI_IDS, release.UNO_ID])
        self.assertEqual(len({p['file'] for p in result['packages']}), 5)
        self.assertTrue(all(len(p['sha256']) == 64 for p in result['packages']))

    def test_stable_release_is_not_marked_prerelease(self):
        for p in self.folder.glob('*.nupkg'):
            p.unlink()
        for package in [*release.MAUI_IDS, release.UNO_ID]:
            self.package(package, '1.0.0')
        self.assertFalse(self.prepare('1.0.0', '1.0.0')['prerelease'])

    def test_missing_package_is_rejected(self):
        next(self.folder.glob('*.nupkg')).unlink()
        with self.assertRaises(ValueError):
            self.prepare()

    def test_extra_unrelated_package_is_rejected(self):
        self.package('HorusStudio.DotMotion.Buttons.Maui', '0.1.0')
        with self.assertRaises(ValueError):
            self.prepare()

    def test_mismatched_version_is_rejected(self):
        package = release.MAUI_IDS[0]
        (self.folder / f'{package}.0.1.0-preview.20.nupkg').unlink()
        self.package(package, '0.1.0-preview.19')
        with self.assertRaises(ValueError):
            self.prepare()

    def test_missing_mobile_target_is_rejected(self):
        self.package(release.UNO_ID, '0.1.0-preview.8', platforms=('android',))
        with self.assertRaisesRegex(ValueError, 'missing net10.0-ios'):
            self.prepare()

    def test_duplicate_or_renamed_archive_is_rejected(self):
        self.package(release.UNO_ID, '0.1.0-preview.8', filename='duplicate.nupkg')
        with self.assertRaises(ValueError):
            self.prepare()

    def test_invalid_version_is_rejected(self):
        with self.assertRaises(ValueError):
            self.prepare(maui='1.0.0\nanything')


class UnoOnlyReleaseChecks(PackageFixtures, unittest.TestCase):
    def setUp(self):
        super().setUp()
        for path in self.folder.glob('*.nupkg'):
            path.unlink()
        self.package(release.UNO_ID, '2.0.0')

    def test_uno_scope_has_one_stable_package_and_distinct_tag(self):
        manifest = release.prepare(self.folder, '1.0.1', '2.0.0', 'uno')
        self.assertEqual([p['id'] for p in manifest['packages']], [release.UNO_ID])
        self.assertEqual(manifest['tag'], 'borderbeam-uno-2.0.0')
        self.assertFalse(manifest['prerelease'])
        self.assertEqual(manifest['scope'], 'uno')

    def test_uno_scope_rejects_unexpected_maui_payload(self):
        self.package(release.MAUI_IDS[0], '1.0.1')
        with self.assertRaises(ValueError):
            release.prepare(self.folder, '1.0.1', '2.0.0', 'uno')

    def test_unknown_scope_fails_closed(self):
        with self.assertRaises(ValueError):
            release.prepare(self.folder, '1.0.1', '2.0.0', 'other')

    def test_uno_publication_never_fetches_or_pushes_maui(self):
        manifest = release.prepare(self.folder, '1.0.1', '2.0.0', 'uno')
        (self.folder / 'release-manifest.json').write_text(json.dumps(manifest))
        package = manifest['packages'][0]
        data = (self.folder / package['file']).read_bytes()
        fetched, sent = [], []
        def fetch(p):
            fetched.append(p['id'])
            return data if sent else None
        publisher.publish(self.folder, fetch=fetch, send=lambda p: sent.append(p.name))
        self.assertEqual(set(fetched), {release.UNO_ID})
        self.assertEqual(sent, [package['file']])

    def test_changed_scope_manifest_fails_before_network(self):
        manifest = release.prepare(self.folder, '1.0.1', '2.0.0', 'uno')
        manifest['scope'] = 'all'
        (self.folder / 'release-manifest.json').write_text(json.dumps(manifest))
        with self.assertRaises(ValueError):
            publisher.publish(self.folder, fetch=lambda p: self.fail('Must validate before network'))


class PublishOutcomeChecks(PackageFixtures, unittest.TestCase):
    # Reuse the real five-package fixtures and manifest validator.
    def setUp(self):
        super().setUp()
        self.manifest = self.prepare()
        (self.folder / 'release-manifest.json').write_text(json.dumps(self.manifest))
        self.packages = self.manifest['packages']
        self.local = {p['id']: (self.folder / p['file']).read_bytes() for p in self.packages}

    def test_conflict_is_not_suppressed(self):
        calls = []
        def reject(path):
            calls.append(path.name)
            raise subprocess.CalledProcessError(1, ['dotnet', 'nuget', 'push'])
        with self.assertRaises(subprocess.CalledProcessError):
            publisher.publish(self.folder, fetch=lambda p: None, send=reject)
        self.assertEqual(calls, [self.packages[0]['file']])

    def test_existing_matching_packages_are_not_pushed(self):
        publisher.publish(self.folder, fetch=lambda p: self.local[p['id']],
                          send=lambda p: self.fail('Existing package must not be uploaded'))

    def test_different_existing_payload_stops_before_any_upload(self):
        with self.assertRaisesRegex(ValueError, 'different payload'):
            publisher.publish(self.folder, fetch=lambda p: self.local[self.packages[-1]['id']],
                              send=lambda p: self.fail('Must fail before upload'))

    def test_accepted_upload_waits_for_actual_public_download(self):
        counts, sent, sleeps = {}, [], []
        def fetch(p):
            counts[p['id']] = counts.get(p['id'], 0) + 1
            return self.local[p['id']] if counts[p['id']] >= 3 else None
        publisher.publish(self.folder, fetch=fetch, send=lambda p: sent.append(p.name),
                          sleep=sleeps.append, clock=lambda: 0)
        self.assertEqual(sent, [p['file'] for p in self.packages])
        self.assertEqual(sleeps, [15])

    def test_unavailable_packages_do_not_report_success(self):
        with self.assertRaisesRegex(TimeoutError, 'public availability not confirmed'):
            publisher.publish(self.folder, fetch=lambda p: None, send=lambda p: None, timeout=0)

    def test_server_errors_are_not_treated_as_missing_packages(self):
        def unavailable(p):
            raise urllib.error.HTTPError('https://api.nuget.org', 503, 'Unavailable', {}, None)
        with self.assertRaises(urllib.error.HTTPError):
            publisher.publish(self.folder, fetch=unavailable,
                              send=lambda p: self.fail('Must not upload on network errors'))

    def test_changed_artifact_is_rejected_before_network(self):
        path = self.folder / self.packages[0]['file']
        with zipfile.ZipFile(path, 'a') as archive:
            archive.writestr('unexpected.txt', 'changed')
        with self.assertRaisesRegex(ValueError, 'manifest'):
            publisher.publish(self.folder, fetch=lambda p: self.fail('Must validate first'))

    def test_repository_signature_is_ignored_but_payload_is_checked(self):
        data = io.BytesIO(self.local[self.packages[0]['id']])
        with zipfile.ZipFile(data, 'a') as archive:
            archive.writestr('.signature.p7s', b'repository signature')
        publisher.assert_same(self.packages[0], self.local[self.packages[0]['id']], data.getvalue())

    def test_official_client_keeps_key_out_of_arguments(self):
        with patch.dict(os.environ, {'NUGET_API_KEY': 'test-only'}), patch.object(publisher.subprocess, 'run') as run:
            path = self.folder / self.packages[0]['file']
            publisher.push(path)
            args = run.call_args.args[0]
            self.assertEqual(args[:4], ['dotnet', 'nuget', 'push', str(path)])
            self.assertEqual(args[args.index('--source') + 1], 'https://api.nuget.org/v3/index.json')
            self.assertNotIn('--skip-duplicate', args)
            self.assertNotIn('--api-key', args)
            self.assertNotIn('test-only', args)
            self.assertTrue(run.call_args.kwargs['check'])

    def test_official_client_failure_is_not_suppressed(self):
        rejection = subprocess.CalledProcessError(1, ['dotnet', 'nuget', 'push'])
        with patch.dict(os.environ, {'NUGET_API_KEY': 'test-only'}), patch.object(publisher.subprocess, 'run', side_effect=rejection) as run:
            with self.assertRaises(subprocess.CalledProcessError):
                publisher.push(self.folder / self.packages[0]['file'])
            self.assertEqual(run.call_count, 1)

    def test_upload_refuses_missing_key(self):
        with patch.dict(os.environ, {'NUGET_API_KEY': ''}), patch.object(publisher.subprocess, 'run') as run:
            with self.assertRaisesRegex(ValueError, 'required'):
                publisher.push(self.folder / self.packages[0]['file'])
            run.assert_not_called()

    def test_publishing_sdk_matches_global_json(self):
        workflow = (ROOT / '.github/workflows/verify-nuget.yml').read_text()
        publishing_job = workflow.split('\n  publish:\n', 1)[1]
        self.assertIn('global-json-file: global.json', publishing_job)
        sdk = json.loads((ROOT / 'global.json').read_text())['sdk']['version']
        self.assertGreaterEqual(tuple(map(int, sdk.split('.'))), (10, 0, 300))


if __name__ == '__main__':
    unittest.main()
