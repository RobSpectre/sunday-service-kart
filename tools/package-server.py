"""Build a small multiplayer distribution from the current standalone game."""
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
import argparse
import json

root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--output-dir", type=Path, default=root, help="Folder for the server ZIP.")
output_dir = parser.parse_args().output_dir
output_dir.mkdir(parents=True, exist_ok=True)
pkg = json.loads((root / 'package.json').read_text())
runtime = dict(
    name='sunday-service-kart',
    private=True,
    type='module',
    scripts={'start': 'node server.mjs', 'test:rooms': 'node rooms.test.mjs'},
    dependencies={'ws': pkg['dependencies']['ws'].lstrip('^')},
)
howto = """Sunday Service Kart
===================

Open Sunday Service Kart.html directly to play solo or local split screen.

To host, extract the entire archive. With Node.js 22.12 or newer installed,
run these commands in the extracted directory.

npm install
npm start

For desktop rooms, use matching desktop players. Desktop 0.16.0
uses /race-v21. Desktop 0.15.0 uses /race-v20, desktop 0.14.0 uses
/race-v19, desktop 0.13.0 uses /race-v18 and desktop 0.12.0 uses
/race-v17. Each version has separate rooms.
Launch the player on the host with --server ws://127.0.0.1:8080
or replace 127.0.0.1 with the host's LAN address on other computers.
Select Online, create a room and give friends the code. This archive
includes the server and browser game. The desktop players come separately.

Open http://localhost:8080/ to play on the host. To invite other players,
use your shared server address in your browser first. Choose Multiplayer,
create a room and copy the invite link. All players must be able to reach
the same server. The other players need only a WebGL 2 browser.

"""
guide = (root / 'README.md').read_text().split('The extracted roads.json')[0]
guide = guide.replace('[tools/adcap.py](tools/adcap.py)', 'the source project’s tools/adcap.py')
guide = guide.replace('[credits.txt](public/credits.txt)', '[credits.txt](credits.txt)')
guide = guide.replace('For a LAN or private room server, run `npm ci`, `npm run build` and `npm start` in order.', 'For a LAN or private room server, run `npm install` and `npm start` in this directory.')
guide = guide.replace('[Server setup and checks](HOSTING.md)', '[Server setup and checks](https://github.com/RobSpectre/sunday-service-kart/blob/main/HOSTING.md)')
guide = guide.split('To build it from source,')[0] + '\n\nIf your browser' + guide.split('If your browser',1)[1]
guide = guide.split(' or `npm run test:browser`')[0] + '.\n\n## Racing' + guide.split('## Racing',1)[1]
with ZipFile(output_dir / "Sunday-Service-Kart-Server.zip", "w", ZIP_DEFLATED) as bundle:
    for name in ['server.mjs', 'rooms.mjs', 'paintball-rooms.mjs', 'rooms.test.mjs', 'catalog.js', 'MAPS.md', 'Sunday Service Kart.html']:
        bundle.write(root/name, name)
    bundle.writestr('package.json',json.dumps(runtime,indent=2))
    bundle.writestr('README.txt',howto)
    bundle.write(root/'UnityClient/README.md', 'UnityClient/README.md')
    bundle.write(root/'HOSTING.md', 'HOSTING.md')
    bundle.write(root/'public/credits.txt','credits.txt')
    for name in ('grid.jpg', 'farm.jpg'):
        bundle.write(root/'docs'/name,'docs/'+name)
    bundle.writestr('Guide.md',guide)
    for module in ('three', 'ws', *(name for name in pkg['dependencies'] if name.startswith('@fontsource/'))):
        bundle.write(root/'node_modules'/module/'LICENSE','licenses/'+module.split('/')[-1]+'.txt')
