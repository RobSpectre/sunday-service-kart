"""Bundle the offline game and its optional, dependency-free HTTP server."""
import argparse
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED

root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--output-dir", type=Path, default=root, help="Folder for the ZIP.")
output_dir = parser.parse_args().output_dir
output_dir.mkdir(parents=True, exist_ok=True)
howto = """Sunday Service Kart — Paintball Party

Extract the archive. Open Sunday Service Kart.html in a WebGL 2 browser.
Play solo or share the screen. The kart goes automatically. Steer with A
and D or the arrow keys. Hold F to splash paint. Press Esc to pause
or change steering assist for each player. Open the Clubhouse to pick
a flying buddy or build a race. Try typing 332211 in Build a race.
Choose Play together and Take turns to share a single controller.
Steer over three paw prints to bring the duck parade. Pick up all six
stars in that lap for a crown. Try 131313 to give the visitors bunny ears.
If racing feels slow, pause and choose Performance under Graphics.
Print race-tickets.pdf for four challenges or use the pictures on screen.

To serve the game over HTTP, run node server.mjs with Node.js 22.12 or newer
from the extracted directory. Then open http://localhost:8080/ in a browser.
All players in a race use the same device.
"""
destination = output_dir / "Sunday-Service-Kart-Paintball-Server.zip"
with ZipFile(destination, "w", ZIP_DEFLATED) as bundle:
    for name in ("server.mjs", "Sunday Service Kart.html"):
        bundle.write(root / name, name)
    bundle.writestr("README.txt", howto)
    bundle.write(root / "public/credits.txt", "credits.txt")
    bundle.write(root / "docs/race-tickets.pdf", "race-tickets.pdf")
print(destination)
