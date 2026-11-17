"""Build private DotMotion packages and consumers. Never publishes or uploads packages."""
from pathlib import Path
import argparse, hashlib, json, os, shutil, subprocess, sys, xml.etree.ElementTree as ET, zipfile

ROOT = Path(__file__).resolve().parents[1]
PROJECTS = ['DotMotion.Maui.Core', 'DotMotion.Maui.SkiaSharp', 'DotMotion.Maui.DrawnUI', 'DotMotion.BorderBeam.Maui']

def source_digest(project):
    digest = hashlib.sha256()
    files = [ROOT/'DotMotion.Build.props', ROOT/'LICENSE', *(ROOT/'src'/project).rglob('*')]
    for path in sorted(files):
        if not path.is_file() or {'bin','obj','__pycache__','.DS_Store','.git'}.intersection(path.relative_to(ROOT).parts): continue
        digest.update(str(path.relative_to(ROOT)).encode()+b'\0'+path.read_bytes())
    return digest.hexdigest()

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--package-only', action='store_true')
    parser.add_argument('--platform', choices=['ios','android','all'], default='all')
    parser.add_argument('--dotnet', default=os.environ.get('DOTMOTION_DOTNET') or os.environ.get('MAUIMOTION_DOTNET') or shutil.which('dotnet') or str(Path.home()/'.dotnet/dotnet'))
    parser.add_argument('--allow-xcode-mismatch', action='store_true', help='Explicit local diagnostic override; recorded in output, not a supported setup recommendation.')
    parser.add_argument('--xcode', help='Xcode Contents/Developer path; applies only to this process')
    parser.add_argument('--android-sdk', default=os.environ.get('ANDROID_HOME'))
    parser.add_argument('--java-sdk', default=os.environ.get('JAVA_HOME'))
    args = parser.parse_args()
    env = os.environ.copy()
    if args.xcode: env['DEVELOPER_DIR'] = args.xcode
    common = ['--nologo']
    if args.allow_xcode_mismatch:
        common.append('-p:ValidateXcodeVersion=false')
        print('Local diagnostic: Xcode version validation overridden.', flush=True)
    if args.android_sdk: common.append('-p:AndroidSdkDirectory='+args.android_sdk)
    if args.java_sdk: common.append('-p:JavaSdkDirectory='+args.java_sdk)
    platforms = ['ios','android'] if args.platform == 'all' else [args.platform]
    # The project defaults to both TFMs. A semicolon passed to MSBuild's -p switch
    # would be interpreted as another property, rather than as part of the TFM value.
    target = [] if args.platform == 'all' else ['-p:TargetFrameworks=net10.0-'+args.platform]
    version = ET.parse(ROOT/'DotMotion.Build.props').getroot().findtext('.//Version')
    feed = ROOT/'artifacts/packages'; feed.mkdir(parents=True, exist_ok=True)

    def run(*arguments): subprocess.run([args.dotnet,*map(str,arguments),*common],cwd=ROOT,env=env,check=True)

    for project in PROJECTS:
        file = ROOT/'src'/project/(project+'.csproj')
        package_id = ET.parse(file).getroot().findtext('.//PackageId')
        archive = feed/f'{package_id}.{version}.nupkg'
        record = archive.with_suffix('.build.json')
        inputs = source_digest(project)
        if archive.exists():
            saved = json.loads(record.read_text()) if record.exists() else {}
            if saved.get('sourceSha256') != inputs or saved.get('packageSha256') != hashlib.sha256(archive.read_bytes()).hexdigest():
                sys.exit(f'{package_id} {version} has changed or unrecorded inputs. Increment Version and consumer references; do not overwrite a distributed version.')
            with zipfile.ZipFile(archive) as z:
                for platform in platforms:
                    if not any(n.startswith('lib/net10.0-'+platform) for n in z.namelist()):
                        sys.exit(f'{archive.name} does not include {platform}; use a new version to add targets.')
            print('Reusing:', archive.name, flush=True)
        else:
            run('pack',file,'-c','Release','-o',feed,*target)
            record.write_text(json.dumps(dict(sourceSha256=inputs,packageSha256=hashlib.sha256(archive.read_bytes()).hexdigest(),platforms=platforms),indent=2)+'\n')
    if not args.package_only:
        for platform in platforms:
            for engine in ['SkiaSharp','DrawnUI']:
                file = ROOT/f'samples/DotMotion.Attached.Consumer/{engine}/DotMotion.Attached.Consumer.{engine}.csproj'
                refs = [n.attrib['Version'] for n in ET.parse(file).findall('.//PackageReference') if n.attrib['Include'].startswith('HorusStudio.DotMotion.')]
                if set(refs) != {'['+version+']'}:
                    sys.exit(f'{file.name}: align private PackageReference versions to {version} before building the delivery.')
                command = ['build' if platform=='ios' else 'publish', file, '-f','net10.0-'+platform,'-p:TargetFrameworks=net10.0-'+platform]
                command += ['-p:RuntimeIdentifier=iossimulator-arm64'] if platform=='ios' else ['-c','Release','-p:RuntimeIdentifier=android-arm64','-p:AndroidPackageFormats=apk']
                run(*command)
    print('Private feed:',feed)
    print('Nothing was published or uploaded.')

if __name__ == '__main__': main()
