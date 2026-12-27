"""Build the three offline Paintball Party installers from verified portable players."""
import filecmp
import hashlib
import os
from pathlib import Path, PurePosixPath
import plistlib
import re
import shutil
import stat
import struct
import subprocess
import tempfile
import zipfile
from xml.sax.saxutils import quoteattr

ROOT = Path(__file__).resolve().parents[1]
LOCAL = ROOT / ".unity-local/paintball-tools/usr"
GAME = "Sunday Service Kart Paintball"
ICON = "UnityClient/Assets/Icon/AppIcon.png"
ICON_SMALL = "UnityClient/Assets/Icon/AppIconSmall.png"
BUNDLE = "com.sundayservice.kart.paintball"
BASE = "Sunday-Service-Kart-Paintball-"
WINDOWS = BASE + "Setup.exe"
MAC = BASE + "macOS.pkg"
LINUX = BASE + "Linux.run"
INSTALLERS = {"Windows setup (.exe)": WINDOWS, "macOS installer (.pkg)": MAC, "Linux installer (.run)": LINUX}


def program(name):
    path = LOCAL / {"7z": "lib/7zip/7z", "go": "lib/go-1.22/bin/go"}.get(name, "bin/" + name)
    if os.access(path, os.X_OK):
        return str(path)
    tool = shutil.which(name) or (name == "7z" and shutil.which("7zz"))
    if not tool:
        raise ValueError(f"Missing {name}. See tools/INSTALLERS.md for Linux builder setup.")
    return tool


def check_tools():
    for name in ("makensis", "ffmpeg", "7z", "bsdtar", "mkbom", "lsbom", "go"):
        program(name)


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def unpack_zip(source, root, version):
    """Preserve Unix modes. The current Unity exports contain no links."""
    seen = set()
    with zipfile.ZipFile(source) as z:
        for item in z.infolist():
            name = item.filename.rstrip("/")
            path = PurePosixPath(name)
            mode = item.external_attr >> 16
            if (not path.parts or path.parts[0] != GAME or ".." in path.parts or str(path) != name
                    or re.search(r'["*$?:<>|\\\x00-\x1f]', name) or name.casefold() in seen
                    or not (stat.S_ISDIR(mode) if item.is_dir() else stat.S_ISREG(mode))
                    or path.name.lower() in {"sundayservicekartlauncher.exe", "linux-launcher.py", "uninstall.exe"}):
                raise ValueError(f"Unexpected installer member: {name}")
            seen.add(name.casefold())
            dest = Path(z.extract(item, root))
            dest.chmod(mode & 0o755)
    folder = root / GAME
    if (folder / "version.txt").read_text().strip() != version:
        raise ValueError(f"Expected Paintball Party {version} in {source}")
    return folder


def compare_files(folder, extracted):
    for path in folder.rglob("*"):
        if path.is_file() and not filecmp.cmp(path, extracted / path.relative_to(folder), shallow=False):
            raise ValueError(f"Installer changed {path}")


def windows(source, work, version, root):
    folder = unpack_zip(source, work, version)
    payload = folder.rename(work / "payload")
    if (payload / "SundayServiceKart_Data/app.info").read_text().splitlines() != ["Sunday Service", GAME]:
        raise ValueError("Wrong Windows edition")
    for name in ("SundayServiceKart.exe", "UnityPlayer.dll", "UnityCrashHandler64.exe",
                 "SundayServiceKart_Data/Managed/Assembly-CSharp.dll", "race-tickets.pdf"):
        if not (payload / name).stat().st_size:
            raise ValueError(f"Empty file in Windows player: {name}")

    # The closer crop keeps the small sizes readable.
    sizes = (16, 32, 48, 64, 128, 256)
    subprocess.run([program("ffmpeg"), "-loglevel", "error", "-i", root / ICON_SMALL, "-i", root / ICON,
                    *[s for n in sizes for s in ("-map", "0:0" if n <= 48 else "1:0")],
                    *[s for i, n in enumerate(sizes) for s in (f"-s:v:{i}", f"{n}x{n}")],
                    "-sws_flags", "area",
                    "-c:v", "bmp", "-pix_fmt", "bgra", payload / "Kart.ico"], check=True)
    # Reverse order removes children first. RMDir leaves unrelated files alone.
    lines = []
    size = 0
    for path in sorted(payload.rglob("*"), reverse=True):
        relative = str(path.relative_to(payload)).replace("/", "\\")
        action = "RMDir" if path.is_dir() else "Delete"
        lines.append(f'{action} "$INSTDIR\\{relative}"')
        size += (path.stat().st_size + 1023) // 1024
    (work / "remove.nsh").write_text("\n".join(lines) + "\n")
    shutil.copyfile(root / "tools/paintball.nsi", work / "setup.nsi")
    env = os.environ.copy()
    if (LOCAL / "share/nsis").is_dir():
        env["NSISDIR"] = str(LOCAL / "share/nsis")
    result = subprocess.run([program("makensis"), "-V3", f"-DVERSION={version}", f"-DSIZE_KIB={size}",
                             f"-DOUTPUT={WINDOWS}", "setup.nsi"], cwd=work, env=env,
                            text=True, stdout=subprocess.PIPE)
    if result.returncode:
        raise ValueError(f"NSIS failed to compile Paintball Party setup\n{result.stdout}")
    if not re.search(r"Uninstall code\+data:\s+[1-9]", result.stdout):
        raise ValueError("Missing Windows uninstaller")
    subprocess.run([program("7z"), "x", "-y", "-ocheck", WINDOWS], cwd=work,
                   check=True, stdout=subprocess.DEVNULL)
    compare_files(payload, work / "check")
    return work / WINDOWS


def trim_xar_padding(path, flat):
    # libarchive 3.7.2 appends the first 20 bytes of the compressed TOC again
    # after the last uncompressed member. Only strip this exact duplicate.
    with path.open("r+b") as pkg:
        magic, header, _, compressed, _, algorithm = struct.unpack(">4sHHQQI", pkg.read(28))
        size = header + compressed + 20 + sum(p.stat().st_size for p in flat.rglob("*") if p.is_file())
        if magic == b"xar!" and algorithm == 1 and path.stat().st_size == size + 20:
            pkg.seek(header)
            prefix = pkg.read(20)
            pkg.seek(size)
            if pkg.read() == prefix:
                pkg.truncate(size)


def verify_mac_resources(contents):
    """Catch resources lost during packaging before the native codesign check."""
    seal = plistlib.loads((contents / "_CodeSignature/CodeResources").read_bytes())
    if not seal.get("files2"):
        raise ValueError("Missing macOS resource seal")
    for name, record in seal["files2"].items():
        path = contents / name
        if not path.resolve().is_relative_to(contents.resolve()):
            raise ValueError(f"Unexpected macOS resource path: {name}")
        if not path.exists() and record.get("optional"):
            continue
        if (not path.is_file() or "hash2" in record and
                bytes.fromhex(digest(path)) != record["hash2"]):
            raise ValueError(f"Missing or changed sealed macOS resource: {name}")


def mac(source, work, version, _root):
    payload = work / "root"
    payload.mkdir()
    payload.chmod(0o755)
    folder = unpack_zip(source, payload, version)
    app = (folder / "Sunday Service Kart.app").rename(folder / (GAME + ".app"))
    verify_mac_resources(app / "Contents")
    info = plistlib.loads((app / "Contents/Info.plist").read_bytes())
    player = app / "Contents/MacOS" / GAME
    if (info.get("CFBundlePackageType") != "APPL" or info.get("CFBundleIdentifier") != BUNDLE
            or info.get("CFBundleShortVersionString") != version
            or info.get("CFBundleExecutable") != GAME or not os.access(player, os.X_OK)):
        raise ValueError("Wrong macOS application or version")
    for path in (folder / "race-tickets.pdf", app / "Contents/Frameworks/UnityPlayer.dylib",
                 app / "Contents/Resources/Data/Managed/Assembly-CSharp.dll"):
        if not path.stat().st_size:
            raise ValueError(f"Empty file in macOS player: {path.name}")
    with player.open("rb") as binary:
        magic, count = struct.unpack(">II", binary.read(8))
        # FAT_MAGIC and the two CPU types in the universal Mach-O header.
        cpus = {struct.unpack(">I16x", binary.read(20))[0] for _ in range(2)}
        if magic != 0xCAFEBABE or count != 2 or cpus != {0x01000007, 0x0100000C}:
            raise ValueError("Expected a universal x86-64 and arm64 macOS player")

    flat = work / "flat"
    component = flat / "Paintball.pkg"
    component.mkdir(parents=True)
    paths = [payload, *payload.rglob("*")]
    size = sum((p.stat().st_size + 1023) // 1024 for p in paths if p.is_file())
    package_id = BUNDLE + ".pkg"
    bundle = (f'<bundle id="{BUNDLE}" CFBundleIdentifier="{BUNDLE}" path="./{GAME}/{app.name}" '
              f'CFBundleShortVersionString="{version}" CFBundleVersion={quoteattr(info["CFBundleVersion"])}/>')
    (component / "PackageInfo").write_text(f"""<?xml version="1.0" encoding="utf-8"?>
<pkg-info format-version="2" identifier="{package_id}" version="{version}" install-location="/Applications" auth="root">
  <payload numberOfFiles="{len(paths)}" installKBytes="{size}"/>
  <bundle-version>{bundle}</bundle-version>
  <upgrade-bundle><bundle id="{BUNDLE}"/></upgrade-bundle>
</pkg-info>
""")
    (flat / "Distribution").write_text(f"""<?xml version="1.0" encoding="utf-8"?>
<installer-gui-script minSpecVersion="2">
  <title>Sunday Service Kart - Paintball Party {version}</title>
  <options customize="never" require-scripts="false" hostArchitectures="x86_64,arm64"/>
  <domains enable_anywhere="false" enable_currentUserHome="false" enable_localSystem="true"/>
  <volume-check><allowed-os-versions><os-version min={quoteattr(info["LSMinimumSystemVersion"])}/></allowed-os-versions></volume-check>
  <choices-outline><line choice="paintball"/></choices-outline>
  <choice id="paintball" visible="false"><pkg-ref id="{package_id}"/></choice>
  <pkg-ref id="{package_id}" version="{version}" installKBytes="{size}">#Paintball.pkg</pkg-ref>
</installer-gui-script>
""")
    # Flat distribution package. Keep the app's signed contents intact.
    tar = program("bsdtar")
    owners = ["--uid", "0", "--gid", "80", "--uname", "root", "--gname", "admin"]
    subprocess.run([program("mkbom"), "-u", "0", "-g", "80", payload, component / "Bom"], check=True)
    subprocess.run([tar, "--format=odc", *owners, "-czf", component / "Payload", "."], cwd=payload, check=True)
    subprocess.run([tar, "--format=xar", "--options=xar:compression=none", *owners,
                    "-cf", work / MAC, "Distribution", component.name], cwd=flat, check=True)
    trim_xar_padding(work / MAC, flat)
    subprocess.run([program("7z"), "t", "-txar", work / MAC], check=True, stdout=subprocess.DEVNULL)
    check = work / "check"
    check.mkdir()
    subprocess.run([tar, "-xf", work / MAC], cwd=check, check=True)
    compare_files(flat, check)
    receipt = subprocess.check_output([program("lsbom"), check / component.name / "Bom"], text=True)
    expected = {p.relative_to(payload): (p.stat().st_mode, "0/80") for p in paths}
    actual = {}
    for line in receipt.splitlines():
        name, mode, owner, *_ = line.split("\t")
        actual[Path(name)] = int(mode, 8), owner
    if actual != expected:
        raise ValueError("macOS bill of materials differs from the player")
    unpacked = work / "unpacked"
    unpacked.mkdir()
    subprocess.run([tar, "-xpf", check / component.name / "Payload"], cwd=unpacked, check=True)
    compare_files(payload, unpacked)
    if any((unpacked / p).stat().st_mode != mode for p, (mode, _) in expected.items()):
        raise ValueError("Wrong macOS payload permissions")
    return work / MAC


def linux(source, work, version, root):
    shutil.copyfile(root / "tools/paintball-linux.go", work / "main.go")
    shutil.copyfile(root / ICON, work / "Kart.png")
    shutil.copyfile(source, work / "player.tar.gz")
    env = dict(os.environ, CGO_ENABLED="0", GOOS="linux", GOARCH="amd64", GOTOOLCHAIN="local",
               GOCACHE=str(LOCAL.parent / "go-cache"))
    flags = f"-s -w -X main.version={version} -X main.checksum={digest(source)}"
    subprocess.run([program("go"), "build", "-trimpath", "-buildvcs=false", "-ldflags", flags,
                    "-o", LINUX, "main.go"], env=env, cwd=work, check=True)
    subprocess.run([work / LINUX, "--check"], cwd=work, check=True)
    return work / LINUX


def build(release, stage, version, root=ROOT):
    if not re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", version):
        raise ValueError("Expected a three-part Paintball Party version")
    sums = (release / "SHA256SUMS.txt").read_text().splitlines()
    for builder, suffix in ((windows, "Windows.zip"), (mac, "macOS.zip"), (linux, "Linux.tar.gz")):
        source = release / (BASE + suffix)
        if f"{digest(source)}  {source.name}" not in sums:
            raise ValueError(f"Portable archive checksum mismatch: {source}")
        print(f"Building {builder.__name__} installer from {source.name}", flush=True)
        with tempfile.TemporaryDirectory(dir=stage) as temp:
            result = builder(source, Path(temp), version, root)
            result.replace(stage / result.name)
