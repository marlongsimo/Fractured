"""Dedicated UE 5.9 macOS/arm64 Development builder. No signing secrets in files."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import platform
import plistlib
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]
PROJECT = ROOT / "Tide"
UPROJECT = PROJECT / "Tide.uproject"
OUT = ROOT / "Builds"
NAME = "Fractured-UE-0.13.0-arm64.dmg"


def require(ok, message):
    if not ok:
        raise RuntimeError(message)


def run(*args, capture=False, timeout=None):
    result = subprocess.run([str(x) for x in args], cwd=ROOT, timeout=timeout,
                            stdout=subprocess.PIPE if capture else None,
                            text=True, errors="replace", check=True)
    return result.stdout.strip() if capture else None


def preflight(release):
    require(platform.system() == "Darwin" and platform.machine() == "arm64",
            "Nativer Apple-Silicon-Mac erforderlich. Kein Rosetta-Terminal verwenden.")
    require(sys.version_info >= (3, 9), "Python 3.9 oder neuer erforderlich.")
    require(UPROJECT.is_file(), f"Projekt fehlt unter {UPROJECT}")
    root = os.environ.get("UE_ROOT")
    require(root and Path(root).is_absolute(), "UE_ROOT muss der absolute Ordner über Engine sein.")
    engine = Path(root) / "Engine"
    version = json.loads((engine / "Build/Build.version").read_text(encoding="utf-8-sig"))
    require((version["MajorVersion"], version["MinorVersion"]) == (5, 9), "UE 5.9 erforderlich.")
    for tool in ("xcodebuild", "xcrun", "bash", "lipo", "codesign", "file", "ditto", "hdiutil"):
        require(shutil.which(tool), f"Werkzeug fehlt: {tool}")
    xcode = run("xcodebuild", "-version", capture=True)
    number = re.search(r"Xcode (\d+)\.(\d+)", xcode)
    require(number and tuple(map(int, number.groups())) >= (26, 0) and number.groups() != ("26","4"), "Xcode ab 26.0 erforderlich. 26.4 ist inkompatibel. Epic empfiehlt 26.1.1.")
    run("xcrun", "--sdk", "macosx", "--show-sdk-version")
    run("xcrun", "--sdk", "macosx", "--find", "metal")
    for path in ("Build/BatchFiles/Mac/Build.sh", "Build/BatchFiles/RunUAT.sh",
                 "Binaries/Mac/UnrealEditor.app/Contents/MacOS/UnrealEditor",
                 "Binaries/Mac/UnrealPak"):
        require((engine / path).is_file(), f"Engine-Werkzeug fehlt: {engine / path}")
    if release:
        identity = os.environ.get("DEVELOPER_ID_APPLICATION", "")
        require(identity.startswith("Developer ID Application: ") and os.environ.get("NOTARY_PROFILE"),
                "Für --release fehlen Developer ID Application oder NOTARY_PROFILE.")
        require(identity in run("security", "find-identity", "-v", "-p", "codesigning", capture=True),
                "Developer-ID-Zertifikat mit privatem Schlüssel nicht gefunden.")
        for tool in ("notarytool", "stapler"):
            run("xcrun", "--find", tool)
    return engine


MAP = "/Game/Tide/Maps/NeoHarbor"


def prepare(engine):
    (PROJECT / "Content").mkdir(parents=True, exist_ok=True)
    editor = engine / "Binaries/Mac/UnrealEditor.app/Contents/MacOS/UnrealEditor"
    scripts = engine / "Build/BatchFiles"
    print("Fractured 0.13.0 · Projektmodule bauen")
    run("bash", scripts / "Mac/Build.sh", "TideEditor", "Mac", "Development",
        f"-Project={UPROJECT}", "-Architecture=arm64", "-MaxParallelActions=2", "-WaitMutex", "-NoHotReloadFromIDE")
    marker = PROJECT / "Saved/TideReady.txt"
    level = PROJECT / "Content/Tide/Maps/NeoHarbor.umap"
    if not (marker.is_file() and level.is_file() and marker.read_text().strip()==MAP):
        marker.unlink(missing_ok=True)
        print("Neo Harbor, 175 Animationen, fünf Waffen und Sounddateien importieren")
        run(editor, UPROJECT, f"-ExecutePythonScript={PROJECT / 'Tools/BuildHarbor.py'}",
            "-unattended", "-nop4", "-nosplash", "-stdout", "-FullStdOutLogOutput")
        require(level.is_file() and marker.is_file() and marker.read_text().strip()==MAP,
                "Import unvollständig. Siehe Tide/Saved/Logs/Tide.log")
    return editor


def compile_project(engine, archive):
    run("bash", engine / "Build/BatchFiles/RunUAT.sh", "BuildCookRun", f"-project={UPROJECT}",
        "-target=Tide", "-platform=Mac", "-clientconfig=Development",
        "-architecture=arm64", "-ubtargs=-architecture=arm64 -MaxParallelActions=2", f"-map={MAP}",
        "-build", "-cook", "-stage", "-pak", "-package", "-archive",
        f"-archivedirectory={archive}", "-unattended", "-nop4", "-utf8output", "-NoCodeSign")
    apps = [p for p in archive.rglob("*.app") if p.name in ("Tide.app","Tide-Mac-Development.app","Fractured.app")
            and not any(a.suffix == ".app" for a in p.parents)]
    require(len(apps)==1, f"Kein eindeutiges App-Bundle im Archiv. Gefunden {apps}")
    require(any(apps[0].rglob("*.pak")), "App-Bundle enthält keine Spieldaten.")
    return apps[0]


def executable(app):
    info = app / "Contents/Info.plist"
    with info.open("rb") as stream:
        name = plistlib.load(stream)["CFBundleExecutable"]
    require(name in ("Tide", "Tide-Mac-Development", "Fractured"), f"Unerwartetes Programm: {name}")
    binary = app / "Contents/MacOS" / name
    require(binary.is_file() and os.access(binary, os.X_OK), "Mac-Programm fehlt.")
    require(run("lipo", "-archs", binary, capture=True) == "arm64",
            "Die Hauptdatei muss ausschließlich ARM64 enthalten.")
    return binary


def sign_app(app, identity):
    # Sign the copy, never the source archive or external symlink destinations.
    options = ["--force", "--sign", identity]
    options.extend(["--timestamp", "--options", "runtime"] if identity != "-" else ["--timestamp=none"])
    for directory, dirs, files in os.walk(app / "Contents", topdown=False, followlinks=False):
        folder = Path(directory)
        for name in files + dirs:
            link = folder / name
            if link.is_symlink():
                require(link.resolve().is_relative_to(app), f"Externer Verweis in der App: {link}")
        for name in files:
            path = folder / name
            if not path.is_symlink() and run("file", "-b", path, capture=True).startswith("Mach-O"):
                run("codesign", *options, path)
        if folder.suffix in (".framework", ".app", ".xpc", ".appex") or (
                folder.suffix in (".bundle", ".plugin") and (folder / "Contents/MacOS").is_dir()):
            run("codesign", *options, folder)
    run("codesign", *options, app)
    run("codesign", "--verify", "--strict", "--deep", app)


def notarize(target, staple):
    result = run("xcrun", "notarytool", "submit", target, "--keychain-profile",
                 os.environ["NOTARY_PROFILE"], "--wait", "--output-format", "json",
                 capture=True, timeout=3600)
    report = json.loads(result)
    require(report.get("status") == "Accepted",
            f"Apple lehnt die Einreichung ab. Auftrags-ID {report.get('id', '?')}")
    run("xcrun", "stapler", "staple", staple)
    run("xcrun", "stapler", "validate", staple)


def package(archive_app, work, release, smoke):
    volume = work / "Volume"
    volume.mkdir()
    app = volume / "Fractured.app"
    run("ditto", archive_app, app)
    binary = executable(app)
    identity = os.environ["DEVELOPER_ID_APPLICATION"] if release else "-"
    sign_app(app, identity)
    if smoke:
        log = OUT / "Smoke.log"
        log.write_text("")
        run(binary, "-FracturedSmoke", "-windowed", "-ResX=1280", "-ResY=720", "-nosound",
            "-unattended", "-NoSplash", f"-abslog={log}", timeout=150)
        lines = log.read_text(encoding="utf-8-sig", errors="replace")
        require("FRACTURED_UE_SMOKE_OK" in lines and "FRACTURED_UE_SMOKE_FAILED" not in lines,
                f"Starttest ohne Erfolgsmeldung. Siehe {log}")
        run("codesign", "--verify", "--strict", "--deep", app)
    else:
        print("Starttest ausdrücklich übersprungen.", flush=True)
    if release:
        zipped = work / "Notary.zip"
        run("ditto", "-c", "-k", "--keepParent", app, zipped)
        notarize(zipped, app)
        run("spctl", "--assess", "--type", "execute", app)
    (volume / "Applications").symlink_to("/Applications")
    dmg = work / NAME
    run("hdiutil", "create", "-volname", "Fractured UE", "-srcfolder", volume,
        "-format", "UDZO", "-fs", "HFS+", dmg)
    if release:
        run("codesign", "--force", "--timestamp", "--sign", identity, dmg)
        run("codesign", "--verify", "--strict", dmg)
        notarize(dmg, dmg)
        run("spctl", "--assess", "--type", "open", "--context", "context:primary-signature", dmg)
    run("hdiutil", "verify", dmg)
    digest = hashlib.sha256()
    with dmg.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    checksum = work / (NAME + ".sha256")
    checksum.write_text(f"{digest.hexdigest()}  {NAME}\n")
    for file in (dmg, checksum):
        file.replace(OUT / file.name)
    print(f"Erstellt: {OUT / NAME}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dmg",action="store_true")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--release", action="store_true", help="Developer ID und Apple-Notarisierung")
    mode.add_argument("--skip-smoke", action="store_true", help="lokal ohne grafischen Starttest")
    args = parser.parse_args()
    engine = preflight(args.release)
    OUT.mkdir(parents=True, exist_ok=True)
    editor = prepare(engine)
    if not (args.dmg or args.release or args.skip_smoke):
        print("Fractured starten")
        run(editor, UPROJECT, MAP, "-game", "-windowed", "-ResX=1440", "-ResY=900", "-NoSplash")
        return
    with tempfile.TemporaryDirectory(dir=OUT, prefix=".ue-") as directory:
        work = Path(directory)
        app = compile_project(engine, work / "Archive")
        package(app, work, args.release, not args.skip_smoke)


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, RuntimeError, subprocess.SubprocessError, KeyError) as error:
        sys.exit(f"Unreal-Mac-Build fehlgeschlagen: {error}")
