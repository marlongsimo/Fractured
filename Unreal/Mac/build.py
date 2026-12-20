"""Dedicated UE 5.5 macOS/arm64 Development builder. No signing secrets in files."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import platform
import plistlib
import re
import shutil
import struct
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]
PROJECT = ROOT / "Unreal"
UPROJECT = PROJECT / "FracturedUE.uproject"
OUT = ROOT / "Builds/UnrealMac"
NAME = "Fractured-UE-0.1.0-arm64.dmg"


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
    require((version["MajorVersion"], version["MinorVersion"]) == (5, 5), "UE 5.5 erforderlich.")
    for tool in ("xcodebuild", "xcrun", "bash", "lipo", "codesign", "file", "ditto", "hdiutil"):
        require(shutil.which(tool), f"Werkzeug fehlt: {tool}")
    xcode = run("xcodebuild", "-version", capture=True)
    number = re.search(r"Xcode (\d+)\.(\d+)", xcode)
    require(number and tuple(map(int, number.groups())) >= (15, 2), "Xcode ab 15.2 erforderlich.")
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


def baked_files(baked):
    payload = [p for p in baked.rglob("*") if p.is_file() and not p.name.startswith(".")]
    for rel in ("Map/World.fhm", "Arms/Arms.fhm", "Enemy/Vex.fhm"):
        require((baked / rel).is_file(), f"Pflichtdatei fehlt: {rel}")
    for path in payload:
        size = path.stat().st_size
        require(size > 0, f"Leere Datei: {path}")
        if path.suffix != ".fhm":
            continue
        with path.open("rb") as stream:
            header = stream.read(16)
        require(len(header) == 16, f"FHM-Kopf fehlt: {path}")
        magic, vertices, indices, frames = struct.unpack("<4sIII", header)
        require(magic == b"FHM1" and 3 <= vertices <= 1000000 and indices >= 3 and indices % 3 == 0
                and 1 <= frames <= 512 and size == 16 + 4*indices + 3*vertices + 12*vertices*frames,
                f"Ungültiger FHM-Kopf oder falsche Dateigröße: {path}")
    return payload


def compile_project(engine, archive):
    print("Bereite Neo Harbor und die Spieldaten vor.", flush=True)
    run("bash", PROJECT / "Tools/prepare.sh")
    baked = PROJECT / "Content/Baked"
    payload = baked_files(baked)
    scripts = engine / "Build/BatchFiles"
    run("bash", scripts / "Mac/Build.sh", "FracturedUEEditor", "Mac", "Development",
        f"-Project={UPROJECT}", "-Architecture=arm64", "-WaitMutex", "-NoHotReloadFromIDE")
    run(engine / "Binaries/Mac/UnrealEditor.app/Contents/MacOS/UnrealEditor",
        UPROJECT, "-run=pythonscript", f"-script={PROJECT / 'Tools/create_material.py'}",
        "-unattended", "-nop4", "-nosplash")
    material = PROJECT / "Content/Prototype/M_Harbor.uasset"
    require(material.is_file() and material.stat().st_size > 0, "Das Editor-Material M_Harbor fehlt.")
    run("bash", scripts / "RunUAT.sh", "BuildCookRun", f"-project={UPROJECT}",
        "-target=FracturedUE", "-platform=Mac", "-clientconfig=Development",
        "-architecture=arm64", "-ubtargs=-architecture=arm64", "-map=/Engine/Maps/Entry",
        "-build", "-cook", "-stage", "-pak", "-package", "-archive",
        f"-archivedirectory={archive}", "-unattended", "-nop4", "-utf8output", "-NoCodeSign")
    candidates = []
    for app in archive.rglob("*.app"):
        if any(parent.suffix == ".app" for parent in app.parents):
            continue
        if app.name in ("FracturedUE.app", "FracturedUE-Mac-Development.app"):
            candidates.append(app)
    require(len(candidates) == 1, f"Genau eine archivierte FracturedUE-App erwartet, gefunden: {candidates}")
    app = candidates[0]
    # Do not silently package just a launcher with external staged content.
    packs = list(app.rglob("*.pak"))
    require(packs, "Keine Paks im App-Bundle. Unreal-Archivlayout prüfen.")
    missing = {p.relative_to(PROJECT).as_posix().lower() for p in payload}
    for pak in packs:
        listing = run(engine / "Binaries/Mac/UnrealPak", pak, "-List", capture=True).lower()
        listing = listing.replace("\\", "/")
        # UE may store a common prefix as its mount point.
        mount = re.search(r"mount point\s*[:=]?\s*(\S+)", listing)
        prefix = mount.group(1).strip('"').rstrip("/") if mount else ""
        for path in re.findall(r'"([^"\r\n]+)"', listing):
            for candidate in (path, prefix + "/" + path):
                entry = candidate.split("/")
                if "content" in entry:
                    missing.discard("/".join(entry[entry.index("content"):]))
        if not missing:
            break
    require(not missing, f"Baked-Dateien im Pak nicht gefunden: {sorted(missing)[:4]}")
    return app


def executable(app):
    info = app / "Contents/Info.plist"
    with info.open("rb") as stream:
        name = plistlib.load(stream)["CFBundleExecutable"]
    require(name in ("FracturedUE", "FracturedUE-Mac-Development"), f"Unerwartetes Programm: {name}")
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
    app = volume / "FracturedUE.app"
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
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--release", action="store_true", help="Developer ID und Apple-Notarisierung")
    mode.add_argument("--skip-smoke", action="store_true", help="lokal ohne grafischen Starttest")
    args = parser.parse_args()
    engine = preflight(args.release)
    OUT.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=OUT, prefix=".ue-") as directory:
        work = Path(directory)
        app = compile_project(engine, work / "Archive")
        package(app, work, args.release, not args.skip_smoke)


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, RuntimeError, subprocess.SubprocessError, KeyError) as error:
        sys.exit(f"Unreal-Mac-Build fehlgeschlagen: {error}")
