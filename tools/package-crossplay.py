"""Package the hosted Unity player without its duplicate StreamingAssets tree."""
from pathlib import Path
import re
from hashlib import sha256
from zipfile import ZipFile, ZIP_STORED

root = Path(__file__).resolve().parents[1]
build = root / "UnityClient/Builds/Paintball/WebGL"
version = (build / "version.txt").read_text().strip()
assert re.fullmatch(r"\d+\.\d+\.\d+", version)
html = Path(__file__).with_name("paintball-web.html").read_text().replace('"VERSION"', f'"{version}"')
digest = sha256()
for asset in sorted((build / "Build").glob("WebGL.*")):
    with asset.open("rb") as data:
        for block in iter(lambda: data.read(1024 * 1024), b""):
            digest.update(block)
html = html.replace("BUILD_REV", digest.hexdigest()[:16])
out = build.parent / "Sunday-Service-Kart-Paintball-Web.zip"
with ZipFile(out, "w", ZIP_STORED) as web:
    web.writestr("index.html", html)
    web.write(root / "UnityClient/Assets/Icon/AppIconSmall.png", "kart.png")
    web.write(build / "StreamingAssets/credits.txt", "credits.txt")
    for name in ("loader.js", "data.unityweb", "framework.js.unityweb", "wasm.unityweb"):
        path = "Build/WebGL." + name
        web.write(build / path, path)
print(out)
