using System.Collections; using System.Collections.Generic; using UnityEngine;
namespace PMW
{
    /// The buildings outside the middle of town. The shell of each is part of its tile; everything that makes it a building and not a box (frames, gutters, balconies, roller doors, tanks, vents) is put on for the streets round you and taken off again behind you.
    public partial class Island
    {
        enum Quarter { Town, Docks, Old, Hill, Works, Rich } Material shutter, deck, slate, plank, iron, rust, green, glassy, white, tank, lampOn; Material[] clay, timbers;
        void Trades()
        {
            shutter = Art.Surface("shutter", new Color(.80f, .82f, .86f), .5f, .42f, 1.1f); deck = Art.Surface("corrugated", new Color(.66f, .69f, .74f), .8f, .5f, 1.1f); slate = Art.Surface("rooftile", new Color(.36f, .39f, .46f), 1.1f, .3f, 1.1f); plank = Art.Surface("boards", new Color(.96f, .93f, .86f), .55f, .25f, 1); iron = Art.Plain("ironwork", new Color(.05f, .055f, .065f), .5f, .7f); rust = Art.Surface("corrugated", new Color(.86f, .52f, .34f), .8f, .2f, 1.1f); green = Art.Surface("grass", new Color(.45f, .58f, .3f), .4f, .08f, 1); glassy = Art.Plain("pane", new Color(.10f, .16f, .20f), .92f, .35f); white = Art.Plain("frames", new Color(.84f, .83f, .78f), .4f); tank = Art.Plain("water tank", new Color(.055f, .06f, .07f), .45f); lampOn = Art.Plain("wall lamp", new Color(1, .74f, .4f), .5f, 0, .9f);
            clay = new[] { tile, Art.Surface("rooftile", new Color(.70f, .30f, .20f), .8f, .2f, 1.3f), Art.Surface("rooftile", new Color(.92f, .50f, .30f), .8f, .2f, 1.3f) }; timbers = new[] { Art.Plain("shutters0", new Color(.10f, .26f, .24f), .35f), Art.Plain("shutters1", new Color(.36f, .10f, .08f), .35f), Art.Plain("shutters2", new Color(.12f, .18f, .34f), .35f), Art.Plain("shutters3", new Color(.30f, .19f, .10f), .3f) };
        }
        static Quarter At_(Vector3 p) => World.Area(World.ToMap(p)) switch { "The Harbour" => Quarter.Docks, "Old Town" => Quarter.Old, "Meera Hill" or "Vardhan Peak" or "Golden Hour Cliffs" => Quarter.Hill, "Industrial East" => Quarter.Works, "The Island" => Quarter.Rich, _ => Quarter.Town };
        /// One building's own corner of the world: x along its front, z out of the front door, y up from its floor.
        struct Lot
        {
            public Vector3 at, f, r; public float w, d, h, lo, hi, u; public int kind, seed; public Quarter quarter; public Vector3 P(float x, float y, float z) => new(at.x + r.x * x + f.x * z, hi + y, at.z + r.z * x + f.z * z);
            public int Pick(int n, int salt) { var v = (uint)(seed * 7919 + salt * 104729); v ^= v >> 11; v *= 2654435761; return (int)((v >> 12) % (uint)n); }
        }
        Lot Plot(int k)
        {
            var o = k * 10; var a = houses[o + 2]; var l = new Lot { at = new(houses[o], 0, houses[o + 1]), w = houses[o + 3] / 2, d = houses[o + 4] / 2, h = houses[o + 5], lo = houses[o + 8] - .6f, hi = houses[o + 9] + .15f, kind = (int)houses[o + 6], seed = (int)houses[o + 7] }; l.f = new(Mathf.Sin(a), 0, Mathf.Cos(a)); l.r = new(l.f.z, 0, -l.f.x); l.u = l.seed % 8 / 8f; l.quarter = At_(l.at); return l;
        }
        Material Front(in Lot l)
        {
            var q = l.Pick(4, 3); string n; if (l.kind == 0) n = l.h > 48 ? l.seed % 3 > 0 ? "f_glass" : "f_office" : l.quarter switch { Quarter.Old => new[] { "f_plaster", "f_brick", "f_stone", "f_plaster" }[q], Quarter.Rich => new[] { "f_glass", "f_plaster", "f_stone", "f_glass" }[q], Quarter.Hill => new[] { "f_plaster", "f_stone", "f_brown", "f_plaster" }[q], _ => new[] { "f_brick", "f_brown", "f_stone", "f_office" }[q] }; else n = l.seed % 3 == 0 ? "f_brick" : "f_plaster"; var v = l.Pick(4, 9); return city.fronts[v == 0 ? n : n + v];
        }
        readonly Dictionary<int, (int style, bool roofed)> manner = new(); readonly HashSet<int> peopled = new(); static int Cut(string n) { var e = 2; while (e < n.Length && char.IsLetter(n[e])) e++; return e; }
        static bool Mansard(in Lot l) => l.kind == 0 && l.h < 24 && (l.quarter == Quarter.Old || l.quarter == Quarter.Hill && l.seed % 3 == 0); static bool Garden(in Lot l) => l.kind == 1 && l.quarter is Quarter.Hill or Quarter.Rich && l.seed % 5 < 2;
        /// The walls and the roof, seen from as far as the building is seen at all.
        void House(Sheet s, int k)
        {
            var l = Plot(k); var (at, f, w, d, h, lo, hi, u) = (l.at, l.f, l.w, l.d, l.h, l.lo, l.hi, l.u); const float bay = 1 / 28f; void At(Material m, float x, float z, float hw, float hd, float y0, float y1, float scale = .25f, bool lid = true) => Block(s, m, l.P(x, 0, z), f, hw, hd, hi + y0, hi + y1, scale, lid);
            wash = l.kind == 0 ? City.Stone_(l.seed * 31 + 7) : Color.white;
            if (l.kind == 0)
            {
                var m = Front(l); var glass = m.name.Contains("f_glass"); Block(s, city.trim, at, f, w, d, lo, hi, 1, false); Shops(s, city.shops[l.seed % 2], at, f, w - .35f, d - .35f, hi, hi + 4.6f, u); Block(s, glass ? city.pole : city.trim, at, f, w + .3f, d + .3f, hi + 4.35f, hi + 4.75f); var top = Mansard(l) ? h - 2.6f : h;
                if (h > 30)     // tall ones step back as they rise
                {
                    var a = h * .55f; var b = h * .82f; Block(s, m, at, f, w, d, hi + 4.75f, hi + a, bay, false, u); Block(s, city.roof, at, f, w + .25f, d + .25f, hi + a, hi + a + .9f); At(m, 0, 0, w * .84f, d * .84f, a + .9f, b, bay, false); At(city.roof, 0, 0, w * .84f + .2f, d * .84f + .2f, b, b + .8f); At(m, 0, 0, w * .62f, d * .66f, b + .8f, h, bay, false); At(city.roof, 0, 0, w * .62f + .2f, d * .66f + .2f, h, h + 1); if (h > 60) At(city.metal, 0, 0, .22f, .22f, h + 1, h + 15);
                }
                else Block(s, m, at, f, w, d, hi + 4.75f, hi + top, bay, false, u);
                if (Mansard(l)) { Block(s, city.trim, at, f, w + .4f, d + .4f, hi + top, hi + top + .35f); Slope(s, slate, l, w + .15f, d + .15f, top + .35f, w - 1.25f, d - 1.25f, h + 1.1f); At(slate, 0, 0, w - 1.25f, d - 1.25f, h + 1, h + 1.15f, .5f); } else if (h <= 30) { Block(s, city.trim, at, f, w + .25f, d + .25f, hi + h, hi + h + .35f); Parapet(s, l, h, .9f); }
                if (!Mansard(l)) { var from = s.Count; var box = new Rect(-w, -d, w * 2, d * 2); var step = h > 30; var v = m.name; var kind = v.StartsWith("f_") ? v[..(v.IndexOf('.') > 0 ? Cut(v) : Cut(v))] : "f_brick"; Crowd.From = new(at.x, 0, at.z); Crowd.Ahead = f; var keep = city.Hush(new Sheet()); manner[k] = city.Character(s, box, new Rect(-w * .84f, -d * .84f, w * 1.68f, d * 1.68f), hi, hi + 4.75f, hi + (step ? h * .55f : h), hi + (step ? h * .82f : h), kind, m, Color.white, wash, 2, step, u, 0, l.seed * 7919 + 1, step); city.Hush(keep); Crowd.Ahead = Vector3.zero; s.Place(from, new(at.x, 0, at.z), l.r, f); }
            }
            else if (l.kind == 1)
            {
                var m = paints[l.Pick(5, 1)]; Block(s, city.trim, at, f, w + .1f, d + .1f, lo, hi + .2f, 1, false); Block(s, Front(l), at, f, w, d, hi + .2f, hi + h, bay, false, u);
                if (Garden(l)) { Block(s, city.trim, at, f, w + .35f, d + .35f, hi + h, hi + h + .3f); Parapet(s, l, h, .7f); At(green, 0, 0, w - .5f, d - .5f, h + .3f, h + .5f, .3f); } else { var t = l.quarter == Quarter.Rich ? slate : clay[l.Pick(3, 4)]; var rise = Mathf.Min(d * .62f, 3.4f) + l.Pick(3, 5) * .3f; Gable(s, t, m, at, f, w, d, hi + h, rise); Ridge(s, l, h, rise); }
                At(m, l.seed % 2 == 0 ? w * .3f : -w * .3f, d + .7f, 1.5f, .9f, lo - hi, 2.7f); At(l.quarter == Quarter.Rich ? slate : tile, l.seed % 2 == 0 ? w * .3f : -w * .3f, d + .75f, 1.75f, 1.15f, 2.7f, 2.95f, .5f);
            }
            else if (l.kind == 2)
            {
                var brick = l.seed % 4 == 0; var m = brick ? city.fronts["f_brick" + (1 + l.Pick(3, 7))] : tins[l.Pick(6, 2)]; Block(s, city.kerb, at, f, w + .1f, d + .1f, lo, hi + 1.1f, .4f, false); Block(s, m, at, f, w, d, hi + 1.1f, hi + h, brick ? bay : .5f, false, u); var doors = Mathf.Max(1, Mathf.FloorToInt(w * 2 / 8.5f)); for (var q = 0; q < doors; q++) At(shutter, Spread(q, doors, w), d + .03f, Mouth(w, doors), .06f, 0, 4.7f, .8f);
                if (l.Pick(3, 6) == 0) Saw(s, l, brick ? city.trim : m); else { var rise = Mathf.Min(d * .34f, 4); Gable(s, l.Pick(5, 8) == 0 ? rust : deck, m, at, f, w, d, hi + h, rise); At(deck, 0, 0, w * .82f, .55f, h + rise - .25f, h + rise + .55f, .5f); }
            }
            else if (l.kind == 3) Boxes(s, at, f, w, d, hi - .1f, l.seed);
            else { Block(s, city.trim, at, f, w + .1f, d + .1f, lo, hi + .8f, 1, false); Block(s, city.fronts["f_stone"], at, f, w, d, hi + .8f, hi + h, bay, false, u); Block(s, city.trim, at, f, w + .5f, d + .5f, hi + h, hi + h + .5f); Parapet(s, l, h + .15f, .9f); Gable(s, slate, city.trim, at + f * (d * .8f), l.r, 2.4f, 5, hi + h + .5f, 2.4f); At(city.trim, 0, d + 1.5f, 5, 1.9f, 4.6f, 5.4f); At(city.trim, 0, d + 1.5f, 5.4f, 2.4f, lo - hi, .3f); }
        }
        static float Spread(int q, int n, float w) => (q - (n - 1) / 2f) * (w * 2 / n); static float Mouth(float w, int n) => Mathf.Min(2.4f, w / n * .74f);
        void Parapet(Sheet s, in Lot l, float h, float up) { foreach (var q in new[] { -1, 1 }) { Block(s, city.trim, l.P(0, 0, q * (l.d + .05f)), l.f, l.w + .2f, .16f, l.hi + h + .3f, l.hi + h + .3f + up, .25f); Block(s, city.trim, l.P(q * (l.w + .05f), 0, 0), l.f, .16f, l.d + .2f, l.hi + h + .3f, l.hi + h + .3f + up, .25f); } Block(s, city.roof, l.P(0, 0, 0), l.f, l.w, l.d, l.hi + h + .2f, l.hi + h + .34f); }
        void Ridge(Sheet s, in Lot l, float h, float rise) { Block(s, clay[1], l.P(0, 0, 0), l.f, l.w * 1.08f, .16f, l.hi + h + rise - .08f, l.hi + h + rise + .12f, .8f); var x = l.Pick(2, 12) == 0 ? .55f : -.55f; Block(s, city.fronts["f_brick"], l.P(l.w * x, 0, l.d * .32f), l.f, .5f, .38f, l.hi + h + rise * .3f, l.hi + h + rise + 1.1f, 1 / 14f); Block(s, city.trim, l.P(l.w * x, 0, l.d * .32f), l.f, .6f, .48f, l.hi + h + rise + 1.1f, l.hi + h + rise + 1.28f); }
        /// Four sides leaning in: the lower slope of a mansard.
        void Slope(Sheet s, Material m, in Lot l, float w0, float d0, float y0, float w1, float d1, float y1)
        {
            var q = l; Vector3 C(float a, float b, bool up) => up ? q.P(a * w1, y1, b * d1) : q.P(a * w0, y0, b * d0); void Side(float a0, float b0, float a1, float b1, float len) { var t = Mathf.Sqrt((y1 - y0) * (y1 - y0) + 1.96f); s.Quad(m, C(a0, b0, false), C(a0, b0, true), C(a1, b1, true), C(a1, b1, false), new(0, 0), new(1.2f, t), new(len - 1.2f, t), new(len, 0)); } Side(1, 1, -1, 1, w0 * 2); Side(-1, 1, -1, -1, d0 * 2); Side(-1, -1, 1, -1, w0 * 2); Side(1, -1, 1, 1, d0 * 2);
        }
        /// A sawtooth roof: a row of steep glass lights, each with a long tin slope behind it.
        void Saw(Sheet s, in Lot l, Material end)
        {
            var q = l; var n = Mathf.Max(2, Mathf.RoundToInt(l.w * 2 / 8)); var wide = l.w * 2 / n; const float up = 2.6f; for (var i = 0; i < n; i++) { float x0 = -l.w + i * wide, x1 = x0 + wide; Vector3 P(float x, float y, int z) => q.P(x, q.h + y, z * (q.d + .15f)); s.Quad(deck, P(x0, up, -1), P(x0, up, 1), P(x1, 0, 1), P(x1, 0, -1), new(0, 0), new(l.d * 2, 0), new(l.d * 2, wide), new(0, wide)); s.Quad(glassy, P(x0, 0, 1), P(x0, up, 1), P(x0, up, -1), P(x0, 0, -1)); s.Quad(end, P(x0, 0, -1), P(x0, up, -1), P(x1, 0, -1), P(x1, 0, -1)); s.Quad(end, P(x1, 0, 1), P(x1, 0, 1), P(x0, up, 1), P(x0, 0, 1)); }
        }

        // ------------------------------------------------------------------ what you only see from the street
        const float Plotted = 125, Fitted = 165; readonly Dictionary<(int, int), List<int>> lots = new(); readonly Dictionary<(int, int), GameObject> fitted = new();
        IEnumerator Trim()
        {
            for (var k = 0; k < houses.Length / 10; k++) { var c = (Mathf.FloorToInt(houses[k * 10] / Plotted), Mathf.FloorToInt(houses[k * 10 + 1] / Plotted)); if (!lots.TryGetValue(c, out var l)) lots[c] = l = new(); l.Add(k); } var gone = new List<(int, int)>(); var wait = new WaitForSeconds(.07f);
            while (true)
            {
                yield return wait; var cam = Camera.main; if (!cam) continue; var me = cam.transform.position; float Gap((int x, int z) c) { var x = Mathf.Clamp(me.x, c.x * Plotted, (c.x + 1) * Plotted) - me.x; var z = Mathf.Clamp(me.z, c.z * Plotted, (c.z + 1) * Plotted) - me.z; return Mathf.Sqrt(x * x + z * z); }
                gone.Clear(); foreach (var c in fitted.Keys) if (Gap(c) > Fitted * 1.5f) gone.Add(c); foreach (var c in gone) { var g = fitted[c]; if (g) { Destroy(g.GetComponent<MeshFilter>().sharedMesh); Destroy(g); } fitted.Remove(c); }
                int cx = Mathf.FloorToInt(me.x / Plotted), cz = Mathf.FloorToInt(me.z / Plotted); var best = Fitted; (int, int) pick = default; for (var i = cx - 2; i <= cx + 2; i++) for (var j = cz - 2; j <= cz + 2; j++) { var c = (i, j); if (fitted.ContainsKey(c) || !lots.ContainsKey(c)) continue; var d = Gap(c); if (d < best) { best = d; pick = c; } } if (best >= Fitted) continue;
                var s = new Sheet(); var n = 0; foreach (var k in lots[pick]) { Dress(s, Plot(k), k); if (++n % 7 == 0) yield return null; } if (s.Empty) { fitted[pick] = null; continue; } var o = s.Build("Trim", transform, false); Reach.Add(o, 0, Fitted); fitted[pick] = o;
            }
        }
        void Dress(Sheet s, Lot l, int key)
        {
            var (style, roofed) = manner.TryGetValue(key, out var how) ? how : (-1, true); wash = l.kind == 0 ? City.Stone_(l.seed * 31 + 7) : Color.white;
            void B(Material m, float x, float z, float hw, float hd, float y0, float y1, float scale = .5f) => Block(s, m, l.P(x, 0, z), l.f, hw, hd, l.hi + y0, l.hi + y1, scale); var glass = l.kind == 0 && Front(l).name.Contains("f_glass"); float w = l.w, d = l.d, h = l.h;
            void Air(float x, float y, float z) { B(white, x, z, .42f, .2f, y, y + .6f); B(iron, x, z + Mathf.Sign(z) * .2f, .24f, .015f, y + .08f, y + .52f); } void Lamp(float x, float y) { B(iron, x, d + .25f, .03f, .28f, y + .2f, y + .26f); B(lampOn, x, d + .5f, .13f, .13f, y, y + .2f); }
            void Tank(float x, float z, float y) { for (var q = 0; q < 4; q++) B(iron, x + (q % 2 * 2 - 1) * .55f, z + (q / 2 * 2 - 1) * .55f, .05f, .05f, y, y + 1.1f); Drum(s, tank, l.P(x, y + 1.1f, z), .85f, 1.5f); }
            if (l.kind == 0)
            {
                // Piers between the shops, a fascia over them, awnings, and things hung on the wall above.
                var n = Mathf.Max(1, Mathf.RoundToInt(w * 2 / 5.5f)); for (var i = 0; i <= n; i++) B(glass ? city.pole : city.trim, -w + i * (w * 2 / n), d - .05f, .28f, .3f, 0, 4.4f); for (var i = 0; i < n; i++) { var x = -w + (i + .5f) * (w * 2 / n); var half = w / n - .4f; B(iron, x, d - .28f, .05f, .05f, 0, 3.4f); B(city.trim, x, d - .12f, half, .1f, 0, .45f); var t = l.Pick(6, i + 20); if (t < 3) Canopy(s, l, tins[(l.seed + i) % 6], x, half, 3.45f); else if (t == 3) B(timbers[(l.seed + i) % 4], x, d + .1f, half, .12f, 3.45f, 4.25f); else if (t == 4) { B(shutter, x, d - .2f, half, .05f, .3f, 3.4f, .8f); } }
                var floors = Mathf.Max(1, Mathf.FloorToInt((Mathf.Min(h, h > 30 ? h * .55f : h) - 5) / 3.5f)); if (glass) { var m = Mathf.Max(3, Mathf.RoundToInt(w * 2 / 2.3f)); var top = h > 30 ? h * .55f : h; for (var i = 0; i <= m; i++) { B(city.metal, -w + i * (w * 2 / m), d + .12f, .05f, .14f, 4.75f, top); } for (var i = 0; i < floors; i += 1) B(city.metal, 0, d + .06f, w, .08f, 4.75f + i * 3.5f + 3.2f, 4.75f + i * 3.5f + 3.42f); }
                else
                {
                    foreach (var side in new[] { -1, 1 }) for (var q = 0; q < 2; q++) { for (float y = 5; y < (h > 30 ? h * .55f : h) - 1; y += 1.3f) B(city.trim, side * (w - .2f), (q * 2 - 1) * (d - .1f), .32f, .2f, y, y + .9f); }       // quoins
                    for (var i = 1; i < floors; i += 2) { B(city.trim, 0, d + .06f, w, .1f, 4.75f + i * 3.5f - .1f, 4.75f + i * 3.5f + .12f); B(city.trim, 0, -d - .06f, w, .1f, 4.75f + i * 3.5f - .1f, 4.75f + i * 3.5f + .12f); } var bays = Mathf.Max(1, Mathf.RoundToInt(w * 2 / 3.5f)); var step = w * 2 / bays;
                    for (var i = 0; i < Mathf.Min(floors, 7); i++) for (var q = 0; q < bays; q++) { var x = -w + (q + .5f) * step; var y = 4.75f + i * 3.5f; var t = l.Pick(9, 40 + i * 13 + q); if (style is 1 or 2) { } else if (t < (l.quarter == Quarter.Old ? 4 : 2)) Balcony(s, l, x, y + .15f, Mathf.Min(1.35f, step * .42f), t == 0); else if (t == 7) Air(x, y + .5f, d + .22f); else if (t == 8 && l.quarter == Quarter.Old) { B(timbers[l.seed % 4], x - .85f, d + .05f, .28f, .05f, y + .9f, y + 2.6f); B(timbers[l.seed % 4], x + .85f, d + .05f, .28f, .05f, y + .9f, y + 2.6f); } } B(city.metal, w - .5f, d + .12f, .07f, .07f, .3f, h); B(city.metal, -w + .5f, -d - .12f, .07f, .07f, .3f, h);
                    if (!Mansard(l)) for (var i = 0; i < Mathf.RoundToInt(w * 2 / .9f); i++) B(city.trim, -w + .45f + i * .9f, d + .3f, .12f, .16f, h - .15f, h + .25f);
                    else for (var i = 0; i < Mathf.Max(1, Mathf.RoundToInt(w * 2 / 4)); i++) { var k = Mathf.Max(1, Mathf.RoundToInt(w * 2 / 4)); var x = Spread(i, k, w); B(white, x, d - .35f, .75f, .55f, h - 2.15f, h - .25f); B(glassy, x, d + .21f, .55f, .02f, h - 1.95f, h - .45f); B(white, x, d + .23f, .04f, .02f, h - 1.95f, h - .45f); B(slate, x, d - .25f, .95f, .75f, h - .25f, h - .08f); }
                }
                if (h > 30 && Mathf.Min(w, d) * .62f > 3.6f) { var from = s.Count; Crowd.From = new(l.at.x, 0, l.at.z); Crowd.Ahead = l.f; Crowd.Silent = !peopled.Add(key); city.RoofOf(s, new Rect(-w * .62f, -d * .66f, w * 1.24f, d * 1.32f), l.hi + h + 1.02f, 20, l.seed * 31 + 9); Crowd.Silent = false; Crowd.Ahead = Vector3.zero; s.Place(from, new(l.at.x, 0, l.at.z), l.r, l.f); }
                if (h > 8 && !Mansard(l) && h <= 30 && !roofed && Mathf.Min(w, d) > 4) { var from = s.Count; Crowd.From = new(l.at.x, 0, l.at.z); Crowd.Ahead = l.f; Crowd.Silent = !peopled.Add(key); city.RoofOf(s, new Rect(-w, -d, w * 2, d * 2), l.hi + h + .35f, h, l.seed * 31 + 5); Crowd.Silent = false; Crowd.Ahead = Vector3.zero; s.Place(from, new(l.at.x, 0, l.at.z), l.r, l.f); }
                else if (h > 8 && !Mansard(l) && h <= 30 && !roofed) { Tank(w * .45f, -d * .35f, h + .3f); if (l.seed % 2 == 0) Tank(w * .15f, -d * .45f, h + .3f); B(city.roof, -w * .45f, -d * .2f, 1.7f, 1.5f, h + .3f, h + 2.7f); B(iron, -w * .45f, -d * .2f + 1.5f, .45f, .03f, h + .3f, h + 2.3f); for (var i = 0; i < 3; i++) Air(-w * .1f + i * 1.3f, h + .34f, d * .35f); B(iron, w * .7f, d * .5f, .03f, .03f, h, h + 4); B(iron, w * .7f, d * .5f, .6f, .02f, h + 3.5f, h + 3.56f); }
            }
            else if (l.kind == 1)
            {
                var n = Mathf.Max(2, Mathf.RoundToInt(w * 2 / 3.6f)); var side = l.seed % 2 == 0 ? 1 : -1; for (var i = 0; i < 2 && i * 3.1f + 2.8f < h + .6f; i++) for (var q = 0; q < n; q++) { var x = Spread(q, n, w); if (i == 0 && Mathf.Abs(x - side * w * .3f) < 2) continue; var y = .95f + i * 3.1f; B(white, x, d + .05f, .72f, .07f, y - .08f, y + 1.45f); B(glassy, x, d + .11f, .6f, .03f, y + .04f, y + 1.33f); B(white, x, d + .13f, .035f, .03f, y, y + 1.38f); B(white, x, d + .13f, .6f, .03f, y + .66f, y + .72f); B(city.trim, x, d + .12f, .85f, .16f, y - .18f, y - .08f); if (l.seed % 3 > 0) { B(timbers[l.seed % 4], x - 1.02f, d + .05f, .26f, .05f, y - .05f, y + 1.42f); B(timbers[l.seed % 4], x + 1.02f, d + .05f, .26f, .05f, y - .05f, y + 1.42f); } if (i == 1 && q % 2 == 0) { B(timbers[3], x, d + .3f, .7f, .15f, y - .42f, y - .16f); B(green, x, d + .3f, .66f, .13f, y - .16f, y + .04f); } }
                var door = side * w * .3f; B(timbers[(l.seed + 1) % 4], door, d + 1.63f, .5f, .04f, .1f, 2.2f); B(white, door, d + 1.61f, .64f, .03f, .05f, 2.35f); B(city.trim, door, d + 2, 1.1f, .5f, -.1f, .1f); Lamp(door + 1.2f, 2.1f); B(white, 0, d * 1.08f, w * 1.08f, .08f, h - .28f, h - .1f); B(city.metal, 0, d * 1.08f + .1f, w * 1.08f, .08f, h - .12f, h); B(city.metal, w * .97f, d + .1f, .05f, .05f, .1f, h - .1f); foreach (var q in new[] { -1, 1 }) { B(city.trim, q * (w + 1.2f) * .75f, d + 3.6f, (w + 1.2f) * .25f - .1f, .12f, -.3f, .95f); B(city.trim, q * (w + 1.2f) * .5f, d + 3.6f, .18f, .18f, -.3f, 1.25f); } if (l.seed % 3 == 0) Air(-side * w * .6f, h * .45f, -d - .22f); if (Garden(l)) for (var q = 0; q < 4; q++) B(green, -w * .6f + q * w * .4f, -d * .2f, .5f, .5f, h + .5f, h + 1.1f);
            }
            else if (l.kind == 2)
            {
                var n = Mathf.Max(1, Mathf.FloorToInt(w * 2 / 8.5f)); var gate = Mouth(w, n); for (var q = 0; q < n; q++) { var x = Spread(q, n, w); foreach (var e in new[] { -1, 1 }) { B(city.yellow, x + e * (gate + .14f), d + .12f, .13f, .14f, 0, 1.3f); B(iron, x + e * (gate + .14f), d + .1f, .12f, .12f, 1.3f, 5); B(city.yellow, x + e * (gate + .5f), d + 1, .11f, .11f, -.1f, 1); } B(iron, x, d + .1f, gate + .26f, .13f, 4.7f, 5); B(iron, x, d + .25f, gate + .2f, .24f, 4.6f, 5.05f); Canopy(s, l, deck, x, gate + .5f, 5.6f); Lamp(x, 5.9f); B(iron, x, d + .12f, gate, .03f, .05f, .18f); }
                for (var x = -w; x <= w + .1f; x += w * 2 / Mathf.Max(2, Mathf.RoundToInt(w * 2 / 5))) { B(iron, x, d + .05f, .11f, .1f, 1, h); B(iron, x, -d - .05f, .11f, .1f, 1, h); } for (var z = -d + 2.5f; z < d - 2; z += 5) foreach (var e in new[] { -1, 1 }) { B(iron, e * (w + .05f), z, .1f, .11f, 1, h); if (h > 6) { B(white, e * (w + .04f), z + 2.4f, .05f, 1.6f, h - 2.1f, h - .7f); B(glassy, e * (w + .08f), z + 2.4f, .04f, 1.5f, h - 2, h - .8f); } } if (h > 7.5f) for (var x = -w + 2; x < w - 1.5f; x += 3.4f) { B(white, x, d + .04f, 1.3f, .05f, h - 1.9f, h - .6f); B(glassy, x, d + .08f, 1.2f, .04f, h - 1.8f, h - .7f); for (var q = -1; q <= 1; q++) B(white, x + q * .6f, d + .12f, .03f, .02f, h - 1.8f, h - .7f); }
                B(city.metal, 0, d * 1.08f, w * 1.06f, .12f, h - .22f, h - .02f); B(city.metal, 0, -d * 1.08f, w * 1.06f, .12f, h - .22f, h - .02f); foreach (var e in new[] { -1, 1 }) B(city.metal, e * (w - .3f), d + .18f, .09f, .09f, 0, h); for (var q = 0; q < 3; q++) { var x = (q - 1) * w * .55f; Drum(s, city.metal, l.P(x, h + Mathf.Min(d * .34f, 4) + .4f, 0), .5f, .7f); } B(city.fronts["f_plaster"], w * .78f, d + .06f, .6f, .03f, .1f, 2.2f, .1f); for (var q = 0; q < l.Pick(4, 31); q++) { var x = -w * .5f + q * 1.5f; for (var t = 0; t < 1 + (l.seed + q) % 3; t++) B(timbers[3], x, d + 2.2f, .6f, .5f, -.05f + t * .16f, .07f + t * .16f); }
            }
            else if (l.kind == 4) { for (var q = 0; q < 4; q++) Drum(s, white, l.P(-3.9f + q * 2.6f, .3f, d + 2.6f), .32f, 4.3f); for (var q = 0; q < 3; q++) B(city.trim, 0, d + 4 + q * .4f, 5.4f, .22f, -.3f, .3f - q * .15f); B(timbers[3], 0, d + .06f, 1.1f, .05f, .3f, 3.1f); for (float x = -w + .5f; x < w; x += 1) B(city.trim, x, d + .55f, .14f, .14f, h - .1f, h + .2f); }
        }
        /// Tin or cloth on a slope over a door or a shop.
        void Canopy(Sheet s, in Lot l, Material m, float x, float half, float y) { Vector3 a = l.P(x - half, y, l.d + .05f), b = l.P(x + half, y, l.d + .05f), c = l.P(x + half, y - .5f, l.d + 1.5f), e = l.P(x - half, y - .5f, l.d + 1.5f), dn = Vector3.down * .22f; float t = half * 2; s.Quad(m, a, b, c, e, new(0, 1.6f), new(t, 1.6f), new(t, 0), new(0, 0)); s.Quad(m, e, c, b, a, new(0, 0), new(t, 0), new(t, 1.6f), new(0, 1.6f)); s.Quad(m, e, c, c + dn, e + dn, new(0, .22f), new(t, .22f), new(t, 0), new(0, 0)); s.Quad(m, e + dn, c + dn, c, e, new(0, 0), new(t, 0), new(t, .22f), new(0, .22f)); }
        void Balcony(Sheet s, in Lot l, float x, float y, float half, bool washing)
        {
            var q = l; void B(Material m, float bx, float z, float hw, float hd, float y0, float y1) => Block(s, m, q.P(bx, 0, z), q.f, hw, hd, q.hi + y0, q.hi + y1, .5f); var d = l.d; B(city.trim, x, d + .55f, half, .55f, y - .16f, y); B(iron, x, d + 1.06f, half, .025f, y + .95f, y + 1); foreach (var e in new[] { -1, 1 }) B(iron, x + e * half, d + .55f, .025f, .52f, y + .95f, y + 1); for (var i = 0; i <= 7; i++) B(iron, x - half + i * half * 2 / 7, d + 1.06f, .014f, .014f, y, y + .96f); for (var i = 1; i < 4; i++) foreach (var e in new[] { -1, 1 }) B(iron, x + e * half, d + i * .27f, .014f, .014f, y, y + .96f); B(glassy, x, d + .03f, half * .6f, .03f, y, y + 2.15f); B(white, x, d + .05f, .035f, .03f, y, y + 2.15f); if (washing) for (var i = 0; i < 3; i++) B(tins[(l.seed + i * 2) % 6], x - half * .6f + i * half * .6f, d + 1.1f, half * .24f, .012f, y + .25f, y + .95f); else B(green, x + half * .6f, d + .8f, .2f, .2f, y, y + .55f);
        }
        static void Drum(Sheet s, Material m, Vector3 p, float r, float tall) { const int n = 10; var up = Vector3.up * tall; for (var i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; Vector3 na = new(Mathf.Cos(a), 0, Mathf.Sin(a)), nb = new(Mathf.Cos(b), 0, Mathf.Sin(b)); int v0 = s.Vertex(p + na * r, na, new(i / (float)n, 0)), v1 = s.Vertex(p + na * r + up, na, new(i / (float)n, 1)), v2 = s.Vertex(p + nb * r + up, nb, new((i + 1) / (float)n, 1)), v3 = s.Vertex(p + nb * r, nb, new((i + 1) / (float)n, 0)); s.Out(m, v0, v1, v2); s.Out(m, v0, v2, v3); int c = s.Vertex(p + up, Vector3.up, new(.5f, .5f)), e = s.Vertex(p + na * r + up, Vector3.up, new(0, 0)), g = s.Vertex(p + nb * r + up, Vector3.up, new(1, 0)); s.Out(m, c, e, g); } }
    }
}
