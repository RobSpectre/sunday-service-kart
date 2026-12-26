using System;
using System.Collections.Generic;
using UnityEngine;

namespace SundayServiceKart
{
    // The party courses and Grand Prix circuits carry several times the
    // hand-made trackside detail of the older courses. Their tiles leave out pieces too small to
    // see from afar, and one plain silhouette per tile casts the shadows.
    public static partial class KartArt
    {
        const float CastLeast = 1.1f, CastTile = 96;

        static bool Circuit(string key) => key.StartsWith("course", StringComparison.Ordinal) &&
            int.TryParse(key.Substring(6), out int id) && id >= SimRace.CloudCarnival;

        // Suzuka's deck is part of the road ribbon and shades the lap below.
        static bool Overhead(Material material) => material.name == "course" + SimRace.Suzuka + " paint" &&
            material.IsKeywordEnabled("KART_WORLD") && material.mainTextureScale.x != 250;

        sealed partial class Shape
        {
            float[] reach;

            // The longest side of the separate piece each triangle belongs to.
            // Merged props keep their parts, which share corners but not
            // normals, so join them by position.
            public float[] Reach => reach ??= Pieces();

            float[] Pieces()
            {
                int n = vertices.Length;
                var root = new int[n];
                var seen = new Dictionary<Vector3, int>(n);
                for (int i = 0; i < n; ++i)
                {
                    var p = vertices[i].position + Vector3.zero;
                    if (!seen.TryGetValue(p, out root[i])) seen.Add(p, root[i] = i);
                }
                int Find(int i)
                {
                    while (root[i] != i) i = root[i] = root[root[i]];
                    return i;
                }
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    int a = Find(triangles[i]);
                    root[Find(triangles[i+1])] = a;
                    root[Find(triangles[i+2])] = a;
                }
                var low = new Vector3[n];
                var high = new Vector3[n];
                for (int i = 0; i < n; ++i) low[i] = high[i] = vertices[Find(i)].position;
                for (int i = 0; i < n; ++i)
                {
                    int a = Find(i);
                    low[a] = Vector3.Min(low[a], vertices[i].position);
                    high[a] = Vector3.Max(high[a], vertices[i].position);
                }
                var sizes = new float[triangles.Length/3];
                for (int i = 0; i < sizes.Length; ++i)
                {
                    int a = Find(triangles[i*3]);
                    var size = high[a]-low[a];
                    sizes[i] = Mathf.Max(size.x, size.y, size.z);
                }
                return sizes;
            }

            // Unit boxes are stretched into walls and rails, so measure an
            // undivided shape along its own axes.
            public float Scale(Matrix4x4 matrix) => Mathf.Sqrt(Mathf.Max(matrix.GetColumn(0).sqrMagnitude,
                matrix.GetColumn(1).sqrMagnitude, matrix.GetColumn(2).sqrMagnitude));
        }

        sealed partial class Builder
        {
            readonly List<int> fewer = new List<int>(), fewest = new List<int>();

            // Sort an instance's finished triangles, from first to the end.
            void Sift(Shape shape, Matrix4x4 matrix, int first, Material caster)
            {
                var reach = shape.Reach;
                float scale = shape.Scale(matrix);
                for (int i = 0; i < reach.Length; ++i)
                {
                    float size = reach[i]*scale;
                    if (size < .3f) continue;
                    int k = first+i*3;
                    fewer.Add(triangles[k]); fewer.Add(triangles[k+1]); fewer.Add(triangles[k+2]);
                    if (size < .55f) continue;
                    fewest.Add(triangles[k]); fewest.Add(triangles[k+1]); fewest.Add(triangles[k+2]);
                }
                if (!caster) return;
                var cell = (Mathf.FloorToInt(matrix.m03/CastTile), Mathf.FloorToInt(matrix.m23/CastTile));
                if (!ground.TryGetValue(cell, out var shade)) ground.Add(cell, shade = new Shade { material = caster });
                if (caster.GetFloat("_Cull") == 0) shade.material = caster;
                shade.Add(shape.ForRace(matrix), matrix, CastLeast/scale);
            }

            void UploadSifted(string name, int vertexCount, int indexCount, bool pack)
            {
                // Skip the extra ranges where they would save next to nothing.
                if (fewest.Count == 0 || fewest.Count > indexCount*.92f)
                {
                    Upload(name, 0, vertexCount, 0, indexCount, pack);
                    return;
                }
                int end = indexCount+fewer.Count+fewest.Count;
                if (triangles.Length < end) Array.Resize(ref triangles, Mathf.NextPowerOfTwo(end));
                fewer.CopyTo(triangles, indexCount);
                fewest.CopyTo(triangles, indexCount+fewer.Count);
                Upload(name, 0, vertexCount, 0, indexCount, pack, fewer.Count, fewest.Count);
            }
        }
    }
}
