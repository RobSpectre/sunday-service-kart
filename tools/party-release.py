"""Build Paintball Party from one revision and publish portable players only."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT / "UnityClient"
DIST = PROJECT / "Builds/Paintball/Distribute"
REPO = "RobSpectre/sunday-service-kart"
BRANCH = "kid-friendly"
VERSION = re.search(r"^  bundleVersion: (\d+\.\d+\.\d+)$",
                    (PROJECT / "ProjectSettings/ProjectSettings.asset").read_text(), re.M)[1]
TAG = "paintball-v" + VERSION
URL = f"https://github.com/{REPO}/releases"
BASE = "Sunday-Service-Kart-Paintball-"
HTML = BASE + "Party.html"
FILES = {
    "Windows ZIP": BASE + "Windows.zip",
    "macOS ZIP": BASE + "macOS.zip",
    "Linux tar.gz": BASE + "Linux.tar.gz",
    "Offline HTML": HTML,
    "Race tickets": "race-tickets.pdf",
}
SUMS = "SHA256SUMS.txt"


def output(*args):
    return subprocess.check_output(args, cwd=ROOT, text=True).strip()


def links():
    links = [f"[{label}]({URL}/download/{TAG}/{name})" for label, name in FILES.items()]
    links.append(f"[Checksums]({URL}/download/{TAG}/{SUMS})")
    return f"## [Download Paintball Party {VERSION}]({URL}/tag/{TAG})\n\n" + " · ".join(links)


def readme(update=False):
    path = ROOT / "README.md"
    old = path.read_text()
    new, count = re.subn(r"(?s)<!-- paintball-downloads -->.*?<!-- /paintball-downloads -->",
                         f"<!-- paintball-downloads -->\n{links()}\n<!-- /paintball-downloads -->", old)
    if count != 1:
        raise ValueError("Expected one downloads section")
    if update:
        path.write_text(new)
    elif old != new:
        raise ValueError("Update the README with npm run links:party")


def digest(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()


def checksums(folder):
    return "".join(f"{digest(folder / file)}  {file}\n" for file in FILES.values())


def verify(folder):
    if checksums(folder) != (folder / SUMS).read_text():
        raise ValueError("Distribution checksums do not match")


def build(sha, folder):
    editor_version = (PROJECT / "ProjectSettings/ProjectVersion.txt").read_text().split()[1]
    editor = Path(os.environ.get("UNITY_EDITOR", Path.home() / "Unity/Hub/Editor" / editor_version / "Editor/Unity"))
    if not os.access(editor, os.X_OK):
        raise ValueError(f"Set UNITY_EDITOR to the Unity {editor_version} executable")
    DIST.mkdir(parents=True, exist_ok=True)
    # The working checkout may contain stale imports or players from another edition.
    with tempfile.TemporaryDirectory(prefix="paintball-") as tmp:
        src = Path(tmp)
        def run(*args):
            print("+", *args, flush=True)
            subprocess.run(args, cwd=src, check=True)
        run("git", "-C", ROOT, "archive", "--format=tar", "-o", src / "source.tar", sha)
        run("tar", "-xf", "source.tar")
        run("npm", "ci")
        run("npm", "test")
        run("npm", "run", "unity:prepare")
        run("npm", "run", "build")
        run("npm", "run", "test:browser")
        for target in ("Linux64", "Win64", "OSXUniversal"):
            log = DIST / f"{sha}-{target}.log"
            run(editor, "-batchmode", "-nographics", "-quit", "-projectPath", src / "UnityClient",
                "-buildTarget", target, "-executeMethod", "SundayServiceKart.BuildClient.Build", "-logFile", log)
        run(sys.executable, "tools/package-party.py")
        release = src / "UnityClient/Builds/Paintball/Release"
        # Keep the usual local download folder current, including the server
        # and prepared source project, after package-party validates the set.
        local = DIST.parent / "Release"
        local.mkdir(exist_ok=True)
        with tempfile.TemporaryDirectory(dir=local) as tmp_release:
            for asset in release.iterdir():
                staged = Path(tmp_release) / asset.name
                shutil.copyfile(asset, staged)
                staged.replace(local / asset.name)
        # Stage an explicit public file list. Keep server and Unity source archives local.
        with tempfile.TemporaryDirectory(dir=DIST) as staging:
            stage = Path(staging)
            for file in FILES.values():
                source = "Sunday Service Kart - Paintball Party.html" if file == HTML else file
                shutil.copyfile(release / source, stage / file)
            (stage / SUMS).write_text(checksums(stage))
            verify(stage)
            folder.mkdir(exist_ok=True)
            for name in [*FILES.values(), SUMS]:
                (stage / name).replace(folder / name)
    print("Verified", folder)


def publish(sha, folder):
    verify(folder)
    def api(endpoint, *args):
        return json.loads(output("gh", "api", f"repos/{REPO}/{endpoint}", *args))

    def require_branch():
        if output("git", "branch", "--show-current") != BRANCH or api(f"commits/{BRANCH}")["sha"] != sha:
            raise ValueError("Push the current kid-friendly commit before publishing")
    require_branch()
    notes = links() + "\n\nExtract the entire archive and open the game. Keep its data folder alongside it. " \
        "For the browser, save the HTML and open it locally. The portable players have no automatic updater.\n\n" \
        f"[Playing and controls](https://github.com/{REPO}/blob/{TAG}/UnityClient/README.md)"
    title = "Sunday Service Kart · Paintball Party " + VERSION
    # Never overwrite a published download. Resume an interrupted draft only for this commit.
    drafts = [r for r in api("releases?per_page=100") if r["tag_name"] == TAG]
    if drafts:
        release = drafts[0]
        if not release["draft"] or release["target_commitish"] != sha or release["name"] != title:
            raise ValueError(f"{TAG} already exists. Use a new version.")
    else:
        release = api("releases", "-X", "POST", "-f", f"tag_name={TAG}", "-f", f"target_commitish={sha}",
                      "-f", f"name={title}", "-f", f"body={notes}", "-F", "draft=true",
                      "-F", "prerelease=true", "-f", "make_latest=false")
    endpoint = f"releases/{release['id']}"
    expected = {name: "sha256:" + digest(folder / name) for name in [*FILES.values(), SUMS]}
    existing = {asset["name"]: asset["digest"] for asset in release["assets"]}
    if not existing.items() <= expected.items():
        raise ValueError("Draft has unexpected files or different checksums")
    for name in expected:
        if name not in existing:
            print("Uploading", name, flush=True)
            subprocess.run(["gh", "release", "upload", TAG, str(folder / name), "--repo", REPO], check=True)
    current = api(endpoint)
    if not current["draft"] or current["target_commitish"] != sha or current["tag_name"] != TAG or \
            {a["name"]: a["digest"] for a in current["assets"] if a["state"] == "uploaded"} != expected or \
            len(current["assets"]) != len(expected):
        raise ValueError("Draft did not match the verified build. Leaving it unpublished.")
    require_branch()
    published = api(endpoint, "-X", "PATCH", "-F", "draft=false", "-F", "prerelease=true", "-f", "make_latest=false")
    print(published["html_url"])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("command", choices=["links", "check-links", "build", "publish"])
    cmd = parser.parse_args().command
    readme(cmd == "links")
    if cmd in ("links", "check-links"):
        return
    if output("git", "status", "--porcelain", "--untracked-files=no"):
        raise ValueError("Commit tracked changes before building or publishing")
    sha = output("git", "rev-parse", "HEAD")
    (build if cmd == "build" else publish)(sha, DIST / sha)


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, subprocess.CalledProcessError) as e:
        sys.exit(str(e))
