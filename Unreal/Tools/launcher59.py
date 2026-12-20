"""Generate a separate kit for the Epic Launcher, without modifying UE 5.5 or bundling the engine."""
import subprocess
import tempfile
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED

root = Path(__file__).resolve().parents[2]
project = root/'Unreal'
name = 'Fractured-UE59-0.1.0'
out = root/'Media'/(name+'-Mac-Build.zip')
guide = """Fractured 0.1.0 für Unreal Engine 5.9 auf Apple Silicon

Dieses ZIP enthält das Projekt mit den vorbereiteten Daten von Neo Harbor.
Der lokale Build ist experimentell und muss auf dem Mac geprüft werden.

Einmalig auf dem Mac
1. Epic Games Launcher öffnen. Unter Unreal Engine → Bibliothek die Version 5.9 für Mac installieren.
2. Vollständiges Xcode 26.1.1 oder eine andere kompatible Version ab 26.0 verwenden. Epic schließt Xcode 26.4 aus. Xcode öffnen, Lizenz und Installation der Komponenten abschließen. Unter Settings → Locations die Command Line Tools auswählen. Bei fehlendem Metal-Compiler unter Components die Metal Toolchain installieren.
3. Unreal Editor einmal starten und schließen. Python 3.9 oder neuer wird benötigt. Unity und Blender werden nicht benötigt.

Build
Das ZIP vollständig entpacken. Im Terminal bash und ein Leerzeichen tippen. Start.command aus dem entpackten Hauptordner in das Fenster ziehen und Enter drücken. Der Standardpfad ist /Users/Shared/Epic Games/UE_5.9. Bei eigener Installation fragt der Startassistent nach dem Ordner.
Der Build verwendet die vorinstallierte Engine. Beim ersten Start kann das Kompilieren der Shader dauern. Nach erfolgreichem Starttest öffnet sich der Finder mit der lokal signierten DMG. Bei einem Fehler siehe Builds/UnrealMac/Build.log. Vor dem Teilen persönliche Daten entfernen.

Steuerung
WASD und Maus, Umschalt zum Sprint, C zum Ducken, Leertaste zum Springen, rechte Maustaste zum Zielen, linke zum Feuern, R zum Nachladen, B zum Umschalten zwischen Automatik und Salve.
"""
with tempfile.TemporaryDirectory() as work:
    kit = Path(work)/name
    ue = kit/'Unreal'
    with ZipFile(root/'Media/Fractured-UE-0.1.0-Mac-Build.zip') as base:
        for path in base.namelist():
            rel = path.split('/', 1)[1]
            if rel.startswith('Unreal/Content/'):
                target = kit/rel
                target.parent.mkdir(parents=True, exist_ok=True)
                target.write_bytes(base.read(path))
    for folder in ('Config','Source','Mac','Tests','Tools'):
        for src in sorted((project/folder).rglob('*')):
            if not src.is_file() or src.suffix not in {'.cs','.cpp','.h','.ini','.py','.sh','.command'}:
                continue
            if folder == 'Tools' and src.name not in ('prepare.sh','create_material.py'):
                continue
            dest = ue/src.relative_to(project)
            dest.parent.mkdir(parents=True, exist_ok=True)
            data = src.read_text()
            if src.name.endswith('.Target.cs'):
                data = data.replace('BuildSettingsVersion.V5','BuildSettingsVersion.Latest').replace(
                    'EngineIncludeOrderVersion.Unreal5_5','EngineIncludeOrderVersion.Latest')
            if folder == 'Mac':
                data = data.replace('5.5','5.9').replace('Fractured-UE-0','Fractured-UE59-0')
                data = data.replace('(5, 5)','(5, 9)').replace('"MinorVersion":5','"MinorVersion":9')
                data = data.replace('Xcode 15.4','Xcode 26.1.1').replace('>= (15, 2)', '>= (26, 0) and number.groups() != ("26", "4")').replace('Xcode ab 15.2 erforderlich.', 'Kompatibles Xcode ab 26.0 erforderlich. Empfohlen wird 26.1.1.')
                data = data.replace('"-WaitMutex"', '"-MaxParallelActions=2", "-WaitMutex"')
                data = data.replace('"-ubtargs=-architecture=arm64"', '"-ubtargs=-architecture=arm64 -MaxParallelActions=2"')
            dest.write_text(data)
            if dest.suffix in ('.sh','.command'):
                dest.chmod(0o755)
    (ue/'FracturedUE.uproject').write_text((project/'FracturedUE.uproject').read_text().replace('5.5','5.9'))
    (kit/'START.txt').write_text(guide)
    start = kit/'Start.command'
    start.write_text('#!/bin/bash\nset -eu\ncd "$(dirname "$0")"\nexec bash Unreal/Mac/Start.command\n')
    start.chmod(0o755)
    subprocess.run(['bash','Unreal/Tests/check.sh'],cwd=kit,check=True)
    with ZipFile(out,'w',compression=ZIP_DEFLATED) as z:
        for path in sorted(kit.rglob('*')):
            if path.is_file() and '__pycache__' not in path.parts:
                z.write(path,path.relative_to(work))
