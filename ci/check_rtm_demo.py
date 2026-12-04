#!/usr/bin/env python3
"""Compile/check the changed Demo against a real RTM-only SDK ZIP, without Unity or network."""
import gzip
import io
import pathlib
import subprocess
import sys
import tarfile
import tempfile
import zipfile

root = pathlib.Path(__file__).resolve().parents[1]
with tempfile.TemporaryDirectory(prefix="unity-rtm-demo-") as work:
    work = pathlib.Path(work)
    with zipfile.ZipFile(sys.argv[1]) as package:
        assert package.testzip() is None
        unitypackage = next(n for n in package.namelist() if n.endswith('.unitypackage'))
        with tarfile.open(fileobj=io.BytesIO(gzip.decompress(package.read(unitypackage)))) as archive:
            members = {m.name: m for m in archive}
            count = 0
            for name, member in members.items():
                if not name.endswith('/pathname'):
                    continue
                path = archive.extractfile(member).read().decode().strip()
                if '/Agora-Unity-RTM-SDK/Code/' not in path or not path.endswith('.cs'):
                    continue
                asset = members[name.rsplit('/', 1)[0] + '/asset']
                (work / ('sdk_' + str(count) + '.cs')).write_bytes(archive.extractfile(asset).read())
                count += 1
            assert count > 0, 'No actual RTM SDK source found in candidate'
    component = root / 'API-Example-Unity/Assets/API-Example/Examples/Rtm/RtmScript/Component/RtmClientComponent.cs'
    (work / 'Demo.cs').write_text(component.read_text(encoding='utf-8-sig').replace('#define AGORA_RTC', ''))
    (work / 'Checks.cs').write_text((root / 'ci/rtm_demo_checks.cs').read_text())
    (work / 'Checks.csproj').write_text('''<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>
      <TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType>
      <AllowUnsafeBlocks>true</AllowUnsafeBlocks><EnableNETAnalyzers>false</EnableNETAnalyzers>
    </PropertyGroup></Project>''')
    subprocess.run(['dotnet', 'run', '--project', str(work / 'Checks.csproj'), '-c', 'Release'], check=True)
