"""Portable UE source kit with precomputed animations. No engine binaries or signing keys."""
import subprocess
import sys
import zipfile
from pathlib import Path

project = Path(__file__).resolve().parents[1]
subprocess.run([sys.executable, project/'Tests/verify.py'], check=True)
prefix = 'Fractured-UE-0.1.0/Unreal/'
with zipfile.ZipFile(sys.argv[1], 'w', compression=zipfile.ZIP_DEFLATED) as z:
    for folder in ('Config','Source','Tools','Tests','Mac','Content/Baked'):
        for p in sorted((project/folder).rglob('*')):
            if p.is_file() and p.suffix in {'.cs','.cpp','.h','.py','.sh','.command','.md','.ini','.csv','.fhm','.pcm'}:
                z.write(p, prefix+p.relative_to(project).as_posix())
    for name in ('FracturedUE.uproject','README.md'):
        z.write(project/name, prefix+name)
    z.writestr(prefix+'Content/bundled.txt','UE 0.1.0, precomputed with Blender 4.3.2\n')
    z.writestr('Fractured-UE-0.1.0/START.txt',
               'Apple Silicon mit Unreal Engine 5.5, Xcode und Python 3.9+ erforderlich.\n'
               'Im Terminal bash gefolgt von einem Leerzeichen tippen. Unreal/Mac/Start.command aus dem Finder ins Terminal ziehen und Enter drücken.\n'
               'Details in Unreal/Mac/README.md. Dieses ZIP enthält den Quellcode mit vorbereiteten Spieldaten.\n')
