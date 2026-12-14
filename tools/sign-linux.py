"""Sign the packaged Linux player for the Sunday Service Kart startup updater."""

import hashlib
from pathlib import Path
import re
import subprocess
import tarfile
import tempfile


RELEASE = Path(__file__).resolve().parents[1] / "UnityClient/Builds/Release"
PLAYER = RELEASE / "Sunday-Service-Kart-Linux.tar.gz"
SIGNATURE = RELEASE / "Linux.ed25519"
KEY = Path.home() / ".config/sunday-service-kart/linux-release.pem"


def release_message(player):
    with player.open("rb") as src:
        with tarfile.open(fileobj=src, mode="r:gz") as archive:
            versions = [entry for entry in archive if entry.name == "Sunday Service Kart/version.txt"]
            if len(versions) != 1 or not versions[0].isfile() or not 0 < versions[0].size <= 64:
                raise ValueError("Expected one short version.txt file in the packaged player")
            with archive.extractfile(versions[0]) as version_file:
                version = version_file.read().decode("ascii").strip()
        if not re.fullmatch(r"(?:0|[1-9][0-9]*)(?:\.(?:0|[1-9][0-9]*)){2}", version):
            raise ValueError("Expected a numeric major.minor.patch release version")
        src.seek(0)
        digest = hashlib.sha256()
        while chunk := src.read(1024 * 1024):
            digest.update(chunk)
        size = src.tell()
    tag = f"v{version}-desktop"
    return f"{tag}\n{player.name}\n{size}\n{digest.hexdigest()}\n".encode("ascii")


def sign(message, destination):
    # Ed25519 one-shot signing needs a seekable input with a known size.
    with tempfile.TemporaryDirectory(dir=RELEASE) as work:
        manifest = Path(work) / "manifest"
        manifest.write_bytes(message)
        result = subprocess.run(
            ["openssl", "pkeyutl", "-sign", "-rawin", "-inkey", str(KEY), "-in", str(manifest)],
            check=True, stdout=subprocess.PIPE,
        )
        if len(result.stdout) != 64:
            raise ValueError("Expected a 64-byte Ed25519 signature")
        staged = Path(work) / destination.name
        staged.write_bytes(result.stdout)
        staged.replace(destination)


def main():
    message = release_message(PLAYER)
    sign(message, SIGNATURE)
    print(message.decode("ascii"), end="")
    print(SIGNATURE)


if __name__ == "__main__":
    main()
