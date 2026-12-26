# Course geography

Cloud Carnival (course 20) is a fictional, heart-shaped circuit in the sky. The toy castle, wheel, coaster and hot-air balloons are original scenery built in [cloud-carnival.js](cloud-carnival.js). Its two shortcuts are Ribbon and Carousel. The desktop game groups it with the Air Capitol courses. It has its own Playground category in the browser.

Pumpkin Parade (course 21) is a fictional fall festival in Maple Hollow, Kansas. The road traces the outline of a pumpkin. Cider Press and Lantern Loft cut across its shoulders. The [costume parade](pumpkin-parade.js) features candy floats, paper lanterns and a smiling pumpkin king.

Circuits 4–11 in [cup-routes.js](cup-routes.js) use local metres east and south. Each course has its own origin. I took selected road points and junctions from the Census Bureau’s [2024 TIGER/Line ROADS files](https://www.census.gov/geographies/mapping-files/time-series/geo/tiger-line-file.2024.html) and shaped closed racing circuits around them. The coordinate conversion uses 111,320 × cos(origin latitude) metres per degree of longitude and 111,100 metres per degree of latitude.

The elevation profiles in [elevation.js](elevation.js) and the river crossings are designed for racing. Heights, grades and bridge locations are fictional. Barber County stays mostly level except for short approaches to steel and timber bridges. The Air Capitol courses dip under a freight line and climb a river span, an abandoned parking garage and a factory ramp. New York has smaller changes along the waterfront and through city blocks. Grades affect acceleration, braking and where a kart lands.

| Course | Origin, latitude and longitude | Map anchors and artistic choices |
| --- | --- | --- |
| Kiowa | 37.018, −98.485 | Main Street east to Eleventh, the turn toward Chatham and the Railroad Avenue diagonal. The western stockyard loop is invented. |
| Sun City | 37.379, −98.918 | Main to Sun City Road and River Road. The red hills, ranch and creek make a fictional loop home. |
| Riverwalk | 37.687, −97.347 | McLean Boulevard, the two banks of the Arkansas, First and Waco, and the Maple crossing. The promenade and bridge connections have been widened and rerouted for racing. |
| Towne West Mall | 37.675, −97.400 | Maple, Taft and Westdale frame a fictional after-hours race. The abandoned mall interior and the loading ramps are invented. |
| Boeing Plant | 37.610, −97.276 | The course starts near the South Oliver and 47th area. The factory floor, flight line and hangars are entirely fictional. |
| Battery Park | 40.705, −74.015 | A waterfront sweep past the Battery leads into South Street, Wall and Broad. The shortcuts and the connections to the park are artistic liberties. |
| Times Square | 40.758, −73.986 | Broadway at 40th through 47th, Eighth at 53rd, Sixth and Bryant Park. The theater passage takes a fictional detour through the blocks. |
| Williamsburg Waterfront | 40.717, −73.966 | Kent at Broadway, the waterfront, North 12th at Bedford, Grand and Wythe. The park and pier paths are stylized. |

County road downloads are [Barber](https://www2.census.gov/geo/tiger/TIGER2024/ROADS/tl_2024_20007_roads.zip), [Sedgwick](https://www2.census.gov/geo/tiger/TIGER2024/ROADS/tl_2024_20173_roads.zip), [New York](https://www2.census.gov/geo/tiger/TIGER2024/ROADS/tl_2024_36061_roads.zip) and [Kings](https://www2.census.gov/geo/tiger/TIGER2024/ROADS/tl_2024_36047_roads.zip).

## Landmark references

The models are built in code. Facades face the approaching pack, the distance between landmarks is compressed, and some features are exaggerated for readability at speed. The circuits use fictional links and shortcuts and cannot be used for navigation.

- **Kiowa and Sun City.** The [Kansas Sampler Foundation’s Barber County guide](https://kansassampler.org/siteassets/BKRT/Barber_Attractions.pdf) describes the gypsum walls and tile roof of Kiowa’s Santa Fe depot and the historic hitching rail in Sun City.
- **Riverwalk.** Blackbear Bosin’s [Keeper of the Plains](https://www.wichita.gov/170/Keeper-of-the-Plains) stands about 44 feet tall on a 30-foot rock promontory. [KMUW](https://www.kmuw.org/art-review/2012-05-16/art-review-keeper-of-the-plains) and [Visit Wichita](https://www.visitwichita.com/listing/keeper-of-the-plains/28029/) show the raised arms, upturned profile, steel fringe and feather shapes that informed [the model](keeper.js). A single race-width cable crossing stands in for the footbridges. The Ring of Fire stays lit during the race.
- **Wichita riverfront.** The [river walk map](https://www2.heart.org/site/DocServer/25WichitaHW-3_Mile_Route_Map.pdf) places the other riverfront landmarks. The curving roof at [Exploration Place](https://www.safdiearchitects.com/projects/exploration-place) and the low blue dome and columns of [Century II](https://www.wichita.gov/DocumentCenter/View/13017/NRHP-Nomination---Century-II-Civic-Center-PDF) distinguish the two approaches.
- **West Wichita and the flight line.** The neon pylon is a fictional sign for [Towne West Square](https://www.visitwichita.com/listing/towne-west-square/25628/). The Boeing course brings the [Kansas Aviation Museum](https://kansasaviationmuseum.org/) up to the track, with buff brick and a control tower inspired by the [historic terminal](https://www.roadarch.com/deco/kswichita.html).
- **Battery Park.** The clock tower on [Pier A](https://bpca.ny.gov/place/pier-a/) marks the waterfront approach to [the Battery](https://www.thebattery.org/faq/). Battery Park’s Liberty Island compresses the height of the pedestal for the chase view. The [National Park Service dimensions](https://home.nps.gov/stli/learn/historyculture/statue-statistics.htm) and [Fort Wood plan](https://www.nps.gov/npnh/learn/news/fact-sheet-stli.htm?fullweb=1) informed the new silhouette.
- **Times Square and Williamsburg.** The route passes the [TKTS steps](https://www.timessquarenyc.org/entertainment/tkts-times-square) before looping toward [Radio City Music Hall on Sixth Avenue](https://www.rockefellercenter.com/leasing/1270-avenue-of-the-americas/). In Brooklyn, the brick arches, chimney and glazed roof of the [sugar refinery](https://www.dominopark.com/domino-sugar-factory-history) mark [Domino Park](https://www.dominopark.com/plan-your-visit).

## Desktop fifth rounds

[The desktop catalog](catalog.js) adds IDs 12, 13 and 14 to the ends of the three cups. The browser keeps its four rounds per cup. These three layouts use local maps, landmark photographs and hand-placed bends. The Kansas courses run in metres east and south. For Two Bridges, X runs upriver and positive Z points toward Brooklyn. All three feature original models and compressed distances.

| Cup | Course | Lap | Climb per lap | Shortcuts |
| --- | --- | ---: | ---: | --- |
| Barber County | 12 · Gyp Hills | 4,658 m | 136 m | Cedar gulch, Chalk chute |
| Air Capitol | 13 · Hutchinson | 4,434 m | 96 m | End zone, Stage door |
| New York | 14 · Two Bridges | 5,852 m | 77 m | DUMBO arches, Chinatown arcade |

### Gyp Hills

From US 160 west of Medicine Lodge, the lap follows the shape of the [Red Hills scenic loop](https://geokansas.ku.edu/red-hills-scenic-drives). It turns south at Gyp Hill Road and west onto Scenic Drive before winding north along Lake City Road. [The byway guide](https://assets.simpleviewinc.com/simpleview/image/upload/v1/clients/kansas/Gypsum_Hills_Brochure_5994877a-0c85-4c91-9a09-2bb5e573c0bd.pdf) identifies Twin Peaks and Flower Pot Mound. Both move closer to the racing line. [The hillside models](red-hills.js) give each ridge a different outline, with pale caprock, red ledges and cedar trees. Gravel and red dirt alternate on the climbs. The ranch and timber lookout are fictional.

### Hutchinson

North Plum leads to the [Cosmosphere](https://cosmo.org/visit/plan-your-visit/) at 11th Avenue. [Entrance photographs](https://www.american-spacecraft.org/museums/cosmosphere.html) informed [the model’s](hutchinson.js) angled blue canopy and spaceflight exhibits. The enlarged dome, waving astronaut and illuminated orbits help drivers see the turn from a distance. The route curves past Gowans Stadium and through a compressed version of [the college campus](https://core-docs.s3.us-east-1.amazonaws.com/documents/asset/uploaded_file/1525/Centralia/5048564/Campus_Map_Hutchinson.pdf). Main Street leads back to the Art Deco [Fox Theatre](https://assets.website-files.com/634051774fe92a67b7d33368/6424b5a9adbebea9ad942ccc_Fox%20Theatre%20Technical%20Specifications.pdf) on First Avenue. The steep downtown dips are racing features.

### Two Bridges

The outbound deck passes under the pointed stone arches of the [Brooklyn Bridge](https://www.nyc.gov/html/dot/html/infrastructure/brooklyn-bridge.shtml). The park detour connects the steps of [Granite Prospect](https://brooklynbridgepark.org/places-to-see/granite-prospect/) to [Jane’s Carousel](https://brooklynbridgepark.org/places-to-see/janes-carousel/) with 48 horses, then [Empire Stores](https://brooklynbridgepark.org/places-to-see/empire-stores/). On the return leg, blue steel towers, a subway train and the stone arch at Canal Street distinguish the [Manhattan Bridge](https://www.nyc.gov/html/dot/html/infrastructure/manhattan-bridge.shtml). The course winds through [Columbus Park](https://nycgovparks.org/parks/columbus-park-m015) and [City Hall Park](https://nycgovparks.org/parks/city-hall-park) to reach Park Row.

[Both spans](two-bridges.js) cross a single [East River channel](east-river.js). The riverbed drops under the road while the deck, rails and cable anchors follow the same height samples as the karts. Regional landmarks move along the banks to leave space for the shortcut entrances and exits.

## Cosmo Cup

In the desktop preview, this five-race cup starts on London’s Tower Bridge and finishes under the lights in Tokyo. [The city layouts](cup-routes.js) compress the distances between districts. Pedestrian streets, bridge decks and plazas are widened for racing. Each city has its own lighting, street furniture and skyline. Elevation gains below follow the centre of the main road.

| Round | Course | Lap | Climb per lap | Shortcuts |
| --- | --- | ---: | ---: | --- |
| 1 | 15 · London | 5,276 m | 65 m | Abbey cloisters, Mint passage |
| 2 | 16 · St. Petersburg | 5,550 m | 63 m | Bourse steps, Nevsky arcade |
| 3 | 17 · Prague | 5,422 m | 118 m | Market alley, Castle gardens |
| 4 | 18 · Shenzhen | 5,535 m | 139 m | Kite trail, Expo tunnel |
| 5 | 19 · Tokyo | 5,343 m | 90 m | Lantern alley, Park descent |

### London

Start beside the Tower of London and race under the two high walkways on Tower Bridge. Pass the Shard, Borough Market, the Globe and Tate Modern on the south bank of the Thames. The [London Eye’s 32 pods](https://www.londoneye.com/plan-your-visit/information-and-support/faqs/) stay upright as the wheel turns. Cross Westminster Bridge to Big Ben, then pass the Abbey, Trafalgar Square, St Paul’s and the Gherkin on the run back east. [Visit London’s architecture guide](https://www.visitlondon.com/things-to-do/sightseeing/london-attraction/architecture) informed [the facades, towers and bridge](cosmo-london.js).

### St. Petersburg

The [White Nights festival](https://visit-petersburg.ru/en/event/prazdnik-vypusknikov-peterburgskikh-shkol-alye-parusa-2026/) inspired the scarlet sails on the Neva. Cross Palace Bridge to the [Rostral Columns](https://visit-petersburg.ru/en/leisure/places/rostralnye-kolonny/) and the Old Stock Exchange. The gold spire at Peter and Paul Fortress leads toward the [Saint Petersburg Mosque](https://visit-petersburg.ru/en/leisure/places/tp-195604-sobornaya-mechet/) and Trinity Bridge. The Summer Garden opens onto a run past the [mosaic domes](https://visit-petersburg.ru/en/leisure/places/muzey-pamyatnik-spas-na-krovi/), Kazan Cathedral and [the central squares](https://visit-petersburg.ru/en/route/tp-48-ansambl-tsentralnykh-ploshchadey/). [The models](cosmo-petersburg.js) bring St Isaac’s gilded dome, the Admiralty, Alexander Column and the [Winter Palace](https://visit-petersburg.ru/en/leisure/places/zimniy-dvorets-gosudarstvennyy-ermitazh/) close to the racing lane.

### Prague

Positive local Z points to the east bank of the Vltava. Start between two rows of statues on Charles Bridge. Race through the Old Town Bridge Tower to the Clementinum, the astronomical clock, Týn Church and Powder Gate. Return via Josefov and Čech Bridge. The swinging [Letná Metronome](https://prague.eu/en/objevujte/metronome/) marks the climb to the castle. Yellow plaster, copper domes and terracotta rooftops distinguish [the hilltop district](cosmo-prague.js), Golden Lane, Petřín and Malá Strana. [Prague City Tourism’s walking itinerary](https://prague.eu/en/home/discover/one-day-in-prague-you-wont-want-to-leave) helped place the landmarks.

### Shenzhen

The grid faces the sweeping blue roof of the [Civic Center](https://pnr.sz.gov.cn/attachment/1/1285/1285348/10537364.pdf#page=198). The course passes between the round yellow tower and the square red tower before climbing past Book City, the Children’s Palace and the [kite lawn at Lianhuashan](https://www.sz.gov.cn/en_szgov/news/infocus/SZCitywalk/Explore/Attractions/content/post_11857046.html). Descend past the concert hall and library into the [Futian business district](https://www.sz.gov.cn/en_szgov/news/infocus/SZCitywalk/Explore/CitywalkRoutes/GMC/content/post_11893508.html). [The illuminated skyline](cosmo-shenzhen.js) includes the tapering Ping An Finance Center, COCO Park, Futian Station and the Convention Center. The route brings [Gangxia North’s Eye of Shenzhen](https://www.sz.gov.cn/en_szgov/aboutsz/videos/content/post_13042975.html) above ground for a final pass beneath the radial roof.

### Tokyo

The [night circuit](cosmo-tokyo.js) links Shibuya to the National Stadium, Tokyo Dome, Skytree, the waterfront and Tokyo Tower. Across three laps, accumulate 60 m of forward drift through paved bends. Straight sliding, airborne tricks and stationary spins do not count. Arriving short sends you back to the last 910 m with your drift progress intact.

## Grand Prix circuits

Courses 22–26 follow the outlines of five real circuits. [grand-prix-traces.js](grand-prix-traces.js) holds each lap as a knot every ten metres. The tracings started from the published coordinates in [bacinger/f1-circuits](https://github.com/bacinger/f1-circuits). Before scaling, each measured within 0.6% of the official lap length. It is used under the MIT License. See the [credits](public/credits.txt).

| Course | Official lap | Scale | Direction |
| --- | --- | --- | --- |
| Monaco | 3,337 m | 1.30 | Clockwise |
| Spa-Francorchamps | 7,004 m | 0.82 | Clockwise |
| Shanghai | 5,451 m | 1.00 | Clockwise |
| Suzuka | 5,807 m | 1.00 | Clockwise |
| Interlagos | 4,309 m | 1.10 | Anticlockwise |

The road is 18 metres wide, so hairpins and chicanes too tight to fit are eased. Corner order and direction stay the same. The height profiles in [grand-prix-routes.js](grand-prix-routes.js) are drawn by hand from 30-metre SRTM ground heights, read through OpenTopoData, and from the known shape of each circuit. Suzuka's back straight crosses the earlier part of the lap on a bridge. The two shortcuts on each course are invented. Buildings, stands and boards are stylized, with made-up names and no sponsor or team marks.

## Updating a course

Each sector contains its east and south coordinates, an internal label and an optional water side. A positive side is on the driver's right. Each shape entry is a pair of the fraction along the straight between two anchors and a signed lateral offset in metres. [routes.js](routes.js) rounds the junctions, measures the resulting splines and joins cuts at matching tangents. Landmark distances are fractions of the rounded sectors. The legacy courses still use [roads.json](roads.json) and the Sharon control points.

The `streetscapes` table in [track-worlds.js](track-worlds.js) adds roadside sites to the numbered sectors. Each entry gives the sector index, fraction along the sector, side, distance from the centreline in metres and model builder. Unity widens the verge at export.

Run `node tools/check-routes.mjs` to check the grids, turn radii, alternate paths and shortcut distances on courses 4–19. The [river widths and span indices](east-river.js) feed the terrain, water, bridge and dry-land checks. After `npm run unity:prepare`, run `node tools/unity-solids.mjs --check` to verify the collision data against the exported models.
