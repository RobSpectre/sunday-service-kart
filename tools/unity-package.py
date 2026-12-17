"""Package existing BuildClient players or a prepared Unity project without running Unity."""

import argparse
import gzip
import json
import math
import os
from pathlib import Path
import shutil
import stat
import tarfile
import tempfile
import time
import zipfile


PROJECT = Path(__file__).resolve().parents[1] / "UnityClient"
VEHICLES = 16
COURSES = 15
ITEM_MODELS = 21  # 18 box items plus the beer can, Temperance token and wrench.
ARCHIVES = {
    "linux": "Linux.tar.gz",
    "windows": "Windows.zip",
    "mac": "macOS.zip",
    "source": "Unity-Source.zip",
}
PLAYERS = {
    "linux": ("Linux", "SundayServiceKart.x86_64"),
    "windows": ("Windows", "SundayServiceKart.exe"),
    "mac": ("Mac", "Sunday Service Kart.app"),
}


def require(path):
    if not path.is_file() or not path.stat().st_size:
        raise ValueError(f"Missing or empty release input: {path}")


def check_streaming(streaming):
    # A stale player built before the kart/driver split would otherwise look
    # complete. Also require edge elevations on the main road and both forks.
    for kind, count in (("course", COURSES), ("vehicle", VEHICLES), ("driver", 6), ("item", ITEM_MODELS)):
        for i in range(count):
            require(streaming / "KartArt" / f"{kind}{i}.kart")
    for i in range(COURSES):
        audience = streaming / "KartArt" / f"audience{i}.json"
        require(audience)
        actors = json.loads(audience.read_bytes()).get("actors")
        if not isinstance(actors, list) or (i != 8 and not actors):
            raise ValueError(f"Missing animated crowd: {audience}")
        solids = streaming / "KartArt" / f"solids{i}.json"
        require(solids)
        boxes = json.loads(solids.read_bytes()).get("boxes")
        if (not isinstance(boxes, list) or not boxes or len(boxes) % 8
                or not all(isinstance(x, (float, int)) and math.isfinite(x) for x in boxes)):
            raise ValueError(f"Invalid scenery data: {solids}")
        for j in range(0, len(boxes), 8):
            _, _, width, depth, _, bottom, top, kind = boxes[j:j+8]
            if width <= 0 or depth <= 0 or bottom >= top or kind not in (1, 2, 3):
                raise ValueError(f"Invalid scenery volume {j // 8}: {solids}")
        if 1 not in boxes[7::8] or (i in (2, 4) and 2 not in boxes[7::8]):
            raise ValueError(f"Missing buildings or trains: {solids}")
        path = streaming / "Routes" / f"{i}.json"
        require(path)
        route = json.loads(path.read_bytes())
        if (route.get("Id") != i or not route.get("CrossSlope") or len(route.get("Cuts", [])) != 2
                or len(route.get("Path", [])) < 100 or not route.get("Surfaces")
                or not route.get("Terrain")
                or len(route["Terrain"]) != route["GroundColumns"] * route["GroundRows"]):
            raise ValueError(f"Missing or stale road data: {path}")
        for segment in [route, *route["Cuts"]]:
            points = segment.get("Path", [])
            if len(points) < 2 or not all(
                math.isfinite(point.get(key, math.nan))
                for point in points for key in ("X", "Y", "Z", "LeftY", "RightY")
            ):
                raise ValueError(f"Invalid route or edge elevations: {path}")
    require(streaming / "credits.txt")


def check_source(project):
    for name in ("ProjectSettings/ProjectVersion.txt", "Packages/manifest.json",
                 "Assets/Scenes/Sunday.unity", "Assets/Editor/BuildClient.cs"):
        require(project / name)
    # The generated files are ignored by git. A fresh checkout alone is incomplete.
    assets = project / "Assets"
    for stem in ("Call", "Credit", "Drive"):
        require(assets / "Resources/Opening" / f"{stem}.wav")
    for stem in ("Scab", "Water", "Wells", "Whose", "Farms"):
        require(assets / "Resources/Plant" / f"{stem}.wav")
    for i in (2, 6, 7, 8):
        require(assets / "Resources/Encores" / f"{i}.mp3")
    check_streaming(assets / "StreamingAssets")
    resources = assets / "Resources"
    for i in range(12):
        require(resources / "Ported/soundtrack" / f"{i}.mp3")
    for i in range(VEHICLES):
        require(resources / "UI" / f"Kart{i}.png")
    for i in range(16, ITEM_MODELS):
        require(resources / "UI" / f"Loot{i}.png")
    for name in ("Catalog.json", "announcer.mp3", "intro.mp3", "soundtrack/ny-finish.mp3"):
        require(resources / "Ported" / name)
    require(resources / "UI/Logo.png")
    require(resources / "UI/Finales.png")


def excluded(name):
    name = name.lower().removesuffix(".meta")
    return (name in {".git", "packagemanager.policy", ".ds_store", "thumbs.db", "logs", "__pycache__"}
            or name.startswith((".env", "._"))
            or "donotship" in name or "dontship" in name
            or ".log." in name
            or name.endswith((".log", ".pdb", ".mdb", ".dsym", ".sym", ".symbols",
                              ".debug", ".dbg", ".dmp", ".map")))


def tree(root, path, name):
    """Visit links as links, including directory links in macOS frameworks."""
    if path.is_symlink():
        if os.path.isabs(os.readlink(path)) or not path.resolve(strict=True).is_relative_to(root):
            raise ValueError(f"Non-portable link: {path}")
    elif path.is_dir():
        yield path, name
        for child in sorted(path.iterdir()):
            if not excluded(child.name):
                yield from tree(root, child, f"{name}/{child.name}")
        return
    elif not path.is_file():
        raise ValueError(f"Unsupported release input: {path}")
    yield path, name


def contents(project, target):
    top = "UnityClient" if target == "source" else "Sunday Service Kart"
    yield project, top
    for path in (project / "README.md", project / "ENCORES.txt", project.parent / "public/credits.txt"):
        require(path)
        yield path, f"{top}/{path.name}"

    if target == "source":
        check_source(project)
        for folder in ("Assets", "Packages", "ProjectSettings"):
            yield from tree(project, project / folder, f"{top}/{folder}")
        # Include the standalone simulation tests without their .NET build outputs.
        tests = project / "Tests"
        if tests.is_dir():
            yield tests, f"{top}/Tests"
            for path in sorted(tests.iterdir()):
                if path.suffix in {".csproj", ".cs"} and not excluded(path.name):
                    yield from tree(project, path, f"{top}/Tests/{path.name}")
        return

    folder, executable = PLAYERS[target]
    base = project / "Builds" / folder
    require(base / "version.txt")
    version = (base / "version.txt").read_text().strip()
    if f"  bundleVersion: {version}" not in (project / "ProjectSettings/ProjectSettings.asset").read_text().splitlines():
        raise ValueError(f"Rebuild stale {target} version {version}")
    if target == "linux":
        launcher = project.parent / "tools/linux-launcher.py"
        require(launcher)
        yield launcher, f"{top}/sunday-service-kart"
        yield project / "Assets/Resources/UI/Car2.png", f"{top}/kart.png"
    player = base / executable
    if target == "mac":
        yield base / "version.txt", f"{top}/version.txt"
        require(player / "Contents/Info.plist")
        check_streaming(player / "Contents/Resources/Data/StreamingAssets")
        if not any(p.is_file() for p in (player / "Contents/MacOS").iterdir()):
            raise ValueError(f"Missing application executable in {player}")
        yield from tree(player, player, f"{top}/{executable}")
    else:
        require(player)
        check_streaming(base / "SundayServiceKart_Data/StreamingAssets")
        for path in sorted(base.iterdir()):
            if not excluded(path.name) and path.name not in {"README.md", "credits.txt"}:
                yield from tree(base, path, f"{top}/{path.name}")


def mode(path):
    source = path.lstat().st_mode
    if stat.S_ISLNK(source):
        return stat.S_IFLNK | 0o777
    if stat.S_ISDIR(source):
        return stat.S_IFDIR | 0o755
    executable = (source & 0o111 or path.name == "linux-launcher.py" or path.suffix in {".x86_64", ".exe"}
                  or path.parent.name == "MacOS" or path.name == "UnityCrashHandler64")
    return stat.S_IFREG | (0o755 if executable else 0o644)


def write_zip(output, entries, epoch):
    # ZIP uses local time with a 1980 minimum. Encode UTC consistently on all hosts.
    stamp = time.gmtime(max(315532800, epoch))[:6]
    with zipfile.ZipFile(output, "w") as archive:
        for path, name in entries:
            bits = mode(path)
            directory = stat.S_ISDIR(bits)
            info = zipfile.ZipInfo(name + ("/" if directory else ""), stamp)
            info.create_system = 3  # Unix mode and link metadata for macOS Archive Utility.
            info.external_attr = (bits << 16) | (0x10 if directory else 0)
            if directory:
                archive.writestr(info, b"")
            elif stat.S_ISLNK(bits):
                archive.writestr(info, os.fsencode(os.readlink(path)))
            else:
                info.compress_type = zipfile.ZIP_DEFLATED
                info.file_size = path.stat().st_size
                with path.open("rb") as src, archive.open(info, "w") as dst:
                    shutil.copyfileobj(src, dst, 1024 * 1024)


def write_tar(output, entries, epoch):
    # Suppress gzip's default source filename and timestamp, and tar's host uid/gid.
    with gzip.GzipFile(filename="", fileobj=output, mode="wb", mtime=epoch, compresslevel=6) as gz:
        with tarfile.open(fileobj=gz, mode="w|") as archive:
            for path, name in entries:
                bits = mode(path)
                info = tarfile.TarInfo(name)
                info.mode = stat.S_IMODE(bits)
                info.mtime = epoch
                if stat.S_ISDIR(bits):
                    info.type = tarfile.DIRTYPE
                    archive.addfile(info)
                elif stat.S_ISLNK(bits):
                    info.type = tarfile.SYMTYPE
                    info.linkname = os.readlink(path)
                    archive.addfile(info)
                else:
                    info.size = path.stat().st_size
                    with path.open("rb") as src:
                        archive.addfile(info, src)


def package(project, target, epoch, output_dir=None):
    entries = list(contents(project, target))
    release = output_dir or project / "Builds/Release"
    release.mkdir(parents=True, exist_ok=True)
    destination = release / ("Sunday-Service-Kart-" + ARCHIVES[target])
    # Replace a previous release only after successfully writing the entire archive.
    with tempfile.TemporaryDirectory(dir=release) as work:
        stage = Path(work) / destination.name
        with stage.open("wb") as output:
            writer = write_tar if target == "linux" else write_zip
            writer(output, entries, epoch)
        stage.replace(destination)
    return destination


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output-dir", type=Path, help="Write previews here without replacing Builds/Release.")
    parser.add_argument("targets", nargs="*", metavar="TARGET",
                        help="linux, windows, mac, source, or all (default)")
    args = parser.parse_args()
    try:
        epoch = int(os.environ.get("SOURCE_DATE_EPOCH", "315532800"))
        if not 0 <= epoch <= 0xFFFFFFFF:
            parser.error("SOURCE_DATE_EPOCH must fit the gzip timestamp range.")
        targets = list(dict.fromkeys(args.targets or ["all"]))
        if targets == ["all"]:
            targets = list(ARCHIVES)
        if not all(target in ARCHIVES for target in targets):
            parser.error("Choose linux, windows, mac, source, or all.")
        for target in targets:
            path = package(PROJECT, target, epoch, args.output_dir)
            print(f"{path} ({path.stat().st_size / 1048576:.1f} MiB)", flush=True)
    except (OSError, ValueError) as exc:
        parser.error(str(exc))


if __name__ == "__main__":
    main()
