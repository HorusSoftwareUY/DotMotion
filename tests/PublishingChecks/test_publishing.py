"""Offline checks for release gating and the set of packages sent to NuGet."""
from pathlib import Path
import importlib.util
import os
import subprocess
import tempfile
import unittest
import zipfile

ROOT = Path(__file__).resolve().parents[2]
spec = importlib.util.spec_from_file_location('release', ROOT / 'tools/prepare_nuget_release.py')
release = importlib.util.module_from_spec(spec)
spec.loader.exec_module(release)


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


class ReleasePackageChecks(unittest.TestCase):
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


if __name__ == '__main__':
    unittest.main()
