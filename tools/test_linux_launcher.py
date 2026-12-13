"""Offline Linux updater tests. Run with python3 -B tools/test_linux_launcher.py."""

import hashlib
from functools import partial
import importlib.util
import io
import json
from pathlib import Path
import subprocess
import tempfile
import tarfile
import unittest
from unittest.mock import patch


spec = importlib.util.spec_from_file_location("linux_launcher", Path(__file__).with_name("linux-launcher.py"))
launcher = importlib.util.module_from_spec(spec)
spec.loader.exec_module(launcher)

TAG = "v0.10.0-desktop"
BASE = f"https://github.com/RobSpectre/sunday-service-kart/releases/download/{TAG}/"
# Span multiple read buffers, with a short final chunk.
PAYLOAD = bytes(range(256)) * 2049
DIGEST = hashlib.sha256(PAYLOAD).hexdigest()
CANDIDATE = (TAG, len(PAYLOAD), DIGEST)


def release(tag=TAG):
    return {
        "tag_name": tag, "draft": False, "prerelease": True,
        "assets": [
            {"name": "Sunday-Service-Kart-Linux.tar.gz", "state": "uploaded",
             "size": len(PAYLOAD), "digest": f"sha256:{DIGEST}"},
            {"name": "Linux.ed25519", "state": "uploaded", "size": 64},
        ],
    }


class ReleaseTests(unittest.TestCase):
    def test_installed_version(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            (root / "version.txt").write_text("0.10.0\n")
            self.assertEqual(launcher.installed(root), TAG)
            (root / "version.txt").write_text("0.10.0-preview")
            with self.assertRaises(ValueError):
                launcher.installed(root)

    def test_only_https_release_redirects(self):
        redirect = launcher.AssetRedirect().redirect_request
        request = launcher.Request(BASE + launcher.ARCHIVE)
        asset = "https://release-assets.githubusercontent.com/example"
        self.assertEqual(redirect(request, None, 302, "", {}, asset).full_url, asset)
        for url in ["http://github.com/file", "https://github.com.example.org/file"]:
            with self.subTest(url=url), self.assertRaises(ValueError):
                redirect(request, None, 302, "", {}, url)

    def test_feed_selects_highest_numeric_desktop_preview(self):
        releases = [
            dict(release("v9.0.0"), prerelease=False),
            dict(release("v3.0.0-desktop"), draft=True),
            release(), release("v0.9.9-desktop"),
        ]
        with patch.object(launcher, "fetch", return_value=io.BytesIO(json.dumps(releases).encode())) as fetch:
            self.assertEqual(launcher.check("v0.8.0-desktop"), CANDIDATE)
            fetch.assert_called_once_with(launcher.FEED, 3)

    def test_no_downgrade_or_repeat(self):
        self.assertIsNone(launcher.latest([release(), release("v0.2.0-desktop")], TAG))

    def test_missing_unfinished_or_invalid_assets_are_skipped(self):
        for index, change in [
            (0, None), (1, None), (0, {"state": "new"}), (1, {"state": "new"}),
            (1, {"size": 63}), (0, {"digest": None}), (0, {"digest": "sha256:bad"}),
            (0, {"size": 0}), (0, {"size": launcher.MAX_BYTES + 1}),
        ]:
            with self.subTest(index=index, change=change):
                newer = release("v0.11.0-desktop")
                if change is None:
                    newer["assets"].pop(index)
                else:
                    newer["assets"][index].update(change)
                self.assertEqual(launcher.latest([newer, release()], "v0.9.0-desktop"), CANDIDATE)


class SignatureTests(unittest.TestCase):
    def test_signed_release_and_tampering(self):
        with tempfile.TemporaryDirectory() as tmp:
            folder = Path(tmp)
            # The temporary key stays in memory. OpenSSL receives it on stdin.
            openssl = "/usr/bin/openssl"
            private = subprocess.check_output([openssl, "genpkey", "-algorithm", "ED25519"])
            public = subprocess.check_output([openssl, "pkey", "-pubout"], input=private).decode("ascii")
            message = folder / "manifest"
            message.write_bytes(f"{TAG}\nSunday-Service-Kart-Linux.tar.gz\n{len(PAYLOAD)}\n{DIGEST}\n".encode("ascii"))
            signature = subprocess.check_output(
                [openssl, "pkeyutl", "-sign", "-rawin", "-inkey", "/dev/stdin", "-in", message],
                input=private,
            )
            with patch.object(launcher, "PUBLIC_KEY", public):
                with patch.object(launcher, "fetch", return_value=io.BytesIO(signature)) as fetch:
                    self.assertEqual(launcher.verify(folder, CANDIDATE), BASE + launcher.ARCHIVE)
                    fetch.assert_called_once_with(BASE + "Linux.ed25519", 6)
                quiet_run = partial(subprocess.run, stderr=subprocess.PIPE)
                for candidate, body in [
                    (("v0.10.1-desktop", len(PAYLOAD), DIGEST), signature),
                    ((TAG, len(PAYLOAD) + 1, DIGEST), signature),
                    ((TAG, len(PAYLOAD), "0" * 64), signature),
                    (CANDIDATE, bytes([signature[0] ^ 1]) + signature[1:]),
                ]:
                    with self.subTest(candidate=candidate), patch.object(launcher, "fetch", return_value=io.BytesIO(body)):
                        with patch.object(launcher.subprocess, "run", quiet_run), self.assertRaises(subprocess.CalledProcessError):
                            launcher.verify(folder, candidate)

    def test_signature_must_be_exactly_64_bytes(self):
        for size in (0, 63, 65):
            with self.subTest(size=size), tempfile.TemporaryDirectory() as tmp:
                with patch.object(launcher, "fetch", return_value=io.BytesIO(bytes(size))):
                    with self.assertRaises(ValueError):
                        launcher.verify(Path(tmp), CANDIDATE)


class DownloadTests(unittest.TestCase):
    def test_multichunk_download(self):
        with tempfile.TemporaryDirectory() as tmp:
            with patch.object(launcher, "fetch", return_value=io.BytesIO(PAYLOAD)):
                path = launcher.download(Path(tmp), BASE + launcher.ARCHIVE, CANDIDATE)
                self.assertEqual(path, Path(tmp) / launcher.ARCHIVE)
                self.assertEqual(path.read_bytes(), PAYLOAD)

    def test_corrupt_truncated_or_oversized_downloads_fail(self):
        for data in (PAYLOAD[:-1] + b"!", PAYLOAD[:-1], PAYLOAD + b"!"):
            with self.subTest(length=len(data)), tempfile.TemporaryDirectory() as tmp:
                with patch.object(launcher, "fetch", return_value=io.BytesIO(data)):
                    with self.assertRaises(ValueError):
                        launcher.download(Path(tmp), BASE + launcher.ARCHIVE, CANDIDATE)


class InstallTests(unittest.TestCase):
    def setUp(self):
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        self.path = Path(work.name)
        self.archive = self.path / launcher.ARCHIVE
        self.stage = self.path / "stage"
        self.game = self.path / "Sunday Service Kart"
        self.game.mkdir()
        (self.game / "version.txt").write_text("0.2.0")
        (self.game / "keep").write_text("Original player")

    def package(self, extra=None):
        with tarfile.open(self.archive, "w:gz") as tar:
            for name in ("version.txt", "kart.png", launcher.PLAYER, "sunday-service-kart",
                         "UnityPlayer.so", "SundayServiceKart_Data/Managed/Assembly-CSharp.dll",
                         "SundayServiceKart_Data/StreamingAssets/Routes/8.json"):
                info = tarfile.TarInfo("Sunday Service Kart/" + name)
                info.size = 6
                info.mode = 0o755
                tar.addfile(info, io.BytesIO(b"0.10.0"))
            if extra:
                tar.addfile(extra)

    def test_valid_replacement_and_retained_backup(self):
        self.package()
        launcher.unpack(self.archive, self.stage, TAG)
        saved = launcher.swap(self.game, self.stage, launcher.installed(self.game))
        self.assertEqual(launcher.installed(self.game), TAG)
        self.assertEqual(saved.name, "Sunday Service Kart-0.2.0")
        self.assertEqual((saved / "keep").read_text(), "Original player")

    def test_never_replace_existing_backup(self):
        self.package()
        launcher.unpack(self.archive, self.stage, TAG)
        (self.path / "Sunday Service Kart-0.2.0").mkdir()
        with self.assertRaises(FileExistsError):
            launcher.swap(self.game, self.stage, launcher.installed(self.game))
        self.assertEqual(launcher.installed(self.game), "v0.2.0-desktop")

    def test_reject_mismatched_archive_version(self):
        self.package()
        with self.assertRaises(ValueError):
            launcher.unpack(self.archive, self.stage, "v0.10.1-desktop")

    def test_disallow_links_and_paths_outside_the_player(self):
        for i, (name, kind) in enumerate([("lib", tarfile.SYMTYPE), ("file", tarfile.LNKTYPE),
                                           ("../escaped", tarfile.REGTYPE), ("sock", tarfile.FIFOTYPE)]):
            info = tarfile.TarInfo("Sunday Service Kart/" + name)
            info.type, info.linkname = kind, "../keep"
            self.package(info)
            with self.assertRaises(ValueError):
                launcher.unpack(self.archive, self.path / str(i), TAG)
            self.assertFalse((self.path / "escaped").exists())

    def test_no_update_switch_starts_the_existing_player_with_arguments(self):
        import shutil
        exe = self.game / launcher.PLAYER
        exe.write_text('#!/bin/sh\nprintf "%s %s" "$1" "$2"\n')
        exe.chmod(0o755)
        script = self.game / "sunday-service-kart"
        shutil.copy2(launcher.__file__, script)
        command = ["/usr/bin/python3", "-I", script, "--no-update", "launch", "OK"]
        self.assertEqual(subprocess.check_output(command), b"launch OK")


if __name__ == "__main__":
    unittest.main()
