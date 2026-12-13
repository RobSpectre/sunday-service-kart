"""Package and verify a desktop release locally. Print the publication command without running it."""

import argparse
import hashlib
from pathlib import Path
import runpy
import shlex
import subprocess
import sys
import tempfile


TOOLS = Path(__file__).resolve().parent
ROOT = TOOLS.parent
RELEASE = ROOT / "UnityClient/Builds/Release"
TARGETS = ("linux", "windows", "mac", "source")


def sha256(path):
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        while chunk := stream.read(1024 * 1024):
            digest.update(chunk)
    return digest.hexdigest()


def prepare(args):
    commit = subprocess.check_output(
        ["git", "rev-parse", "--verify", "--end-of-options", args.target + "^{commit}"],
        cwd=ROOT, text=True,
    ).strip()
    # Use the actual launcher contract, including its pinned public key.
    launcher = runpy.run_path(str(TOOLS / "linux-launcher.py"))
    signing = runpy.run_path(str(TOOLS / "sign-linux.py"))
    archives = runpy.run_path(str(TOOLS / "unity-package.py"))["ARCHIVES"]
    files = [RELEASE / ("Sunday-Service-Kart-" + archives[target]) for target in TARGETS]
    linux = files[0]
    signature = RELEASE / launcher["SIGNATURE"]
    files.append(signature)
    tag = launcher["installed"](RELEASE.parent / "Linux")
    if linux.name != launcher["ARCHIVE"] or linux != signing["PLAYER"] or signature != signing["SIGNATURE"]:
        raise ValueError("Launcher, packaging and signing filenames disagree")

    # Reject a missing or unrelated key before replacing any previous archives.
    key = signing["KEY"]
    if not key.is_file():
        raise ValueError(f"Missing release signing key at {key}")
    public = subprocess.check_output(["openssl", "pkey", "-in", key, "-pubout"], text=True)
    if public.strip() != launcher["PUBLIC_KEY"].strip():
        raise ValueError("Signing key does not match the public key pinned in the Linux launcher")

    subprocess.run([sys.executable, TOOLS / "unity-package.py", *TARGETS], cwd=ROOT, check=True)
    subprocess.run([sys.executable, TOOLS / "sign-linux.py"], cwd=ROOT, check=True)

    checksums = {path: sha256(path) for path in files}
    size = linux.stat().st_size
    if signature.stat().st_size != 64 or not 0 < size <= launcher["MAX_BYTES"]:
        raise ValueError("Linux archive or signature size is incompatible with the updater")
    with tempfile.TemporaryDirectory(dir=RELEASE) as tmp:
        work = Path(tmp)
        pem, manifest = work / "public.pem", work / "manifest"
        pem.write_text(launcher["PUBLIC_KEY"], encoding="ascii")
        manifest.write_bytes(f"{tag}\n{linux.name}\n{size}\n{checksums[linux]}\n".encode("ascii"))
        verified = subprocess.run([
            "openssl", "pkeyutl", "-verify", "-rawin", "-pubin", "-inkey", pem,
            "-in", manifest, "-sigfile", signature,
        ])
        if verified.returncode:
            raise ValueError("Linux signature failed verification against the launcher's pinned key")
        # Exercise the same layout, version and executable checks as an actual startup update.
        launcher["unpack"](linux, work / "player", tag)
        sums = RELEASE / "SHA256SUMS.txt"
        staged = work / sums.name
        staged.write_text("".join(f"{digest}  {path.name}\n" for path, digest in checksums.items()))
        staged.replace(sums)

    command = ["gh", "release", "create", tag, "--repo", launcher["REPO"],
               "--target", commit, "--prerelease"]
    if args.notes_file:
        command.extend(["--notes-file", str(args.notes_file.resolve())])
    command.extend(str(path.relative_to(ROOT)) for path in [*files, sums])
    print("Verified locally. To publish from the repository root, run")
    print(shlex.join(command))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--target", default="HEAD", help="Local revision for the printed command (default HEAD)")
    parser.add_argument("--notes-file", type=Path, help="Include a release notes file in the printed command")
    args = parser.parse_args()
    if args.notes_file and not args.notes_file.is_file():
        parser.error(f"Missing release notes file at {args.notes_file}")
    try:
        prepare(args)
    except (OSError, ValueError, subprocess.CalledProcessError) as exc:
        parser.error(f"Release preparation failed. Do not publish these files. {exc}")


if __name__ == "__main__":
    main()
