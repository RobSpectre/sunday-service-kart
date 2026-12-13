# Course geography

The eight new circuits in [cup-routes.js](cup-routes.js) use local metres east and south. Each course has its own origin. I took selected road points and junctions from the Census Bureau’s [2024 TIGER/Line ROADS files](https://www.census.gov/geographies/mapping-files/time-series/geo/tiger-line-file.2024.html) and shaped closed racing circuits around them. The coordinate conversion uses 111,320 × cos(origin latitude) metres per degree of longitude and 111,100 metres per degree of latitude.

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

Landmark references include the [Kansas Sampler Foundation’s Barber County guide](https://kansassampler.org/siteassets/BKRT/Barber_Attractions.pdf), [Wichita’s Keeper of the Plains](https://www.wichita.gov/170/Keeper-of-the-Plains), [the Wichita river walk map](https://www2.heart.org/site/DocServer/25WichitaHW-3_Mile_Route_Map.pdf), [Towne West Square](https://www.visitwichita.com/listing/towne-west-square/25628/), [The Battery](https://www.thebattery.org/faq/), [the TKTS steps](https://www.timessquarenyc.org/entertainment/tkts-times-square) and [Domino Park](https://www.dominopark.com/plan-your-visit).

All landmarks are approximate. The circuits use fictional links and shortcuts and cannot be used for navigation.

## Updating a course

Each sector contains its east and south coordinates, an internal label and an optional water side. A positive side is on the driver's right. Each shape entry is a pair of the fraction along the straight between two anchors and a signed lateral offset in metres. [routes.js](routes.js) rounds the junctions, measures the resulting splines and joins cuts at matching tangents. Landmark distances are fractions of the rounded sectors. The legacy courses still use [roads.json](roads.json) and the Sharon control points.

Run `node tools/check-routes.mjs` to check the eight new grids, turn radii, alternate paths, shortcut distances and wall placements.
