"""Rebuild roads.json with pyshp and shapely from Census TIGER 2024 ROADS archives."""

import math, json
from pathlib import Path
import shapefile, shapely as sh
from shapely.geometry import LineString, box


def roads(i):
    lng, lat, code = [
        (-98.418, 37.25, 20007),
        (-98.58, 37.281, 20007),
        (-97.327, 37.687, 20173),
        (-73.984, 40.727, 36061),
    ][i]
    roads = {}
    r = shapefile.Reader(str(Path("mapdata") / ("%d.zip" % code)))
    for row in r.iterShapeRecords(
        bbox=[lng - 0.025, lat - 0.022, lng + 0.025, lat + 0.022]
    ):
        name = row.record.FULLNAME
        if not name:
            continue
        l = LineString(
            [
                ((x - lng) * 111320 * math.cos(math.radians(lat)), (lat - y) * 111100)
                for x, y in row.shape.points
            ]
        )
        if l.intersects(box(-900, -900, 900, 900)):
            roads.setdefault(name, []).append(l)
    return roads


from shapely.ops import nearest_points, substring

plans = [
    [
        "N Main St|Main St|S Main St",
        "St Louis Ave",
        "N 1st St",
        "Laclede Ave",
        "Missouri Ave",
        "W Benton St",
        "Broadway St",
        "Washington Ave",
    ],
    [
        "S Main St|N Main St",
        "W Fowler Ave",
        "S Iliff St|N Iliff St",
        "W 1st Ave",
        "N Oak St",
        "W 2nd Ave",
    ],
    [
        "E 1st St N",
        "N Washington Ave",
        "E 2nd St N",
        "N Mead",
        "E Central Ave",
        "N Santa Fe Ave",
        "E Douglas Ave",
        "N Rock Island",
    ],
    [
        "Saint Marks Pl",
        "Ave A",
        "E 10th St",
        "Ave B",
        "E 7th St",
        "1st Ave",
        "E 4th St",
        "2nd Ave",
    ],
]
out = []
for i, plan in enumerate(plans):
    r = roads(i)
    lines = [
        sh.line_merge(
            sh.union_all([max(r[n], key=lambda l: l.length) for n in ns.split("|")])
        )
        for ns in plan
    ]
    a = []
    for j, l in enumerate(lines):
        u = nearest_points(l, lines[j - 1])[0]
        v = nearest_points(l, lines[(j + 1) % len(lines)])[0]
        print(
            i,
            plan[j],
            l.geom_type,
            round(l.distance(lines[j - 1]), 1),
            round(u.x),
            round(u.y),
            round(l.project(v) - l.project(u)),
        )
        assert l.geom_type == "LineString" and l.distance(lines[j - 1]) < 1
        seg = substring(l, l.project(u), l.project(v))
        cross = []
        for n, ls in r.items():
            for k in ls:
                p = seg.intersection(k)
                if (
                    p.geom_type == "Point"
                    and not p.is_empty
                    and 26 < seg.project(p) < seg.length - 26
                    and all(abs(seg.project(p) - pt[0]) > 12 for pt in cross)
                ):
                    cross.append([round(seg.project(p)), n])
        a.append(
            dict(
                name="Main St" if i == 0 and j == 0 else plan[j].split("|")[0],
                points=[[round(x, 1), round(y, 1)] for x, y in seg.simplify(2).coords],
                cross=cross,
            )
        )
    out.append(a)
json.dump(out, open("roads.json", "w"))
