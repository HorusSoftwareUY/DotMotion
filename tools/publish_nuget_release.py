"""Publish checked packages; never treat an arbitrary HTTP 409 as a duplicate."""
from io import BytesIO
from pathlib import Path
import argparse
import hashlib
import json
import os
import uuid
import time
import urllib.error
import urllib.request
import zipfile

from prepare_nuget_release import prepare

PUBLISH = 'https://www.nuget.org/api/v2/package'
CONTENT = 'https://api.nuget.org/v3-flatcontainer'


def download(package):
    package_id, version = package['id'].lower(), package['version'].lower()
    url = f'{CONTENT}/{package_id}/{version}/{package_id}.{version}.nupkg'
    request = urllib.request.Request(url, headers={'User-Agent': 'DotMotion-release-check'})
    try:
        with urllib.request.urlopen(request, timeout=30) as response:
            return response.read()
    except urllib.error.HTTPError as error:
        if error.code == 404:
            return None
        raise


def payload(data):
    # NuGet repository signing changes the ZIP and adds a signature, not the
    # package payload. Compare every other entry, including the nuspec.
    with zipfile.ZipFile(BytesIO(data)) as archive:
        names = archive.namelist()
        if len(names) != len(set(names)):
            raise ValueError('Package archive contains duplicate entries.')
        return {name: hashlib.sha256(archive.read(name)).hexdigest()
                for name in names if name != '.signature.p7s' and not name.endswith('/')}


def assert_same(package, local, remote):
    if payload(local) != payload(remote):
        raise ValueError(f"{package['id']} {package['version']} already exists with a different payload. "
                         'Stop; published versions cannot be overwritten.')


def push(path):
    key = os.environ.get('NUGET_API_KEY')
    if not key:
        raise ValueError('NUGET_API_KEY is required to publish.')
    # Use NuGet's documented PackagePublish protocol directly so the response
    # body survives a rejection. The CLI can discard that body even without
    # --skip-duplicate. Never retry an upload automatically or log the key.
    boundary = 'DotMotion' + uuid.uuid4().hex
    body = (f'--{boundary}\r\n'
            'Content-Disposition: form-data; name="package"; filename="package.nupkg"\r\n'
            'Content-Type: application/octet-stream\r\n\r\n').encode()
    body += path.read_bytes() + f'\r\n--{boundary}--\r\n'.encode()
    request = urllib.request.Request(PUBLISH, data=body, method='PUT', headers={
        'Content-Type': f'multipart/form-data; boundary={boundary}',
        'X-NuGet-ApiKey': key,
        # Required by nuget.org for third-party publishing clients.
        # https://learn.microsoft.com/en-us/nuget/api/nuget-protocols
        'X-NuGet-Protocol-Version': '4.1.0',
        'User-Agent': 'DotMotion-release-publisher/1.0',
    })
    try:
        with urllib.request.urlopen(request, timeout=120) as response:
            if response.status not in (201, 202):
                raise RuntimeError(f'Unexpected NuGet upload status: {response.status}')
    except urllib.error.HTTPError as error:
        detail = error.read(16384).decode('utf-8', errors='replace').replace(key, '[redacted]')
        raise RuntimeError(f'NuGet rejected {path.name}: HTTP {error.code}: {detail}') from None


def publish(folder, *, fetch=download, send=push, sleep=time.sleep,
            clock=time.monotonic, timeout=900):
    manifest = json.loads((folder / 'release-manifest.json').read_text())
    checked = prepare(folder, manifest['maui_version'], manifest['uno_version'])
    if manifest != checked:
        raise ValueError('Release manifest does not match the checked package files.')
    packages = checked['packages']
    local = {p['id']: (folder / p['file']).read_bytes() for p in packages}
    missing = []
    # Check all five before uploading anything. Only a downloadable, matching
    # package is a proven duplicate; permission/network errors fail closed.
    for package in packages:
        remote = fetch(package)
        if remote is None:
            missing.append(package)
        else:
            assert_same(package, local[package['id']], remote)
            print(f"Already available with matching payload: {package['id']} {package['version']}", flush=True)
    for package in missing:
        print(f"Publishing {package['id']} {package['version']}", flush=True)
        send(folder / package['file'])
    # Accepted uploads may still be validating/indexing. Never create a GitHub
    # release until every package is actually downloadable from the public feed.
    deadline = clock() + timeout
    pending = list(packages)
    while pending:
        remaining = []
        for package in pending:
            remote = fetch(package)
            if remote is None:
                remaining.append(package)
            else:
                assert_same(package, local[package['id']], remote)
                print(f"Public download verified: {package['id']} {package['version']}", flush=True)
        pending = remaining
        if not pending:
            break
        if clock() >= deadline:
            raise TimeoutError('NuGet public availability not confirmed: ' +
                               ', '.join(p['id'] for p in pending) +
                               '. Check NuGet validation status before retrying.')
        print('Waiting for NuGet validation/indexing: ' + ', '.join(p['id'] for p in pending), flush=True)
        sleep(min(15, max(0, deadline - clock())))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--directory', type=Path, default=Path('artifacts/packages'))
    args = parser.parse_args()
    publish(args.directory)
