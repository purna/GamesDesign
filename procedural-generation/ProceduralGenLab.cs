// ============================================================================
//  ProceduralGenLab.cs — try every lesson method in one script
//  Games Design / Procedural Generation lesson
//  Interactive lesson: procedural-generation-lesson.html (same folder)
//
//  HOW TO USE
//  1. Unity: create a Quad (GameObject > 3D Object > Quad).
//  2. Drop this script on the Quad. Press Play.
//  3. Keys:  1..0 = switch method   R = regenerate   [ / ] = seed -/+
//     Or use the Method + Seed fields in the Inspector, and the right-click
//     "Regenerate" context menu (works in Edit mode too).
//  4. Console shows which method is running and the current seed.
//
//  WHY A SEED?
//  Every random number comes from Xorshift32 (bottom of file), a tiny PRNG.
//  Same seed => same sequence of numbers => same world, on any machine.
//  That is method 10, and it silently powers all the other nine.
//
//  Each method is one #region with the same algorithm you watched animate in
//  the lesson page, plus // CHALLENGE comments to extend it.
// ============================================================================

using System.Collections.Generic;
using System.Text;
using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class ProceduralGenLab : MonoBehaviour
{
    public enum Method
    {
        FbmNoise = 1,          // 01 layered noise terrain
        CellularAutomata = 2,  // 02 cave smoothing
        Voronoi = 3,           // 03 nearest-seed regions
        HydraulicErosion = 4,  // 04 droplets carving valleys
        DrunkardsWalk = 5,     // 05 agent carving tunnels
        BspDungeon = 6,        // 06 recursive splits -> rooms -> corridors
        WaveFunctionCollapse = 7, // 07 edge-socket tile solver
        LSystem = 8,           // 08 string rewriting -> turtle plant
        DijkstraFlood = 9,     // 09 flood fill distance bands
        SeededTwins = 10       // 10 same seed, two identical worlds
    }

    [Header("Try me")]
    public Method method = Method.FbmNoise;
    [Tooltip("Same seed always rebuilds the exact same output.")]
    public int seed = 1337;

    [Header("Shared settings")]
    public int textureSize = 256;
    [Range(1, 6)] public int octaves = 4;
    [Range(0.2f, 0.8f)] public float persistence = 0.5f;
    [Range(0.02f, 0.12f)] public float noiseScale = 0.05f;

    Texture2D tex;
    Color[] pixels;

    // ------------------------------------------------------------------
    void Start() { Regenerate(); }

    void Update()
    {
        // Number keys switch method, R regenerates, brackets change the seed.
        for (int k = 1; k <= 9; k++)
            if (Input.GetKeyDown(KeyCode.Alpha0 + k)) { method = (Method)k; Regenerate(); }
        if (Input.GetKeyDown(KeyCode.Alpha0)) { method = Method.SeededTwins; Regenerate(); }
        if (Input.GetKeyDown(KeyCode.R)) Regenerate();
        if (Input.GetKeyDown(KeyCode.LeftBracket)) { seed--; Regenerate(); }
        if (Input.GetKeyDown(KeyCode.RightBracket)) { seed++; Regenerate(); }
    }

    [ContextMenu("Regenerate")]
    public void Regenerate()
    {
        if (tex == null)
        {
            tex = new Texture2D(textureSize, textureSize, TextureFormat.RGB24, false);
            tex.filterMode = FilterMode.Point; // crisp pixels, like the lesson demos
            var r = GetComponent<Renderer>();
            r.material.mainTexture = tex;
        }
        pixels = new Color[textureSize * textureSize];

        switch (method)
        {
            case Method.FbmNoise:            GenFbmNoise(); break;
            case Method.CellularAutomata:    GenCellularAutomata(); break;
            case Method.Voronoi:             GenVoronoi(); break;
            case Method.HydraulicErosion:    GenErosion(); break;
            case Method.DrunkardsWalk:       GenDrunkardsWalk(); break;
            case Method.BspDungeon:          GenBsp(); break;
            case Method.WaveFunctionCollapse: GenWfc(); break;
            case Method.LSystem:             GenLSystem(); break;
            case Method.DijkstraFlood:       GenDijkstra(); break;
            case Method.SeededTwins:         GenSeededTwins(); break;
        }

        tex.SetPixels(pixels);
        tex.Apply();
        Debug.Log($"[ProceduralGenLab] {method}  seed={seed}  — press 1..0 to switch, R to regenerate, [ ] for seed", this);
    }

    // =====================================================================
    //  METHOD 01 — FBM NOISE TERRAIN
    //  Sample smooth noise; stack octaves (double frequency, half
    //  amplitude); map the 0..1 height to a terrain palette.
    // =====================================================================
    #region 01 FBM noise
    void GenFbmNoise()
    {
        for (int y = 0; y < textureSize; y++)
            for (int x = 0; x < textureSize; x++)
            {
                float h = Fbm(x * noiseScale, y * noiseScale, octaves, persistence);
                pixels[y * textureSize + x] = TerrainColor(h);
            }
        // CHALLENGE: sample a second Fbm at half scale and use it to pick a
        // biome tint (e.g. h>0.5 && moisture>0.6 => dark forest green).
        // CHALLENGE: remap height with h*h to flatten lowlands and sharpen peaks.
    }
    #endregion

    // =====================================================================
    //  METHOD 02 — CELLULAR AUTOMATA CAVES
    //  Random static -> repeat "wall if 5+ of 8 neighbours are walls".
    // =====================================================================
    #region 02 cellular automata
    void GenCellularAutomata()
    {
        int w = 128, h = 128, cell = textureSize / w;
        var rng = new Xorshift32((uint)seed);
        var grid = new bool[w * h];

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                grid[y * w + x] = x == 0 || y == 0 || x == w - 1 || y == h - 1 || rng.NextFloat() < 0.45f;

        for (int it = 0; it < 5; it++)
        {
            var next = new bool[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (x == 0 || y == 0 || x == w - 1 || y == h - 1) { next[y * w + x] = true; continue; }
                    int n = CountNeighbours(grid, w, h, x, y);
                    next[y * w + x] = n >= 5;               // <- the whole rule
                }
            grid = next;
        }

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = grid[y * w + x] ? new Color(0.36f, 0.29f, 0.22f) : new Color(0.79f, 0.84f, 0.75f);
                FillBlock(x * cell, y * cell, cell, c);
            }
        // CHALLENGE: flood fill from the biggest cave and turn unreachable
        // pockets a warning colour (see region 09 for the flood fill code).
    }

    int CountNeighbours(bool[] g, int w, int h, int x, int y)
    {
        int n = 0;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= w || ny >= h) { n++; continue; } // treat edge as wall
                if (g[ny * w + nx]) n++;
            }
        return n;
    }
    #endregion

    // =====================================================================
    //  METHOD 03 — VORONOI REGIONS
    //  Scatter seeds; each pixel joins its nearest seed.
    // =====================================================================
    #region 03 voronoi
    void GenVoronoi()
    {
        const int seedCount = 40;
        var rng = new Xorshift32((uint)seed);
        var sx = new int[seedCount]; var sy = new int[seedCount];
        var col = new Color[seedCount];
        for (int i = 0; i < seedCount; i++)
        {
            sx[i] = rng.Range(textureSize);
            sy[i] = rng.Range(textureSize);
            float hue = (i * 0.19f) % 1f;
            col[i] = ColorHSV(hue, 0.45f, 0.55f + 0.1f * (i % 3));
        }

        for (int y = 0; y < textureSize; y++)
            for (int x = 0; x < textureSize; x++)
            {
                int best = 0; int bestD = int.MaxValue;
                for (int i = 0; i < seedCount; i++)
                {
                    int d = (x - sx[i]) * (x - sx[i]) + (y - sy[i]) * (y - sy[i]);
                    if (d < bestD) { bestD = d; best = i; }
                }
                Color c = col[best];
                if (bestD > 40) c *= 0.7f; // fake "border" shading by distance — quick and effective
                pixels[y * textureSize + x] = c;
                if (IsSeedPixel(x, y, sx, sy)) pixels[y * textureSize + x] = Color.white;
            }
        // CHALLENGE: store bestD per pixel and darken pixels whose second-
        // nearest seed is almost as close — that gives crisp Voronoi edges.
    }

    bool IsSeedPixel(int x, int y, int[] sx, int[] sy)
    {
        for (int i = 0; i < sx.Length; i++)
            if (Mathf.Abs(x - sx[i]) <= 1 && Mathf.Abs(y - sy[i]) <= 1) return true;
        return false;
    }
    #endregion

    // =====================================================================
    //  METHOD 04 — HYDRAULIC EROSION
    //  Droplets roll downhill carving sediment from where they leave and
    //  dropping it where they slow. Start from FBM noise (method 01).
    // =====================================================================
    #region 04 erosion
    void GenErosion()
    {
        const int grid = 128, cell = 2, dropletCount = 20000, maxSteps = 40;
        var rng = new Xorshift32((uint)seed);
        var hmap = new float[grid * grid];

        float mn = 1, mx = 0;
        for (int y = 0; y < grid; y++)
            for (int x = 0; x < grid; x++)
            {
                float v = Fbm(x * 0.035f, y * 0.035f, 5, 0.5f);
                hmap[y * grid + x] = v; if (v < mn) mn = v; if (v > mx) mx = v;
            }
        for (int i = 0; i < hmap.Length; i++) hmap[i] = (hmap[i] - mn) / (mx - mn);

        for (int d = 0; d < dropletCount; d++)
        {
            int x = 1 + rng.Range(grid - 2), y = 1 + rng.Range(grid - 2);
            for (int s = 0; s < maxSteps; s++)
            {
                // find lowest of the 8 neighbours
                int bx = -1, by = -1; float bv = hmap[y * grid + x];
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= grid || ny >= grid) continue;
                        if (hmap[ny * grid + nx] < bv) { bv = hmap[ny * grid + nx]; bx = nx; by = ny; }
                    }
                if (bx < 0) break;                        // local puddle — droplet stops

                float dh = hmap[y * grid + x] - bv;
                float carve = Mathf.Min(dh * 0.45f, 0.05f);
                hmap[y * grid + x] -= carve;              // erode here
                hmap[by * grid + bx] += carve * 0.5f;     // deposit ahead
                x = bx; y = by;
            }
        }

        for (int y = 0; y < grid; y++)
            for (int x = 0; x < grid; x++)
                FillBlock(x * cell, y * cell, cell, TerrainColor(Mathf.Clamp01(hmap[y * grid + x])));
        // CHALLENGE: keep a second 'water' counter grid, +1 each visit, and
        // tint cells blue where rivers flowed most.
    }
    #endregion

    // =====================================================================
    //  METHOD 05 — DRUNKARD'S WALK
    //  An agent staggers in (mostly) one direction, carving floor.
    // =====================================================================
    #region 05 drunkard's walk
    void GenDrunkardsWalk()
    {
        int w = 128, h = 128, cell = textureSize / w;
        var rng = new Xorshift32((uint)seed);
        var floor = new bool[w * h];
        int x = w / 2, y = h / 2, dx = 0, dy = 0;
        const float drift = 0.55f;   // chance to keep the previous direction
        int target = w * h * 40 / 100, carved = 0;

        floor[y * w + x] = true; carved++;

        while (carved < target)
        {
            if (rng.NextFloat() >= drift)                  // pick a fresh direction
            {
                int d = rng.Range(4);
                dx = d == 0 ? 1 : d == 1 ? -1 : 0;
                dy = d == 2 ? 1 : d == 3 ? -1 : 0;
            }
            int nx = x + dx, ny = y + dy;
            if (nx < 1 || ny < 1 || nx >= w - 1 || ny >= h - 1) continue;
            x = nx; y = ny;
            if (!floor[y * w + x]) { floor[y * w + x] = true; carved++; }
        }

        for (int yy = 0; yy < h; yy++)
            for (int xx = 0; xx < w; xx++)
                FillBlock(xx * cell, yy * cell, cell,
                    floor[yy * w + xx] ? new Color(0.79f, 0.84f, 0.75f) : new Color(0.14f, 0.12f, 0.10f));
        // CHALLENGE: every 300 steps carve a disc of radius 3 — instant rooms.
        // CHALLENGE: spawn 3 walkers from different corners and stop when they
        // are all within 10 cells of each other.
    }
    #endregion

    // =====================================================================
    //  METHOD 06 — BSP DUNGEON
    //  Recursively split the rectangle, put a room in every leaf, connect
    //  rooms with L-shaped corridors.
    // =====================================================================
    #region 06 BSP
    struct BspRoom { public int x, y, w, h; public RectInt rect; }
    void GenBsp()
    {
        int w = 128, h = 128, cell = textureSize / w;
        var rng = new Xorshift32((uint)seed);
        var map = new bool[w * h];

        var leaves = new List<RectInt> { new RectInt(0, 0, w, h) };
        // --- phase 1: split ---
        for (int i = 0; i < leaves.Count; i++)
        {
            var r = leaves[i];
            if (r.width < 18 && r.height < 18) continue;
            bool vertical = r.width > r.height ? true : r.height > r.width ? false : rng.NextFloat() < 0.5f;
            int len = vertical ? r.width : r.height;
            if (len < 18) continue;
            int cut = Mathf.RoundToInt(len * (0.35f + 0.3f * rng.NextFloat()));
            if (vertical)
            {
                leaves[i] = new RectInt(r.x, r.y, cut, r.height);
                leaves.Add(new RectInt(r.x + cut, r.y, r.width - cut, r.height));
            }
            else
            {
                leaves[i] = new RectInt(r.x, r.y, r.width, cut);
                leaves.Add(new RectInt(r.x, r.y + cut, r.width, r.height - cut));
            }
            i--; // re-examine the shrunken leaf too
        }

        // --- phase 2: rooms ---
        var rooms = new List<BspRoom>();
        foreach (var leaf in leaves)
        {
            int rw = 6 + rng.Range(Mathf.Max(1, leaf.width - 8));
            int rh = 5 + rng.Range(Mathf.Max(1, leaf.height - 6));
            int rx = leaf.x + 1 + rng.Range(Mathf.Max(1, leaf.width - rw - 2));
            int ry = leaf.y + 1 + rng.Range(Mathf.Max(1, leaf.height - rh - 2));
            rooms.Add(new BspRoom { x = rx, y = ry, w = rw, h = rh, rect = new RectInt(rx, ry, rw, rh) });
            FillRect(map, w, rx, ry, rw, rh, true);
        }

        // --- phase 3: corridors (chain each room to the previous one) ---
        for (int i = 1; i < rooms.Count; i++)
        {
            var a = rooms[i - 1]; var b = rooms[i];
            int ax = a.x + a.w / 2, ay = a.y + a.h / 2;
            int bx = b.x + b.w / 2, by = b.y + b.h / 2;
            if (rng.NextFloat() < 0.5f) { FillRect(map, w, ax, ay, 1, by - ay, true); FillRect(map, w, ax, by, bx - ax, 1, true); }
            else { FillRect(map, w, ax, ay, bx - ax, 1, true); FillRect(map, w, bx, ay, 1, by - ay, true); }
        }

        for (int yy = 0; yy < h; yy++)
            for (int xx = 0; xx < w; xx++)
                FillBlock(xx * cell, yy * cell, cell,
                    map[yy * w + xx] ? new Color(0.77f, 0.95f, 0.42f) : new Color(0.11f, 0.13f, 0.11f));
        // CHALLENGE: FillRect with negative extents currently misbehaves — fix
        // it so corridor direction never matters, then randomise room shapes
        // (circles, crosses) for variety.
    }

    void FillRect(bool[] m, int w, int x, int y, int wdt, int hgt, bool v)
    {
        for (int yy = Mathf.Min(y, y + hgt); yy <= Mathf.Max(y, y + hgt); yy++)
            for (int xx = Mathf.Min(x, x + wdt); xx <= Mathf.Max(x, x + wdt); xx++)
                if (xx >= 0 && yy >= 0 && xx < w && yy < w) m[yy * w + xx] = v;
    }
    #endregion

    // =====================================================================
    //  METHOD 07 — WAVE FUNCTION COLLAPSE
    //  Every cell holds a bitmask of allowed tiles. Collapse the lowest-
    //  entropy cell, then prune neighbours whose sockets no longer match.
    //  No backtracking here: a contradiction restarts the attempt.
    // =====================================================================
    #region 07 wave function collapse
    struct WfcTile { public int n, e, s, w; public float weight; public Color col; public bool road; }
    static readonly WfcTile[] Tiles =
    {
        new WfcTile{ n=0,e=0,s=0,w=0, weight=3f,  col=new Color(0.23f,0.43f,0.56f) },                 // 0 water
        new WfcTile{ n=1,e=1,s=1,w=1, weight=4f,  col=new Color(0.37f,0.54f,0.23f) },                 // 1 grass
        new WfcTile{ n=1,e=2,s=1,w=2, weight=1.4f,col=new Color(0.54f,0.48f,0.35f), road=true },      // 2 road H
        new WfcTile{ n=2,e=1,s=2,w=1, weight=1.4f,col=new Color(0.54f,0.48f,0.35f), road=true },      // 3 road V
        new WfcTile{ n=2,e=2,s=2,w=2, weight=0.5f,col=new Color(0.54f,0.48f,0.35f), road=true },      // 4 crossroads
        new WfcTile{ n=2,e=1,s=1,w=1, weight=0.6f,col=new Color(0.54f,0.48f,0.35f), road=true },      // 5 dead-end N
        new WfcTile{ n=1,e=2,s=1,w=1, weight=0.6f,col=new Color(0.54f,0.48f,0.35f), road=true },      // 6 dead-end E
        new WfcTile{ n=1,e=1,s=2,w=1, weight=0.6f,col=new Color(0.54f,0.48f,0.35f), road=true },      // 7 dead-end S
        new WfcTile{ n=1,e=1,s=1,w=2, weight=0.6f,col=new Color(0.54f,0.48f,0.35f), road=true },      // 8 dead-end W
        new WfcTile{ n=0,e=2,s=0,w=2, weight=0.4f,col=new Color(0.54f,0.48f,0.35f), road=true },      // 9 bridge H
        new WfcTile{ n=2,e=0,s=2,w=0, weight=0.4f,col=new Color(0.54f,0.48f,0.35f), road=true },      // 10 bridge V
        new WfcTile{ n=0,e=0,s=1,w=1, weight=0.2f,col=new Color(0.77f,0.71f,0.53f) },                 // 11 shore
        new WfcTile{ n=1,e=1,s=0,w=0, weight=0.2f,col=new Color(0.77f,0.71f,0.53f) }                  // 12 shore
    };
    const int WfcN = 13;
    static readonly int[] Opp = { 2, 3, 0, 1 }; // opposite side: N,E,S,W

    void GenWfc()
    {
        int gw = 64, gh = 64, cell = textureSize / gw;
        var rng = new Xorshift32((uint)seed);

        // compat[t, side] = bitmask of tiles allowed on that side of tile t
        var compat = new int[WfcN, 4];
        for (int t = 0; t < WfcN; t++)
            for (int side = 0; side < 4; side++)
                for (int u = 0; u < WfcN; u++)
                {
                    int uSocket = side == 0 ? Tiles[u].n : side == 1 ? Tiles[u].e : side == 2 ? Tiles[u].s : Tiles[u].w;
                    int tSocket = side == 0 ? Tiles[t].n : side == 1 ? Tiles[t].e : side == 2 ? Tiles[t].s : Tiles[t].w;
                    if (uSocket == tSocket) compat[t, side] |= 1 << u;
                }

        var allowed = new int[gw * gh];
        var fixedTile = new sbyte[gw * gh];
        for (int attempt = 0; attempt < 8; attempt++)   // contradictions restart
        {
            for (int i = 0; i < allowed.Length; i++) { allowed[i] = (1 << WfcN) - 1; fixedTile[i] = -1; }
            var stack = new Stack<int>();

            bool done = false, contradiction = false;
            while (!done && !contradiction)
            {
                int best = -1, bestCount = int.MaxValue;
                for (int i = 0; i < allowed.Length; i++)
                {
                    if (fixedTile[i] != -1) continue;
                    int c = PopCount(allowed[i]);
                    if (c == 0) { contradiction = true; break; }
                    if (c == 1) { fixedTile[i] = (sbyte)FirstBit(allowed[i]); stack.Push(i); Propagate(allowed, fixedTile, compat, stack, gw, gh); i = -1; continue; }
                    if (c < bestCount) { bestCount = c; best = i; }
                }
                if (contradiction || best < 0) { done = true; break; }

                // weighted random pick among the still-allowed tiles
                float sum = 0;
                for (int t = 0; t < WfcN; t++) if ((allowed[best] >> t & 1) != 0) sum += Tiles[t].weight;
                float r = rng.NextFloat() * sum; int pick = 0;
                for (int t = 0; t < WfcN; t++)
                {
                    if ((allowed[best] >> t & 1) == 0) continue;
                    r -= Tiles[t].weight; if (r <= 0f) { pick = t; break; }
                }
                allowed[best] = 1 << pick; fixedTile[best] = (sbyte)pick;
                stack.Push(best);
                Propagate(allowed, fixedTile, compat, stack, gw, gh);
            }
            if (!contradiction) break;
            rng.Reseed((uint)(seed * 7919 + attempt));     // fresh shuffle, same family
        }

        for (int i = 0; i < gw * gh; i++)
        {
            int x = i % gw, y = i / gw;
            int t = fixedTile[i] < 0 ? 1 : fixedTile[i];
            var tile = Tiles[t];
            FillBlock(x * cell, y * cell, cell, tile.col);
            if (tile.road) // draw a socket stub toward each road-facing side
            {
                int cx = x * cell + cell / 2, cy = y * cell + cell / 2, half = cell / 2;
                if (tile.n == 2) FillBlock(cx, y * cell, 2, half, new Color(0.36f, 0.31f, 0.22f));
                if (tile.s == 2) FillBlock(cx, y * cell + half, 2, half, new Color(0.36f, 0.31f, 0.22f));
                if (tile.e == 2) FillBlock(x * cell + half, cy, half, 2, new Color(0.36f, 0.31f, 0.22f));
                if (tile.w == 2) FillBlock(x * cell, cy, half, 2, new Color(0.36f, 0.31f, 0.22f));
            }
        }
        // CHALLENGE: instead of restarting on contradiction, undo the last
        // collapse and pick a different tile — that is backtracking.
        // CHALLENGE: add a "forest" tile type and a weight curve by latitude.
    }

    void Propagate(int[] allowed, sbyte[] fixedTile, int[,] compat, Stack<int> stack, int gw, int gh)
    {
        while (stack.Count > 0)
        {
            int i = stack.Pop(); int x = i % gw, y = i / gw;
            for (int side = 0; side < 4; side++)
            {
                int nx = x + (side == 1 ? 1 : side == 3 ? -1 : 0);
                int ny = y + (side == 0 ? 1 : side == 2 ? -1 : 0);
                if (nx < 0 || ny < 0 || nx >= gw || ny >= gh) continue;
                int ni = ny * gw + nx;
                int ok = 0;
                for (int t = 0; t < WfcN; t++)
                    if ((allowed[i] >> t & 1) != 0) ok |= compat[t, side];
                int pruned = allowed[ni] & ok;
                if (pruned != allowed[ni]) { allowed[ni] = pruned; stack.Push(ni); }
            }
        }
    }

    int PopCount(int m) { int c = 0; while (m != 0) { c += m & 1; m >>= 1; } return c; }
    int FirstBit(int m) { for (int b = 0; b < 32; b++) if ((m >> b & 1) != 0) return b; return 0; }
    #endregion

    // =====================================================================
    //  METHOD 08 — L-SYSTEM PLANT
    //  Rewrite a string (F -> rule), then walk it with a turtle: F forward,
    //  +/- turn, [ ] push/pop branch position.
    // =====================================================================
    #region 08 L-system
    void GenLSystem()
    {
        const string axiom = "F";
        const string rule = "FF-[-F+F+F]+[+F-F-F]";
        const float angle = 22.5f, stepLen = 3.5f;
        const int iterations = 4;

        var sb = new StringBuilder(axiom);
        for (int it = 0; it < iterations; it++)
        {
            var next = new StringBuilder(sb.Length * 8);
            foreach (char ch in sb.ToString()) next.Append(ch == 'F' ? rule : ch.ToString());
            sb = next;
        }
        string s = sb.ToString(); // ~11k symbols at iteration 4

        float a = angle * Mathf.Deg2Rad;
        float x = textureSize / 2f, y = 8f, heading = Mathf.PI / 2f;
        var stackX = new List<float>(); var stackY = new List<float>(); var stackH = new List<float>();
        int drawn = 0;

        foreach (char ch in s)
        {
            if (ch == 'F')
            {
                float nx = x + Mathf.Cos(heading) * stepLen;
                float ny = y + Mathf.Sin(heading) * stepLen;
                Color c = drawn < s.Length * 0.25f ? new Color(0.54f, 0.42f, 0.27f) : new Color(0.37f, 0.54f, 0.23f);
                PlotLine(Mathf.RoundToInt(x), Mathf.RoundToInt(y), Mathf.RoundToInt(nx), Mathf.RoundToInt(ny), c, drawn < s.Length * 0.1f ? 2 : 1);
                x = nx; y = ny; drawn++;
            }
            else if (ch == '+') heading += a;
            else if (ch == '-') heading -= a;
            else if (ch == '[') { stackX.Add(x); stackY.Add(y); stackH.Add(heading); }
            else if (ch == ']') { int last = stackX.Count - 1; x = stackX[last]; y = stackY[last]; heading = stackH[last]; stackX.RemoveAt(last); stackY.RemoveAt(last); stackH.RemoveAt(last); }
        }
        // CHALLENGE: vary stepLen and angle by depth (stackH.Count) — young
        // branches are shorter. Then write a rule that draws roads: F + - plus
        // junction symbols handled by a second turtle pass.
    }

    void PlotLine(int x0, int y0, int x1, int y1, Color c, int thick)
    {
        int dx = Mathf.Abs(x1 - x0), dy = Mathf.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx - dy;
        while (true)
        {
            for (int oy = 0; oy < thick; oy++) for (int ox = 0; ox < thick; ox++) Plot(x0 + ox, y0 + oy, c);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 > -dy) { err -= dy; x0 += sx; }
            if (e2 < dx) { err += dx; y0 += sy; }
        }
    }
    #endregion

    // =====================================================================
    //  METHOD 09 — DIJKSTRA MAP / FLOOD FILL
    //  BFS wave from the centre of a cave; distance bands colour the map.
    //  Grey = unreachable — a connectivity test for free.
    // =====================================================================
    #region 09 dijkstra / flood fill
    void GenDijkstra()
    {
        int w = 128, h = 128, cell = textureSize / w;
        var rng = new Xorshift32((uint)seed);

        // generate a cave with the method 02 rule
        var grid = new bool[w * h];
        for (int i = 0; i < grid.Length; i++) grid[i] = rng.NextFloat() < 0.45f;
        for (int it = 0; it < 5; it++)
        {
            var next = new bool[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                next[y * w + x] = (x == 0 || y == 0 || x == w - 1 || y == h - 1) || CountNeighbours(grid, w, h, x, y) >= 5;
            grid = next;
        }

        // flood from the floor cell nearest the centre
        var dist = new int[w * h];
        for (int i = 0; i < dist.Length; i++) dist[i] = -1;
        var queue = new Queue<int>();
        int src = -1, bd = int.MaxValue;
        for (int y = 1; y < h - 1; y++) for (int x = 1; x < w - 1; x++)
            if (!grid[y * w + x])
            {
                int d = (x - w / 2) * (x - w / 2) + (y - h / 2) * (y - h / 2);
                if (d < bd) { bd = d; src = y * w + x; }
            }
        int distMax = 0;
        if (src >= 0) { dist[src] = 0; queue.Enqueue(src); }
        while (queue.Count > 0)
        {
            int i = queue.Dequeue(); int x = i % w, y = i / w;
            int[] dirs = { 1, -1, w, -w };
            foreach (int d in dirs)
            {
                int ni = i + d;
                if (ni < 0 || ni >= w * h) continue;
                if (grid[ni] || dist[ni] != -1) continue;
                // stay on the same row for horizontal steps (don't wrap edges)
                if (d == 1 && x == w - 1) continue;
                if (d == -1 && x == 0) continue;
                dist[ni] = dist[i] + 1;
                if (dist[ni] > distMax) distMax = dist[ni];
                queue.Enqueue(ni);
            }
        }

        for (int i = 0; i < w * h; i++)
        {
            int x = i % w, y = i / w;
            Color c;
            if (grid[i]) c = new Color(0.14f, 0.12f, 0.10f);
            else if (dist[i] < 0) c = new Color(0.23f, 0.26f, 0.24f);           // unreachable!
            else { float t = (float)dist[i] / Mathf.Max(1, distMax); c = Color.Lerp(new Color(0.10f, 0.55f, 0.70f), new Color(0.65f, 0.20f, 0.15f), t); }
            FillBlock(x * cell, y * cell, cell, c);
        }
        // CHALLENGE: place the exit at the cell with the largest distance and a
        // key at 60% — then use dist[] to walk a monster toward the player.
    }
    #endregion

    // =====================================================================
    //  METHOD 10 — SEEDED TWINS
    //  Two PRNG instances from one seed produce identical worlds. The left
    //  and right halves of the texture are generated independently — and
    //  match exactly. (Also proves this script is deterministic.)
    // =====================================================================
    #region 10 seeded twins
    void GenSeededTwins()
    {
        int half = textureSize / 2;
        for (int side = 0; side < 2; side++)
        {
            var rng = new Xorshift32((uint)seed);      // SAME seed both sides
            int x0 = side * half;
            for (int y = 0; y < textureSize; y++)
                for (int x = 0; x < half; x++)
                {
                    float t = 0;
                    float amp = 1, freq = 1;
                    for (int o = 0; o < 4; o++) { t += amp * ValueNoise(x * 0.02f * freq, y * 0.02f * freq, rng.NextULong()); amp *= 0.5f; freq *= 2f; }
                    pixels[y * textureSize + x + x0] = TerrainColor(t / 1.875f);
                }
        }
        // Both halves match because each rng replays the same number sequence.
        // CHALLENGE: change the LEFT side only to rng.Reseed(seed + 1) and see
        // how one bit of seed reshapes a whole world.
        // CHALLENGE: save the seed to PlayerPrefs and rebuild the exact world
        // in the next session — that is how generated worlds are "saved".
    }
    #endregion

    // =====================================================================
    //  Shared helpers
    // =====================================================================
    #region helpers
    // Fractal Brownian motion: stacked octaves of Mathf.PerlinNoise.
    float Fbm(float x, float y, int oct, float pers)
    {
        float sum = 0, amp = 1, freq = 1, norm = 0;
        for (int o = 0; o < oct; o++)
        {
            sum += amp * Mathf.PerlinNoise(x * freq + o * 17.31f, y * freq + o * 9.7f);
            norm += amp; amp *= pers; freq *= 2;
        }
        return sum / norm;
    }

    // Smooth value noise from an integer hash — matches the lesson demos.
    static float ValueNoise(float x, float y, ulong hashSeed)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        float sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy);
        float n00 = Hash2(x0, y0, hashSeed), n10 = Hash2(x0 + 1, y0, hashSeed);
        float n01 = Hash2(x0, y0 + 1, hashSeed), n11 = Hash2(x0 + 1, y0 + 1, hashSeed);
        return (n00 * (1 - sx) + n10 * sx) * (1 - sy) + (n01 * (1 - sx) + n11 * sx) * sy;
    }

    static float Hash2(int x, int y, ulong seed)
    {
        ulong h = seed ^ ((ulong)(uint)x * 374761393UL) ^ ((ulong)(uint)y * 668265263UL);
        h = (h ^ (h >> 13)) * 1274126177UL;
        h ^= h >> 16;
        return (h & 0xFFFFFF) / (float)0xFFFFFF;
    }

    // Lesson terrain palette: deep water -> shore -> grass -> rock -> snow.
    static Color TerrainColor(float t)
    {
        if (t < 0.30f) return new Color(0.15f, 0.28f, 0.40f);
        if (t < 0.36f) return new Color(0.77f, 0.71f, 0.53f);
        if (t < 0.62f) { float k = (t - 0.36f) / 0.26f; return Color.Lerp(new Color(0.29f, 0.49f, 0.23f), new Color(0.38f, 0.56f, 0.25f), k); }
        if (t < 0.80f) { float k = (t - 0.62f) / 0.18f; return Color.Lerp(new Color(0.50f, 0.46f, 0.36f), new Color(0.58f, 0.55f, 0.52f), k); }
        return Color.Lerp(new Color(0.91f, 0.91f, 0.93f), new Color(1f, 1f, 1f), (t - 0.80f) / 0.20f);
    }

    static Color ColorHSV(float h, float s, float v)
    {
        Color c = Color.HSVToRGB(h, s, v);
        return c;
    }

    void Plot(int x, int y, Color c)
    {
        if (x < 0 || y < 0 || x >= textureSize || y >= textureSize) return;
        pixels[y * textureSize + x] = c;
    }

    void FillBlock(int x, int y, int size, Color c) { FillBlock(x, y, size, size, c); }
    void FillBlock(int x, int y, int w, int h, Color c)
    {
        for (int yy = y; yy < y + h; yy++)
            for (int xx = x; xx < x + w; xx++)
                Plot(xx, yy, c);
    }
    #endregion

    // =====================================================================
    //  Xorshift32 — a deterministic pseudo-random generator in 4 lines.
    //  Same seed -> same sequence, forever, on every platform. This is
    //  method 10, and the backbone of every other method above.
    // =====================================================================
    public struct Xorshift32
    {
        uint state;
        public Xorshift32(uint seed) { state = seed == 0 ? 0x9E3779B9u : seed; }
        public void Reseed(uint s) { state = s == 0 ? 0x9E3779B9u : s; }
        public uint Next() { state ^= state << 13; state ^= state >> 17; state ^= state << 5; return state; }
        public float NextFloat() { return Next() / 4294967295f; } // 0..1
        public int Range(int max) { return (int)(Next() % (uint)Mathf.Max(1, max)); } // 0..max-1
        public ulong NextULong() { return ((ulong)Next() << 32) | Next(); }
    }
}
