"""Focused release tests. Set PAINTBALL_TEST_VERSION to exercise local Release archives too."""
import hashlib
import os
import plistlib
from pathlib import Path
import runpy
import shutil
import stat
import subprocess
import tarfile
import tempfile
import unittest
import zipfile

import party_installers as installers

release = runpy.run_path(str(Path(__file__).with_name("party-release.py")))
VERSION = os.getenv("PAINTBALL_TEST_VERSION")


class PublicFiles(unittest.TestCase):
    def test_mono_settings_survive_packaging_and_match_mac_seal(self):
        packaging = runpy.run_path(str(Path(__file__).with_name("unity-package.py")))
        self.assertFalse(packaging["excluded"]("settings.map"))
        self.assertTrue(packaging["excluded"]("symbols.map"))
        with tempfile.TemporaryDirectory() as temp:
            contents = Path(temp)
            name = "MonoBleedingEdge/etc/mono/4.5/settings.map"
            path = contents / name
            path.parent.mkdir(parents=True)
            signature = contents / "_CodeSignature/CodeResources"
            signature.parent.mkdir()
            data = b"<settingsMap/>"
            record = {"hash2": hashlib.sha256(data).digest()}
            signature.write_bytes(plistlib.dumps({"files2": {name: record}}))
            with self.assertRaisesRegex(ValueError, "settings.map"):
                installers.verify_mac_resources(contents)
            path.write_bytes(data)
            installers.verify_mac_resources(contents)
            path.write_bytes(b"changed")
            with self.assertRaisesRegex(ValueError, "settings.map"):
                installers.verify_mac_resources(contents)

    def test_only_installers_and_extras(self):
        urls = release["links"]()
        expected = {"Sunday-Service-Kart-Paintball-" + suffix
                    for suffix in ("Setup.exe", "macOS.dmg", "Linux.deb", "Crossplay.html")}
        expected.add("race-tickets.pdf")
        self.assertEqual(set(release["FILES"].values()), expected)
        for name in expected | {"SHA256SUMS.txt"}:
            self.assertIn(f"/download/paintball-v{release['VERSION']}/{name})", urls)
        self.assertNotRegex(urls, r"\.zip|\.tar\.gz|desktop|ed25519")

    def test_public_checks_reject_archives_and_changed_bytes(self):
        with tempfile.TemporaryDirectory() as tmp:
            stage = Path(tmp)
            for name in release["FILES"].values():
                (stage / name).write_bytes({".exe": b"MZ", ".dmg": b"koly"+bytes(508), ".deb": b"!<arch>\n"}
                                           .get(Path(name).suffix, b"extra"))
            sums = stage / release["SUMS"]
            sums.write_text(release["checksums"](stage))
            release["verify"](stage)
            extra = stage / (installers.BASE + "Windows.zip")
            extra.touch()
            with self.assertRaisesRegex(ValueError, "Unexpected"):
                release["verify"](stage)
            extra.unlink()
            (stage / installers.WINDOWS).write_bytes(b"MZchanged")
            with self.assertRaisesRegex(ValueError, "checksums"):
                release["verify"](stage)
            (stage / installers.MAC).write_bytes(b"PK")
            sums.write_text(release["checksums"](stage))
            with self.assertRaisesRegex(ValueError, "format"):
                release["verify"](stage)

    def test_reject_wrong_edition_updater_unsafe_paths_and_stale_version(self):
        game = installers.GAME
        for name, mode in [("Sunday Service Kart/version.txt", stat.S_IFREG),
                           (game + "/SundayServiceKartLauncher.exe", stat.S_IFREG),
                           (game + "/../escape", stat.S_IFREG),
                           (game + "/$INSTDIR", stat.S_IFREG),
                           (game + "/link", stat.S_IFLNK),
                           (game + "/version.txt", stat.S_IFREG)]:
            with self.subTest(name=name), tempfile.TemporaryDirectory() as temp:
                archive = Path(temp) / "input.zip"
                with zipfile.ZipFile(archive, "w") as z:
                    info = zipfile.ZipInfo(name)
                    info.external_attr = (mode | 0o644) << 16
                    z.writestr(info, "0.20.1")
                with self.assertRaises(ValueError):
                    installers.unpack_zip(archive, Path(temp) / "unpacked", "0.21.0")
                self.assertFalse((Path(temp) / "unpacked/escape").exists())

    def test_linux_rejects_links_and_parent_traversal(self):
        for name, kind in (("link", tarfile.SYMTYPE), ("../escape", tarfile.REGTYPE)):
            with tempfile.TemporaryDirectory() as temp:
                path = Path(temp) / "portable.tar.gz"
                with tarfile.open(path, "w:gz") as archive:
                    item = tarfile.TarInfo(installers.GAME + "/" + name)
                    item.type = kind
                    archive.addfile(item)
                with self.assertRaisesRegex(ValueError, "Unexpected Linux"):
                    installers.unpack_linux(path, Path(temp), "0.28.0")

    def test_bad_archive_digest_stops_before_compilation(self):
        with tempfile.TemporaryDirectory() as tmp:
            portable = Path(tmp)
            (portable / release["SUMS"]).write_text("")
            (portable / (installers.BASE + "Windows.zip")).write_bytes(b"bad archive")
            with self.assertRaisesRegex(ValueError, "checksum mismatch"):
                installers.build(portable, portable / "out", "0.20.1")


@unittest.skipUnless(VERSION, "set PAINTBALL_TEST_VERSION to the version in local portable archives")
class BuiltPlayers(unittest.TestCase):
    def test_public_stage_and_linux_installation_files(self):
        installers.check_tools()
        portable = release["DIST"].parent / "Release"
        with tempfile.TemporaryDirectory(prefix="paintball-test-") as tmp:
            # Match build:party's separate source export without invoking Git or Unity.
            src = Path(tmp) / "export"
            for name in ("UnityClient/README.md", "tools/paintball.nsi", *map(str, (installers.ICON, installers.ICON_SMALL))):
                (src / name).parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(installers.ROOT / name, src / name)
            stage = Path(tmp) / "public"
            stage.mkdir()
            release["stage_public"](portable, stage, src, VERSION)
            subprocess.run(["sha256sum", "-c", release["SUMS"]], cwd=stage, check=True)
            deb = stage / installers.LINUX
            for field, expected in (("Package", installers.PACKAGE), ("Architecture", "amd64"), ("Version", VERSION)):
                self.assertEqual(subprocess.check_output(["dpkg-deb", "-f", deb, field], text=True).strip(), expected)
            dest = Path(tmp) / "extract"
            subprocess.run(["dpkg-deb", "-x", deb, dest], check=True)
            menu = dest / f"usr/share/applications/{installers.PACKAGE}.desktop"
            self.assertIn(f"Exec=/opt/{installers.PACKAGE}/SundayServiceKart.x86_64", menu.read_text())
            self.assertTrue(os.access(dest / "opt" / installers.PACKAGE / "SundayServiceKart.x86_64", os.X_OK))
            self.assertTrue((dest / f"usr/share/icons/hicolor/256x256/apps/{installers.PACKAGE}.png").is_file())


if __name__ == "__main__":
    unittest.main()
