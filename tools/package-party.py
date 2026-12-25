"""Assemble the local Paintball Party game set from already built players and HTML."""

import argparse
import hashlib
from pathlib import Path, PurePosixPath
import runpy
import shutil
import subprocess
import sys
import tarfile
import tempfile
import zipfile


TOOLS = Path(__file__).resolve().parent
ROOT = TOOLS.parent
RELEASE = ROOT / "UnityClient/Builds/Paintball/Release"
DESKTOP = runpy.run_path(str(TOOLS / "unity-package.py"))
HTML = "Sunday Service Kart - Paintball Party.html"
SERVER = "Sunday-Service-Kart-Paintball-Server.zip"
SUMS = "SHA256SUMS.txt"
TICKETS = "race-tickets.pdf"


def digest(path):
    hash_ = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            hash_.update(chunk)
    return hash_.hexdigest()


def check_paths(names, file):
    for name in names:
        parts = PurePosixPath(name).parts
        if not parts or parts[0] == "/" or ".." in parts or "\\" in name:
            raise ValueError(f"Invalid archive member in {file}: {name}")
        if any(DESKTOP["excluded"](p) or p.lower() in ("legacyaudio", "legacyart") for p in parts):
            raise ValueError(f"Unexpected file in {file}: {name}")


def verify(folder):
    web = folder / HTML
    DESKTOP["require"](web)
    tickets = folder / TICKETS
    DESKTOP["require"](tickets)
    files = [web, folder / SERVER, tickets]
    with zipfile.ZipFile(files[1]) as archive:
        runtime = {"server.mjs","paintball-rooms.mjs","rooms.mjs","catalog.js","package.json"}
        runtime.update(path.relative_to(ROOT).as_posix() for path in (ROOT/"node_modules/ws").rglob("*") if path.is_file())
        if "node_modules/ws/index.js" not in runtime or set(archive.namelist()) != runtime | { "Sunday Service Kart.html", "README.txt", "credits.txt", TICKETS}:
            raise ValueError("Unexpected server package contents")
        if archive.read(TICKETS) != tickets.read_bytes():
            raise ValueError("Server and standalone tickets differ")
        if archive.testzip() or archive.read("Sunday Service Kart.html") != web.read_bytes():
            raise ValueError("Server and standalone game differ")
    for target, suffix in DESKTOP["ARCHIVES"].items():
        file = folder / ("Sunday-Service-Kart-Paintball-" + suffix)
        print("Verifying", file.name, flush=True)
        files.append(file)
        if target == "linux":
            with tarfile.open(file, "r:gz") as archive:
                members = archive.getmembers()
                if not any(m.name.endswith("/SundayServiceKart.x86_64") and m.mode & 0o111 for m in members):
                    raise ValueError("Linux player needs execute permission")
                names = [m.name for m in members]
        else:
            with zipfile.ZipFile(file) as archive:
                bad = archive.testzip()
                if bad:
                    raise ValueError(f"Corrupt ZIP member: {bad}")
                names = archive.namelist()
        check_paths(names, file.name)
        if not any(name.endswith("/" + TICKETS) for name in names):
            raise ValueError(f"Missing race tickets in {file.name}")
        paths = [p for p in names if "/StreamingAssets/Routes/" in p and p.endswith(".json")]
        if len(paths) != DESKTOP["COURSES"]:
            raise ValueError(f"Incomplete route set in {file.name}")
    return files, "".join(f"{digest(file)}  {file.name}\n" for file in files)


def assemble():
    RELEASE.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=RELEASE) as tmp:
        stage = Path(tmp)
        shutil.copyfile(ROOT / "Sunday Service Kart.html", stage / HTML)
        shutil.copyfile(ROOT / "docs" / TICKETS, stage / TICKETS)
        for tool in ("package-server.py", "unity-package.py"):
            subprocess.run([sys.executable, TOOLS / tool, "--output-dir", stage], cwd=ROOT, check=True)
        files, checksums = verify(stage)
        (stage / SUMS).write_text(checksums, encoding="utf-8")
        # A missing player or failed check leaves the previous set untouched.
        for file in [*files, stage / SUMS]:
            file.replace(RELEASE / file.name)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="Verify an existing set without repackaging")
    args = parser.parse_args()
    try:
        if args.check:
            _, text = verify(RELEASE)
            if text != (RELEASE / SUMS).read_text(encoding="utf-8"):
                raise ValueError("The files do not match the recorded checksums")
        else:
            assemble()
        print("Verified Paintball Party in", RELEASE)
    except (OSError, ValueError, subprocess.CalledProcessError, zipfile.BadZipFile, tarfile.TarError) as exc:
        parser.error(str(exc))
