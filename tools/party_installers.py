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
import tarfile

ROOT = Path(__file__).resolve().parents[1]
LOCAL = ROOT / ".unity-local/paintball-tools/usr"
GAME = "Sunday Service Kart Paintball"
ICON = "UnityClient/Assets/Icon/AppIcon.png"
ICON_SMALL = "UnityClient/Assets/Icon/AppIconSmall.png"
BUNDLE = "com.sundayservice.kart.paintball"
BASE = "Sunday-Service-Kart-Paintball-"
WINDOWS = BASE + "Setup.exe"
MAC = BASE + "macOS.dmg"
LINUX = BASE + "Linux.deb"
INSTALLERS = {"Windows setup (.exe)": WINDOWS, "macOS (.dmg)": MAC, "Linux (.deb)": LINUX}


def program(name):
    path = LOCAL / {"7z": "lib/7zip/7z", "mkfs.hfsplus": "../sbin/mkfs.hfsplus"}.get(name, "bin/" + name)
    if os.access(path, os.X_OK):
        return str(path)
    tool = shutil.which(name) or (name == "7z" and shutil.which("7zz"))
    if not tool:
        raise ValueError(f"Missing {name}. See tools/INSTALLERS.md for Linux builder setup.")
    return tool


def check_tools():
    for name in ("makensis", "ffmpeg", "7z", "mkfs.hfsplus", "hfsplus", "dmg", "dpkg-deb", "desktop-file-validate"):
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


def mac(source, work, version, root):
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

    # Only extras change when repackaging an existing player.
    app = app.rename(payload / app.name)
    extras = folder.rename(payload / "Extras")
    shutil.copyfile(root / "UnityClient/README.md", extras / "README.md")
    (payload / "Applications").symlink_to("/Applications")
    image = work / "disk.hfs"
    blocks = sum((p.stat().st_size + 4095) // 4096 for p in payload.rglob("*") if p.is_file())
    with image.open("wb") as disk:
        disk.truncate((64 + (blocks + 255) // 256) * 1024 * 1024)
    def run(*args, cwd=work):
        subprocess.run(list(args), cwd=cwd, stdout=subprocess.DEVNULL, check=True)
    run(program("mkfs.hfsplus"), "-v", "Paintball Party", image)
    run(program("hfsplus"), "-s", "clone_link", "-m", "no", image, "addall", payload, "/")
    run(program("dmg"), "build", image, work / MAC)
    run(program("7z"), "t", work / MAC)
    check = work / "check"
    check.mkdir()
    run(program("dmg"), "extract", work / MAC, work / "check.hfs")
    run(program("hfsplus"), work / "check.hfs", "extractall", cwd=check)
    if os.readlink(check / "Applications") != "/Applications":
        raise ValueError("Broken Applications shortcut")
    compare_files(app, check / app.name)
    compare_files(extras, check / extras.name)
    for path in app.rglob("*"):
        if path.is_file() and stat.S_IMODE(path.stat().st_mode) != stat.S_IMODE((check / path.relative_to(payload)).stat().st_mode):
            raise ValueError(f"Changed macOS permissions: {path}")
    return work / MAC


PACKAGE = "sunday-service-kart-paintball"


def unpack_linux(source, work, version):
    seen = set()
    with tarfile.open(source, "r:gz") as archive:
        for member in archive:
            path = PurePosixPath(member.name)
            if (not path.parts or path.parts[0] != GAME or ".." in path.parts or
                    path in seen or not (member.isdir() or member.isfile()) or
                    path.name.lower() in {"linux-launcher.py", "sundayservicekartlauncher.exe", "uninstall.exe"}):
                raise ValueError(f"Unexpected Linux member: {path}")
            seen.add(path)
            archive.extract(member, work, filter="data")
    folder = work / GAME
    exe = folder / "SundayServiceKart.x86_64"
    if (folder / "version.txt").read_text().strip() != version or (
            folder / "SundayServiceKart_Data/app.info").read_text().splitlines() != ["Sunday Service", GAME]:
        raise ValueError("Wrong Linux game or version")
    with exe.open("rb") as binary:
        header = binary.read(20)
    if not os.access(exe, os.X_OK) or header[:6] != b"\x7fELF\x02\x01" or header[18:] != b"\x3e\x00":
        raise ValueError("Expected an amd64 Linux game")
    for name in ("UnityPlayer.so", "SundayServiceKart_Data/Managed/Assembly-CSharp.dll", "race-tickets.pdf"):
        if not (folder / name).stat().st_size:
            raise ValueError(f"Empty Linux player file: {name}")
    return folder


def linux(source, work, version, root):
    stage = work / "package"
    (stage / "opt").mkdir(parents=True)
    folder = unpack_linux(source, work, version).rename(stage / "opt" / PACKAGE)
    shutil.copyfile(root / "UnityClient/README.md", folder / "README.md")
    menu = stage / f"usr/share/applications/{PACKAGE}.desktop"
    menu.parent.mkdir(parents=True)
    menu.write_text(f"""[Desktop Entry]
Type=Application
Name={GAME}
Comment=Race karts and play paintball with friends
Exec=/opt/{PACKAGE}/SundayServiceKart.x86_64
Path=/opt/{PACKAGE}
Icon={PACKAGE}
Terminal=false
Categories=Game;ArcadeGame;
""")
    subprocess.run([program("desktop-file-validate"), menu], check=True)
    icon = stage / f"usr/share/icons/hicolor/256x256/apps/{PACKAGE}.png"
    icon.parent.mkdir(parents=True)
    subprocess.run([program("ffmpeg"), "-loglevel", "error", "-i", root / ICON,
                    "-vf", "scale=256:256", "-frames:v", "1", icon], check=True)
    size = sum((p.stat().st_size + 1023) // 1024 for p in stage.rglob("*") if p.is_file())
    (stage / "DEBIAN").mkdir()
    (stage / "DEBIAN/control").write_text(f"""Package: {PACKAGE}
Version: {version}
Section: games
Priority: optional
Architecture: amd64
Maintainer: Sunday Service Kart <RobSpectre@users.noreply.github.com>
Installed-Size: {size}
Depends: libc6, libgcc-s1, libstdc++6, libx11-6, libxrandr2, libxi6, libxcursor1, libgl1 | libvulkan1
Homepage: https://github.com/RobSpectre/sunday-service-kart
Description: Sunday Service Kart Paintball Party
 Race karts, chase the crown and play paintball in local and online matches.
""")
    for path in (stage, *stage.rglob("*")):
        path.chmod(0o755 if path.is_dir() or path.stat().st_mode & 0o111 else 0o644)
    dpkg = program("dpkg-deb")
    subprocess.run([dpkg, "--build", "--root-owner-group", "-Zgzip", "-z6", stage, work / LINUX], check=True)
    check = work / "check"
    subprocess.run([dpkg, "--raw-extract", work / LINUX, check], check=True)
    compare_files(stage, check)
    if not os.access(check / "opt" / PACKAGE / "SundayServiceKart.x86_64", os.X_OK):
        raise ValueError("Linux game is not executable")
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
