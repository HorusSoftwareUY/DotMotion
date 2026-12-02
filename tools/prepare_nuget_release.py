"""Validate the five BorderBeam packages and describe one release. Never publishes."""
from pathlib import Path
import argparse
import hashlib
import json
import re
import xml.etree.ElementTree as ET
import zipfile

ROOT = Path(__file__).resolve().parents[1]
MAUI_IDS = (
    'HorusStudio.DotMotion.Maui.Core',
    'HorusStudio.DotMotion.Maui.SkiaSharp',
    'HorusStudio.DotMotion.Maui.DrawnUI',
    'HorusStudio.DotMotion.BorderBeam.Maui',
)
UNO_ID = 'HorusStudio.DotMotion.BorderBeam.Uno'
VERSION = re.compile(r'\d+\.\d+\.\d+(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?')


def prepare(folder, maui_version, uno_version):
    for version in (maui_version, uno_version):
        if not VERSION.fullmatch(version):
            raise ValueError('Expected a three-part release or prerelease version.')
    expected = {package: maui_version for package in MAUI_IDS}
    expected[UNO_ID] = uno_version
    found = {}
    for path in sorted(folder.glob('*.nupkg')):
        with zipfile.ZipFile(path) as archive:
            specs = [name for name in archive.namelist() if name.endswith('.nuspec')]
            if len(specs) != 1:
                raise ValueError(f'{path.name}: expected one nuspec.')
            spec = ET.fromstring(archive.read(specs[0]))
            metadata = spec.find('{*}metadata')
            if metadata is None:
                raise ValueError(f'{path.name}: missing metadata.')
            package = metadata.findtext('{*}id')
            version = metadata.findtext('{*}version')
            if package not in expected or package in found or expected[package] != version:
                raise ValueError(f'{path.name}: unexpected, duplicate or mismatched package/version.')
            if path.name != f'{package}.{version}.nupkg':
                raise ValueError(f'{path.name}: package filename does not match metadata.')
            for platform in ('ios', 'android'):
                if not any(name.startswith(f'lib/net10.0-{platform}') and name.endswith('.dll') for name in archive.namelist()):
                    raise ValueError(f'{path.name}: missing net10.0-{platform} assembly.')
        found[package] = dict(id=package, version=version, file=path.name,
                              sha256=hashlib.sha256(path.read_bytes()).hexdigest())
    if set(found) != set(expected):
        raise ValueError('Expected exactly the four MAUI packages and the Uno package.')
    return dict(maui_version=maui_version, uno_version=uno_version,
                tag=f'borderbeam-maui-{maui_version}-uno-{uno_version}',
                prerelease='-' in maui_version or '-' in uno_version,
                packages=[found[package] for package in expected])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--directory', type=Path, default=ROOT / 'artifacts/packages')
    parser.add_argument('--github-output', type=Path)
    args = parser.parse_args()
    maui = ET.parse(ROOT / 'DotMotion.Build.props').findtext('.//Version')
    uno = ET.parse(ROOT / 'src/DotMotion.BorderBeam.Uno/DotMotion.BorderBeam.Uno.csproj').findtext('.//Version')
    release = prepare(args.directory, maui, uno)
    (args.directory / 'release-manifest.json').write_text(json.dumps(release, indent=2) + '\n')
    (args.directory / 'SHA256SUMS.txt').write_text(''.join(f"{p['sha256']}  {p['file']}\n" for p in release['packages']))
    notes = ['# BorderBeam packages', '', f'MAUI: {maui}. Uno: {uno}.', '',
             'Use the same DotMotion version for MAUI Core, BorderBeam and the chosen connector. Install exactly one MAUI connector.', '',
             *[f"- [{p['id']} {p['version']}](https://www.nuget.org/packages/{p['id']}/{p['version']})" for p in release['packages']], '',
             'NuGet publication is sequential, not atomic. If one push fails, inspect the published versions and rerun the same source revision to finish missing packages. Existing versions are skipped, never replaced.']
    (args.directory / 'RELEASE-NOTES.md').write_text('\n'.join(notes) + '\n')
    if args.github_output:
        with args.github_output.open('a') as output:
            output.write(f"tag={release['tag']}\nprerelease={str(release['prerelease']).lower()}\n")
    print(json.dumps(release, indent=2))


if __name__ == '__main__':
    main()
