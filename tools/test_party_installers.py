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
import xml.etree.ElementTree as ET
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
                    for suffix in ("Setup.exe", "macOS.pkg", "Linux.run", "Party.html")}
        expected.add("race-tickets.pdf")
        self.assertEqual(set(release["FILES"].values()), expected)
        for name in expected | {"SHA256SUMS.txt"}:
            self.assertIn(f"/download/paintball-v{release['VERSION']}/{name})", urls)
        self.assertNotRegex(urls, r"\.zip|\.tar\.gz|desktop|ed25519")

    def test_public_checks_reject_archives_and_changed_bytes(self):
        with tempfile.TemporaryDirectory() as tmp:
            stage = Path(tmp)
            for name in release["FILES"].values():
                (stage / name).write_bytes({".exe": b"MZ", ".pkg": b"xar!", ".run": b"\x7fELF"}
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

    def test_bad_archive_digest_stops_before_compilation(self):
        with tempfile.TemporaryDirectory() as tmp:
            portable = Path(tmp)
            (portable / release["SUMS"]).write_text("")
            (portable / (installers.BASE + "Windows.zip")).write_bytes(b"bad archive")
            with self.assertRaisesRegex(ValueError, "checksum mismatch"):
                installers.build(portable, portable / "out", "0.20.1")


@unittest.skipUnless(VERSION, "set PAINTBALL_TEST_VERSION to the version in local portable archives")
class BuiltPlayers(unittest.TestCase):
    def test_public_stage_and_linux_lifecycle(self):
        installers.check_tools()
        portable = release["DIST"].parent / "Release"
        with tempfile.TemporaryDirectory(prefix="paintball-test-") as tmp:
            # Match build:party's separate source export without invoking Git or Unity.
            src = Path(tmp) / "export"
            for name in ("tools/paintball-linux.go", "tools/paintball.nsi", *map(str, (installers.ICON, installers.ICON_SMALL))):
                (src / name).parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(installers.ROOT / name, src / name)
            stage = Path(tmp) / "public"
            stage.mkdir()
            release["stage_public"](portable, stage, src, VERSION)
            subprocess.run(["sha256sum", "-c", release["SUMS"]], cwd=stage, check=True)

            # Use an independent XAR reader for the distribution and receipt XML.
            def xml(path):
                return ET.fromstring(subprocess.check_output(
                    [installers.program("7z"), "x", "-txar", "-so", stage / installers.MAC, path]))
            dist = xml("Distribution")
            package = xml("Paintball.pkg/PackageInfo")
            self.assertEqual(dist.find("pkg-ref").text, "#Paintball.pkg")
            self.assertEqual(package.get("identifier"), dist.find("pkg-ref").get("id"))
            self.assertEqual(package.get("install-location"), "/Applications")
            self.assertEqual(package.get("version"), VERSION)
            self.assertEqual(package.find("bundle-version/bundle").get("CFBundleIdentifier"), installers.BUNDLE)
            self.assertIsNone(package.find("scripts"))

            home = Path(tmp) / "test user"
            data = home / "data"
            env = dict(os.environ, HOME=str(home), XDG_DATA_HOME=str(data))
            installer = stage / installers.LINUX
            game = data / "sunday-service-kart-paintball"
            menu = data / "applications" / (game.name + ".desktop")
            player = game / "SundayServiceKart.x86_64"
            subprocess.run([installer], env=env, check=True)
            self.assertTrue(os.access(player, os.X_OK))
            self.assertIn(f'Exec="{player}"', menu.read_text())
            if shutil.which("desktop-file-validate"):
                subprocess.run(["desktop-file-validate", menu], check=True)
            self.assertEqual((game / "version.txt").read_text().strip(), VERSION)
            self.assertFalse((game / "linux-launcher.py").exists())
            self.assertEqual((game / "race-tickets.pdf").read_bytes(), (stage / "race-tickets.pdf").read_bytes())
            with tarfile.open(portable / (installers.BASE + "Linux.tar.gz"), "r:gz") as archive:
                for member in archive:
                    if member.isfile():
                        path = game / Path(member.name).relative_to(installers.GAME)
                        with archive.extractfile(member) as stream:
                            self.assertEqual(installers.digest(path), hashlib.file_digest(stream, "sha256").hexdigest(),
                                             member.name)
                        self.assertEqual(path.stat().st_mode & 0o700, member.mode & 0o700)
            player.unlink()
            subprocess.run([installer], env=env, check=True)
            self.assertTrue(os.access(player, os.X_OK))
            unrelated = game / "family.txt"
            unrelated.write_text("Keep me")
            for args in ([], ["--uninstall"]):
                result = subprocess.run([installer, *args], env=env, capture_output=True)
                self.assertNotEqual(result.returncode, 0)
                self.assertEqual(unrelated.read_text(), "Keep me")
            unrelated.unlink()
            subprocess.run([installer, "--uninstall"], env=env, check=True)
            self.assertFalse(game.exists())
            self.assertFalse(menu.exists())


if __name__ == "__main__":
    unittest.main()
