using UnityEngine;

/// Procedural art for Hue Hop: soft glow and ring sprites, crisp arc meshes for the rings,
/// shard triangles. Everything is generated at runtime; nothing is imported.
public static class HueHopArt
{
    static Sprite glow, ring;

    /// Soft radial halo (cubic falloff) for balls, stars and orbs.
    public static Sprite Glow()
    {
        if (glow) return glow;
        const int n = 64;
        var t = new Texture2D(n, n) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = Mathf.Clamp01(1 - d);
                t.SetPixel(x, y, new Color(1, 1, 1, a * a * a));
            }
        t.Apply();
        return glow = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
    }

    /// Soft thin ring used for death pulses.
    public static Sprite Ring()
    {
        if (ring) return ring;
        const int n = 64;
        var t = new Texture2D(n, n) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = Mathf.Clamp01(1 - Mathf.Abs(d - .86f) / .14f);
                t.SetPixel(x, y, new Color(1, 1, 1, a * a));
            }
        t.Apply();
        return ring = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
    }

    /// Ring made of len(cols) arcs of equal angle, each a solid vertex-coloured band from radius r0 to r1.
    /// Arc k starts at k * 360 / len degrees (local space), so colours change crisply at the joints.
    public static Mesh Arcs(float r0, float r1, Color[] cols, int steps)
    {
        int k = cols.Length;
        float seg = Mathf.PI * 2 / k;
        int per = (steps + 1) * 2;
        var v = new Vector3[per * k];
        var c = new Color[v.Length];
        var t = new int[steps * 6 * k];
        for (int j = 0; j < k; j++)
            for (int i = 0; i <= steps; i++)
            {
                float a = j * seg + seg * i / steps;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                int q = j * per + i * 2;
                v[q] = d * r0; v[q + 1] = d * r1;
                c[q] = c[q + 1] = cols[j];
            }
        int ti = 0;
        for (int j = 0; j < k; j++)
            for (int i = 0; i < steps; i++)
            {
                int q = j * per + i * 2;
                t[ti++] = q; t[ti++] = q + 1; t[ti++] = q + 2;
                t[ti++] = q + 1; t[ti++] = q + 3; t[ti++] = q + 2;
            }
        var m = new Mesh { name = "Arcs" };
        m.vertices = v; m.colors = c; m.triangles = t;
        m.RecalculateBounds();
        return m;
    }

    public static Color[] Fade(Color[] src, float a)
    {
        var o = new Color[src.Length];
        for (int i = 0; i < src.Length; i++) o[i] = new Color(src[i].r, src[i].g, src[i].b, a);
        return o;
    }

    /// Random shard triangle in one colour (used for the death shatter).
    public static Mesh Shard(Color c)
    {
        var v = new Vector3[3];
        for (int i = 0; i < 3; i++)
        {
            float a = i * 2.0944f + Random.value * .6f, r = .06f + Random.value * .04f;
            v[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0);
        }
        var m = new Mesh { name = "Shard" };
        m.vertices = v; m.colors = new[] { c, c, c }; m.triangles = new[] { 0, 1, 2 };
        m.RecalculateBounds();
        return m;
    }

    /// Unlit, vertex-coloured mesh object (Sprites/Default through Line.mat) under parent.
    public static Transform MeshObj(string name, Transform parent, Mesh m, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = m;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = G.LineMat();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.sortingOrder = order;
        return go.transform;
    }

    /// Full-screen-ish gradient backdrop: colour bot at y = -h, top at y = +h.
    public static Mesh Gradient(float w, float h, Color bot, Color top)
    {
        var m = new Mesh { name = "Gradient" };
        m.vertices = new[] { new Vector3(-w, -h, 0), new Vector3(w, -h, 0), new Vector3(w, h, 0), new Vector3(-w, h, 0) };
        m.colors = new[] { bot, bot, top, top };
        m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        m.RecalculateBounds();
        return m;
    }

    public static void Free(Mesh m)
    {
        if (m) Object.Destroy(m);
    }
}
