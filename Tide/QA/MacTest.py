"""Offline checks for the macOS pipeline. No Apple, Epic or GitHub calls."""
import hashlib
import json
import os
from pathlib import Path
import plistlib
import shutil
import tempfile
import unittest
from unittest.mock import patch

import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"Tools"))
import Mac as build


class BuilderTest(unittest.TestCase):
    def setUp(self):
        scratch = tempfile.TemporaryDirectory(prefix="UE test ")
        self.addCleanup(scratch.cleanup)
        root = Path(scratch.name)
        project = root / "Unreal"
        engine = root / "UE 5.9/Engine"
        self.engine = engine
        self.calls = []
        self.arch = "arm64"
        self.status = "Accepted"
        self.marker = "FRACTURED_UE_SMOKE_OK"
        self.material = True
        self.archive = True
        self.create(project / "Tide.uproject", "{}")
        self.create(engine / "Build/Build.version", '{"MajorVersion":5,"MinorVersion":9}')
        for tool in ("Build/BatchFiles/Mac/Build.sh", "Build/BatchFiles/RunUAT.sh",
                     "Binaries/Mac/UnrealEditor.app/Contents/MacOS/UnrealEditor",
                     "Binaries/Mac/UnrealPak"):
            self.create(engine / tool)
        for override in (
            patch.multiple(build, ROOT=root, PROJECT=project, UPROJECT=project / "Tide.uproject",
                           OUT=root / "Builds/UnrealMac", run=self.fake_run),
            patch.dict(os.environ, {"UE_ROOT": str(engine.parent),
                                    "DEVELOPER_ID_APPLICATION": "Developer ID Application: Example",
                                    "NOTARY_PROFILE": "offline-test"}),
            patch("platform.system", return_value="Darwin"),
            patch("platform.machine", return_value="arm64"),
            patch("shutil.which", side_effect=lambda name: "/mock/" + name),
        ):
            override.start()
            self.addCleanup(override.stop)

    def create(self, path, text="data"):
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text)
        return path

    def fake_run(self, *args, **kwargs):
        self.calls.append([str(arg) for arg in args])
        tool = Path(args[0]).name
        if tool == "xcodebuild":
            return "Xcode 26.1.1"
        if tool == "security":
            return os.environ["DEVELOPER_ID_APPLICATION"]
        if tool == "bash":
            script = Path(args[1]).name
            if script == "Build.sh":
                self.assertIn("TideEditor", args)
            elif script == "RunUAT.sh":
                for option in ("BuildCookRun", "-build", "-cook", "-package", "-stage", "-pak",
                               "-archive", "-map=/Game/Tide/Maps/NeoHarbor", "-clientconfig=Development"):
                    self.assertIn(option, args)
                if self.archive:
                    dest = next(arg.split("=", 1)[1] for arg in args if str(arg).startswith("-archivedirectory="))
                    body = Path(dest) / "Mac/Tide.app/Contents"
                    self.create(body / "MacOS/Tide").chmod(0o755)
                    self.create(body / "UE/Tide/Content/Paks/Tide-Mac.pak")
                    (body / "Info.plist").write_bytes(plistlib.dumps({"CFBundleExecutable": "Tide"}))
            else:
                self.fail(script)
        elif tool == "UnrealEditor":
            if "-game" in args:
                self.assertIn(build.MAP,args)
            elif self.material:
                self.assertTrue(any(str(a).startswith("-ExecutePythonScript=") for a in args))
                self.create(build.PROJECT / "Content/Tide/Maps/NeoHarbor.umap")
                self.create(build.PROJECT / "Saved/TideReady.txt", build.MAP)
        elif tool == "ditto":
            if "-c" in args:
                self.create(args[-1])
            else:
                shutil.copytree(args[1], args[2])
        elif tool == "lipo":
            return self.arch
        elif tool == "file":
            return "Mach-O executable" if args[-1].name == "Tide" else "data"
        elif tool == "Tide":
            self.assertIn("-FracturedSmoke", args)
            self.create(Path(next(x[8:] for x in args[1:] if x.startswith("-abslog="))), self.marker)
        elif tool == "xcrun" and args[1] == "notarytool":
            return json.dumps({"status": self.status})
        elif tool == "hdiutil" and args[1] == "create":
            self.create(args[-1], "mock disk image")
        elif tool not in ("hdiutil", "xcrun", "spctl", "codesign"):
            self.fail(tool)

    def invoke(self, *args):
        with patch("sys.argv", ["build.py", *args]):
            build.main()

    def test_local(self):
        self.invoke("--dmg")
        path = build.OUT / build.NAME
        digest = hashlib.sha256(path.read_bytes()).hexdigest()
        self.assertEqual((build.OUT / (build.NAME + ".sha256")).read_text(), f"{digest}  {build.NAME}\n")
        self.assertFalse(any("submit" in call for call in self.calls))
        self.assertTrue(any("-FracturedSmoke" in call for call in self.calls))
        self.assertTrue(any(call[:2] == ["hdiutil", "verify"] for call in self.calls))

    def test_no_graphics(self):
        self.invoke("--skip-smoke")
        self.assertFalse(any("-FracturedSmoke" in call for call in self.calls))

    def test_release(self):
        self.invoke("--release")
        self.assertEqual(2, sum("submit" in call for call in self.calls))
        self.assertEqual(2, sum("staple" in call for call in self.calls))
        self.assertEqual(2, sum("validate" in call for call in self.calls))

    def test_failures_block_publication(self):
        for key, bad in (("arch", "x86_64"), ("arch", "x86_64 arm64"), ("status", "Rejected"),
                         ("marker", "FRACTURED_UE_SMOKE_FAILED"),
                         ("material", False), ("archive", False)):
            with self.subTest(key=key, bad=bad), patch.object(self, key, bad):
                asset = build.PROJECT / "Content/Tide/Maps/NeoHarbor.umap"
                if asset.exists():
                    asset.unlink()
                with self.assertRaises(RuntimeError):
                    self.invoke("--release")
                self.assertFalse((build.OUT / build.NAME).exists())

    def test_start_then_reuse(self):
        self.invoke()
        self.invoke()
        self.assertEqual(1,sum(any(a.startswith("-ExecutePythonScript=") for a in c) for c in self.calls))
        self.assertEqual(2,sum("-game" in c for c in self.calls))
        self.assertFalse(any("BuildCookRun" in c for c in self.calls))

    def test_wrong_version(self):
        self.create(self.engine / "Build/Build.version", '{"MajorVersion":5,"MinorVersion":4}')
        with self.assertRaises(RuntimeError):
            self.invoke("--dmg")
        self.assertFalse(self.calls)


if __name__ == "__main__":
    unittest.main()
