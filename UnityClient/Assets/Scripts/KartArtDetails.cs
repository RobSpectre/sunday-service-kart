using System;
using System.Collections.Generic;
using UnityEngine;

namespace SundayServiceKart
{
    public static partial class KartArt
    {
        const int DetailThreshold = 800*3;

        sealed partial class Shape
        {
            Shape trim, painted, indexed;
            internal int sphereWidth, ringWidth;
            internal bool roundedBox;
            bool paintedSphere;

            // Distant views index the existing race vertices. Keep both UV
            // seams, the poles and each ring's own wall or cap normals.
            public void MapDistance(int[] remap, int start, Matrix4x4 matrix)
            {
                int n = vertices.Length;
                // Six 4x4 panels share the same outer corners. Drop the
                // bevels only when the removed edge is about one pixel wide.
                if (roundedBox && matrix.MultiplyVector(vertices[5].position-vertices[0].position)
                    .sqrMagnitude <= .045f*.045f)
                {
                    for (int i = 0; i < n; i++)
                    {
                        int face = start + (i/16)*16;
                        remap[start+i] = face + (i%4 < 2 ? 0 : 3) + (i%16 < 8 ? 0 : 12);
                    }
                    return;
                }
                if (sphereWidth > 0 || ringWidth > 0)
                {
                    int width = sphereWidth > 0 ? sphereWidth : ringWidth;
                    int rows = (n - 2) / width;
                    int step = Step(width);
                    int first = sphereWidth > 0 ? 1 : 0;
                    int rowStep = sphereWidth > 0 && rows >= 7 ? 2 : 1;
                    remap[start] = start;
                    for (int y = 0; y < rows; y++)
                    for (int x = 0; x < width; x++)
                        remap[start+first+y*width+x] = start+first+(y-y%rowStep)*width+x-x%step;
                    for (int i = first+rows*width; i < n; i++) remap[start+i] = start+i;
                    return;
                }

                // The face is a UV sphere with a single triangle at each
                // pole. The other grids are the tread, rims and clothing.
                int w = triangles.Length >= 3 ? Math.Max(triangles[0], triangles[1])-1 : 0;
                int h = w > 0 ? n/(w+1)-1 : 0;
                int dx = Step(w), dy = Step(h);
                if (w > 0 && h > 0 && (dx > 1 || dy > 1) &&
                    n == (w+1)*(h+1) && (paintedSphere || RegularGrid(w,h)))
                {
                    for (int y = 0; y <= h; y++)
                    {
                        // Leave one fan of triangles at each pole.
                        int row = paintedSphere && y > 0 && y < dy ? dy : y-y%dy;
                        for (int x = 0; x <= w; x++)
                            remap[start+y*(w+1)+x] = start+row*(w+1)+x-x%dx;
                    }
                    return;
                }
                // Caps, hair and sculpted trim. Join corners closer together
                // than a pixel, but never across an edge, a seam or a paint.
                var cells = n >= 600 ? new Dictionary<(Vector3Int, Vector3Int, int),int>() : null;
                for (int i = 0; i < n; i++)
                {
                    int target = start+i;
                    if (cells != null)
                    {
                        var v = vertices[i];
                        var key = (Cell(matrix.MultiplyPoint3x4(v.position), .038f),
                            Cell(new Vector3(v.uv.x, v.uv.y, 0), .04f) * 7 + Cell(v.normal, .8f), v.rgb);
                        if (!cells.TryGetValue(key, out target)) cells.Add(key, target = start+i);
                    }
                    remap[start+i] = target;
                }
            }

            internal static Vector3Int Cell(Vector3 p, float size) => Vector3Int.RoundToInt(p/size);

            static int Step(int count) => count >= 48 && count%4 == 0 ? 4 :
                count >= 12 && count%2 == 0 ? 2 : 1;

            bool RegularGrid(int width, int height)
            {
                if (triangles.Length != 6*width*height) return false;
                int read = 0;
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    // Accept either diagonal but never collapse an unrelated
                    // shape merely because its vertex count matches a grid.
                    int corner = y*(width+1)+x;
                    for (int j = 0; j < 6; j++)
                    {
                        int k = triangles[read++]-corner;
                        if (k != 0 && k != 1 && k != width+1 && k != width+2) return false;
                    }
                }
                return true;
            }

            // Performance race models, and the higher tiers from a distance.
            // The showroom always gets close enough for the original.
            public Shape ForDriver(Matrix4x4 matrix, bool plain)
            {
                if (!plain)
                {
                    // These drivers have a face painted across a UV sphere
                    // and clothing on a lathe. Retain both sides of the seam.
                    if (painted==null) painted=PaintedGrid() ?? this;
                    return painted;
                }
                if (vertices.Length == triangles.Length && vertices.Length >= DetailThreshold)
                    return indexed ?? (indexed = Weld());
                var shape=ForRace(matrix);
                if (shape==this || shape.vertices.Length!=96 || shape.triangles.Length!=324)
                    return shape;
                // The bevel threshold below is in model space. Keep it on
                // parts that have been scaled up since export.
                for (int i=0;i<3;i++)
                    if (matrix.GetColumn(i).sqrMagnitude>1.001f) return shape;
                if (trim==null) trim=shape.FlatTrim() ?? shape;
                return trim;
            }

            // The embroidered caps export a fresh copy of every triangle
            // corner. Share exact matches only, including the normals and
            // texture seams. Even the close-up model keeps every triangle.
            Shape Weld()
            {
                var lookup = new Dictionary<(Vector3, Vector3, Vector2, int),int>(vertices.Length/3);
                var points = new List<SourceVertex>(vertices.Length/3);
                var indices = new int[triangles.Length];
                for (int i = 0; i < indices.Length; i++)
                {
                    var v = vertices[triangles[i]];
                    var key = (v.position, v.normal, v.uv, v.rgb);
                    if (!lookup.TryGetValue(key,out int id))
                    {
                        lookup.Add(key,id = points.Count);
                        points.Add(v);
                    }
                    indices[i] = id;
                }
                return new Shape(points.ToArray(),indices);
            }

            // A very small bevel on trim or spokes is subpixel in the race
            // camera. Extend the flat centres of the six faces to the box
            // bounds, keeping their own normals, colour and winding.
            Shape FlatTrim()
            {
                Vector3 low=vertices[0].position, high=low;
                foreach (var v in vertices)
                {
                    if (v.rgb!=vertices[0].rgb) return null;
                    low=Vector3.Min(low,v.position);
                    high=Vector3.Max(high,v.position);
                }
                var mid=(low+high)*.5f;
                var points=new SourceVertex[24];
                var indices=new int[36];
                for (int face=0;face<6;face++)
                {
                    for (int i=0;i<4;i++)
                    {
                        var v=vertices[face*16+5+(i/2)*4+i%2];
                        Vector3 pos=v.position;
                        for (int a=0;a<3;a++)
                        {
                            if (Mathf.Abs(pos[a]-mid[a])<.00001f) return null;
                            float corner=pos[a]>mid[a]?high[a]:low[a];
                            if (Mathf.Abs(corner-pos[a])>.02f) return null;
                            pos[a]=corner;
                        }
                        v.position=pos;
                        points[face*4+i]=v;
                    }
                    int start=face*4, t=face*6;
                    indices[t]=start; indices[t+1]=start+2; indices[t+2]=start+1;
                    indices[t+3]=start+2; indices[t+4]=start+3; indices[t+5]=start+1;
                }
                return new Shape(points,indices);
            }

            Shape PaintedGrid()
            {
                // Only decimate the two known regular grids after checking
                // their full topology. A different export falls back intact.
                bool sphere=vertices.Length==89*61;
                if (!sphere && vertices.Length!=25*65) return null;
                int w=sphere?88:24, h=sphere?60:64;
                if (triangles.Length!=6*w*(sphere?h-1:h)) return null;
                const int step=2;
                var points=new SourceVertex[(w/step+1)*(h/step+1)];
                var indices=new int[6*(w/step)*(sphere?h/step-1:h/step)];
                int read=0,write=0;
                bool Face(int a,int b,int c) =>
                    triangles[read++]==a && triangles[read++]==b && triangles[read++]==c;
                for (int y=0;y<=h;y++)
                for (int x=0;x<=w;x++)
                {
                    int i=y*(w+1)+x;
                    if (x<w && y<h)
                    {
                        int b=i+w+1;
                        if (sphere)
                        {
                            if (y>0 && !Face(i+1,i,b+1)) return null;
                            if (y<h-1 && !Face(i,b,b+1)) return null;
                        }
                        else if (!Face(i,b,i+1) || !Face(b+1,i+1,b)) return null;
                    }
                    if (x%step!=0 || y%step!=0) continue;
                    int p=y/step*(w/step+1)+x/step, q=p+w/step+1;
                    points[p]=vertices[i];
                    if (x==w || y==h) continue;
                    if (sphere)
                    {
                        if (y>0) { indices[write++]=p+1;indices[write++]=p;indices[write++]=q+1; }
                        if (y<h-step) { indices[write++]=p;indices[write++]=q;indices[write++]=q+1; }
                    }
                    else
                    {
                        indices[write++]=p; indices[write++]=q; indices[write++]=p+1;
                        indices[write++]=q+1; indices[write++]=p+1; indices[write++]=q;
                    }
                }
                return new Shape(points,indices) { paintedSphere = sphere };
            }
        }

        sealed partial class Builder
        {
            int[] remap = Array.Empty<int>();

            // Append a second index range only for expensive parts with a
            // substantial reduction. No extra renderer, vertex buffer or pose.
            int DistantIndices(int start, int count)
            {
                if (count < DetailThreshold) return 0;
                int end = start+count, write = end;
                if (triangles.Length < end+count)
                    Array.Resize(ref triangles, Mathf.NextPowerOfTwo(end+count));
                for (int i = start; i < end; i += 3)
                {
                    int a = remap[triangles[i]], b = remap[triangles[i+1]], c = remap[triangles[i+2]];
                    if (a == b || b == c || c == a) continue;
                    triangles[write++] = a;
                    triangles[write++] = b;
                    triangles[write++] = c;
                }
                int distant = write-end;
                return distant*4 <= count*3 ? distant : 0;
            }

            static void SetDistance(Mesh mesh, float pixels, params int[] counts)
            {
                int levels = counts.Length;
                while (counts[levels-1] == 0) levels--;
                var ranges = new MeshLodRange[levels];
                for (int i = 0, at = 0; i < levels; at += counts[i++])
                    ranges[i] = new MeshLodRange { indexStart=(uint)at, indexCount=(uint)counts[i] };
                mesh.lodCount = levels;
                mesh.SetLods(ranges, 0);
                // Unity compares log2 of the inverse projected diameter.
                // Normalize for part size so wheels and body panels switch
                // together at about 28 px/m, including across split views. A
                // full model first drops to its race geometry at 56 px/m.
                mesh.lodSelectionCurve = new Mesh.LodSelectionCurve {
                    lodSlope = 1, lodBias = 1 + Mathf.Log(mesh.bounds.size.magnitude * pixels, 2)
                };
            }
        }
    }
}
