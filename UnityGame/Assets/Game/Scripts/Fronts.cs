using System.Collections.Generic;
using UnityEngine;
namespace PMW
{
    /// What makes one downtown building a different building from the next: real pieces standing off its walls and above its roof.
    /// Stone towers get piers that run past the roof and a stepped crown, brick ones bay windows, plaster ones loggias, offices deep sun blades, glass ones a lit edge and a cut-off top.
    /// Uses its own dice, thrown by where the building stands, so nothing else in the city moves.
    public partial class City
    {
        static readonly Color[] stones = { new(1, 1, 1), new(.36f, .37f, .40f), new(1.02f, .80f, .58f), new(.62f, .31f, .25f), new(.56f, .68f, .64f), new(1.22f, 1.24f, 1.26f), new(.80f, .74f, .66f), new(.30f, .26f, .24f) };
        static readonly Color[] glows = { new(1, .12f, .5f), new(.15f, .65f, 1), new(1, .55f, .1f), new(.45f, 1, .35f), new(.65f, .25f, 1), new(1, .9f, .7f) };
        readonly List<Material> edges = new(); Material ads;
        static int Dice(Rect r) { unchecked { return (Mathf.RoundToInt(r.xMin * 7) * 73856093) ^ (Mathf.RoundToInt(r.yMin * 7) * 19349663); } }
        internal static Color Stone_(int n) => stones[(n & 0x7fffffff) % 97 % stones.Length]; static Color StoneOf(Rect r, bool glassy) => glassy ? Color.white : stones[((Dice(r) >> 4) & 0x7fffffff) % stones.Length];
        Material Edge(int k) { while (edges.Count < glows.Length) edges.Add(Art.Plain("edge light" + edges.Count, glows[edges.Count], .4f, 0, .9f)); return edges[k]; }

        /// bare: the walls only, nothing on the roof. Gives back which manner it chose, and whether that took the roof.
        internal (int style, bool roofed) Character(Sheet s, Rect r, Rect upper, float street, float first, float breakY, float top, string name, Material wall, Color tint, Color stone, int front, bool tiered, float ou, float ov, int dice = 0, bool bare = false)
        {
            var q = new System.Random(Dice(r) ^ dice); int I(int n) => q.Next(n); float F(float a, float b) => a + (float)q.NextDouble() * (b - a); var h = top - street; var glassy = name is "f_glass" or "f_office"; var tone = new Color(tint.r * stone.r, tint.g * stone.g, tint.b * stone.b, 1); Color Tone(float k) => new(tone.r * k, tone.g * k, tone.b * k, 1);
            (Vector2 a, Vector2 d, Vector2 o, float len) Face(Rect rr, int side) { Vector2 a = side switch { 0 => new(rr.xMin, rr.yMin), 1 => new(rr.xMax, rr.yMin), 2 => new(rr.xMax, rr.yMax), _ => new(rr.xMin, rr.yMax) }, b = side switch { 0 => new(rr.xMax, rr.yMin), 1 => new(rr.xMax, rr.yMax), 2 => new(rr.xMin, rr.yMax), _ => new(rr.xMin, rr.yMin) }; var d = (b - a).normalized; return (a, d, new(d.y, -d.x), Vector2.Distance(a, b)); }
            // A block on a wall: from x0 to x1 along it, standing out by deep, between two heights.
            void On_(Sheet to, Rect rr, int side, float x0, float x1, float deep, float y0, float y1, Material m, Color c) { var (a, d, o, _) = Face(rr, side); Vector2 p = a + d * x0 - o * .05f, e = a + d * x1 + o * deep; to.Box(m, new(Mathf.Min(p.x, e.x), y0, Mathf.Min(p.y, e.y)), new(Mathf.Max(p.x, e.x), y1, Mathf.Max(p.y, e.y)), .25f, true, c); }
            Rect In(Rect rr, float k) => Rect.MinMaxRect(rr.xMin + k, rr.yMin + k, rr.xMax - k, rr.yMax - k);
            void Slab(Rect rr, float y0, float y1, Material m, Color c) => s.Box(m, new(rr.xMin, y0, rr.yMin), new(rr.xMax, y1, rr.yMax), .25f, true, c);
            var style = name switch { "f_stone" => I(3) == 0 ? 2 : 0, "f_brick" or "f_brown" => I(3) == 0 ? 0 : 1, "f_plaster" => I(3) == 0 ? 1 : 2, "f_office" => I(3) == 0 ? 0 : 3, _ => 4 }; var crown = tiered ? upper : r;
            if (style == 0)     // piers from the shops to past the roof line, and the crown stepping back above them
            {
                var step = I(2) == 0 ? 3.5f : 7; foreach (var (rr, y0, y1) in tiered ? new[] { (r, first + .2f, breakY), (upper, breakY, top) } : new[] { (r, first + .2f, top) }) for (var side = 0; side < 4; side++) { var len = Face(rr, side).len; for (var x = step; x < len - 1.2f; x += step) { var tall = Mathf.Abs(x % 7) < .1f; On_(s, rr, side, x - (tall ? .42f : .2f), x + (tall ? .42f : .2f), tall ? .5f : .26f, y0, y1 + (tall ? 2.1f : .9f), glassy ? pole : trim, Tone(tall ? .92f : .84f)); } }
                if (!bare && h > 34 && Mathf.Min(crown.width, crown.height) > 9) { var w = Mathf.Min(crown.width, crown.height); var y = top; for (var k = 0; k < 3; k++) { var tier = In(crown, w * (.14f + .11f * k)); var up = F(2.6f, 4.2f); Slab(tier, y - .2f, y + up, k == 0 ? wall : trim, k == 0 ? Tone(.9f) : Tone(.95f - .08f * k)); Slab(In(tier, -.22f), y + up, y + up + .35f, trim, Tone(1)); y += up + .3f; } s.Box(pole, new(crown.center.x - .12f, y, crown.center.y - .12f), new(crown.center.x + .12f, y + h * .16f, crown.center.y + .12f)); Slab(new Rect(crown.center.x - .2f, crown.center.y - .2f, .4f, .4f), y + h * .16f, y + h * .16f + .4f, red, Color.white); }
            }
            if (style == 1)     // bay windows: the wall itself comes forward, windows and all, floor after floor
            {
                var every = 2 + I(2); var deep = F(.75f, 1.1f); var y0 = first + 3.5f; var floors = Mathf.FloorToInt((breakY - 1.6f - y0) / 3.5f); var y1 = y0 + floors * 3.5f; if (floors > 0) for (var side = 0; side < 4; side++)
                {
                    if (side == (front + 2) % 4) continue; var (a, d, o, len) = Face(r, side); for (var k = I(every); (k + 1) * 3.5f < len - .3f; k += every)
                    {
                        float x0 = k * 3.5f + .28f, x1 = (k + 1) * 3.5f - .28f; if (x0 < .3f) continue; Vector3 P(float x, float y, float e) { var p = a + d * x + o * e; return new(p.x, y, p.y); } Vector2 U(float x, float y) => new(ou + x * Bay, ov + (y - first) * Bay);
                        s.Quad(wall, P(x0 + .2f, y0, deep), P(x0 + .2f, y1, deep), P(x1 - .2f, y1, deep), P(x1 - .2f, y0, deep), U(x0 + .2f, y0), U(x0 + .2f, y1), U(x1 - .2f, y1), U(x1 - .2f, y0), Mul(tint, 1.04f), Mul(tint, 1.04f), Mul(tint, 1.04f), Mul(tint, 1.04f));
                        s.Quad(wall, P(x0, y0, 0), P(x0, y1, 0), P(x0 + .2f, y1, deep), P(x0 + .2f, y0, deep), U(k * 3.5f + .02f, y0), U(k * 3.5f + .02f, y1), U(k * 3.5f + .6f, y1), U(k * 3.5f + .6f, y0), Mul(tint, .74f), Mul(tint, .74f), Mul(tint, .86f), Mul(tint, .86f)); s.Quad(wall, P(x1 - .2f, y0, deep), P(x1 - .2f, y1, deep), P(x1, y1, 0), P(x1, y0, 0), U(k * 3.5f + .6f, y0), U(k * 3.5f + .6f, y1), U(k * 3.5f + .02f, y1), U(k * 3.5f + .02f, y0), Mul(tint, .86f), Mul(tint, .86f), Mul(tint, .74f), Mul(tint, .74f));
                        On_(s, r, side, x0 - .08f, x1 + .08f, deep + .12f, y1, y1 + .28f, trim, Tone(1)); On_(s, r, side, x0 - .05f, x1 + .05f, deep + .08f, y0 - .22f, y0, trim, Tone(.9f)); On_(fine, r, side, x0 + .5f, x1 - .5f, deep * .6f, y0 - .75f, y0 - .22f, trim, Tone(.7f));
                    }
                }
                if (!bare && !tiered && h < 40) Tiles(s, r, top, F(2.6f, 3.8f), Tone(1));
            }
            if (style == 2)     // loggias: a deep balcony along every floor, walls between the flats
            {
                var open = I(2) == 0; for (var n = 0; n < 2; n++) { var side = (front + n * (I(2) == 0 ? 1 : 3)) % 4; var len = Face(r, side).len; if (len < 9) continue; float x0 = 1.1f, x1 = len - 1.1f; var deep = F(1.0f, 1.45f); var last = first + 3.5f; for (var y = first + 3.5f; y < breakY - 2.4f; y += 3.5f) { last = y; if (I(3) == 0) { var (pa, pd, po, _) = Face(r, side); var at = pa + pd * F(x0 + .6f, x1 - .6f) + po * (deep - .42f); Crowd.Put(new(at.x, y, at.y), Mathf.Atan2(po.x, po.y) * Mathf.Rad2Deg, I(4) == 0 ? Crowd.Doing.Phone : Crowd.Doing.Lean); } On_(s, r, side, x0, x1, deep, y - .2f, y, trim, Tone(.9f)); On_(s, r, side, x0, x1, deep, y + .86f, y + .94f, open ? pole : trim, open ? Color.white : Tone(1)); if (!open) { var (a, d, o, _) = Face(r, side); Vector2 p = a + d * x0 + o * (deep - .1f), e = a + d * x1 + o * deep; s.Box(trim, new(Mathf.Min(p.x, e.x), y, Mathf.Min(p.y, e.y)), new(Mathf.Max(p.x, e.x), y + .88f, Mathf.Max(p.y, e.y)), .25f, false, Tone(1.02f)); } else for (var x = x0 + .1f; x < x1; x += .7f) { var (a, d, o, _) = Face(r, side); var p = a + d * x + o * (deep - .05f); fine.Box(pole, new(p.x - .025f, y, p.y - .025f), new(p.x + .025f, y + .88f, p.y + .025f), .25f, false); } } for (var x = x0; x <= x1 + .01f; x += (x1 - x0) / Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / 7))) On_(s, r, side, x - .09f, x + .09f, deep - .04f, first + 3.5f, last + 3.1f, trim, Tone(.84f)); On_(s, r, side, x0 - .2f, x1 + .2f, deep + .15f, last + 3.1f, last + 3.32f, trim, Tone(1)); }
            }
            if (style == 3)     // sun blades round every floor
            {
                var deep = F(.5f, .85f); var pale = I(2) == 0; for (var y = first + 3.5f; y < breakY - 1.5f; y += 3.5f) s.Box(pale ? trim : pole, new(r.xMin - deep, y - .16f, r.yMin - deep), new(r.xMax + deep, y + .12f, r.yMax + deep), .25f, true, pale ? new Color(1.15f, 1.16f, 1.18f, 1) : Color.white); if (tiered) for (var y = breakY + 3.5f; y < top - 1.5f; y += 3.5f) s.Box(pale ? trim : pole, new(upper.xMin - deep, y - .16f, upper.yMin - deep), new(upper.xMax + deep, y + .12f, upper.yMax + deep), .25f, true, pale ? new Color(1.15f, 1.16f, 1.18f, 1) : Color.white);
            }
            if (style == 4 || h > 52 && style == 3)     // a line of light up the corners, and a top cut on the slant
            {
                var m = Edge(I(glows.Length)); foreach (var (rr, y0, y1) in tiered ? new[] { (r, first + .6f, breakY), (upper, breakY + .4f, top + .9f) } : new[] { (r, first + .6f, top + .9f) }) foreach (var x in new[] { rr.xMin - .3f, rr.xMax + .3f }) foreach (var z in new[] { rr.yMin - .3f, rr.yMax + .3f }) s.Box(m, new(x - .11f, y0, z - .11f), new(x + .11f, y1, z + .11f), .25f);
                if (!bare && h > 26) { var w = In(crown, .5f); var up = F(.10f, .2f) * h; var tall = I(4); float Y(float x, float z) => top + .4f + up * (tall switch { 0 => x, 1 => 1 - x, 2 => z, _ => 1 - z }); Vector3 C(int a, int b, bool hi) => new(a == 0 ? w.xMin : w.xMax, hi ? Y(a, b) : top, b == 0 ? w.yMin : w.yMax); Vector2 V(Vector3 p, bool alongX) => new(ou + (alongX ? p.x : p.z) * Bay, ov + (p.y - first) * Bay); void W(int a, int b, int c, int e, bool ax) { Vector3 p0 = C(a, b, false), p1 = C(a, b, true), p2 = C(c, e, true), p3 = C(c, e, false); s.Quad(wall, p0, p1, p2, p3, V(p0, ax), V(p1, ax), V(p2, ax), V(p3, ax), tint, tint, tint, tint); } W(0, 0, 1, 0, true); W(1, 0, 1, 1, false); W(1, 1, 0, 1, true); W(0, 1, 0, 0, false); s.Quad(dark, C(0, 0, true), C(0, 1, true), C(1, 1, true), C(1, 0, true)); }
            }
            var roofed = bare || style == 4 && h > 26 || style == 0 && h > 34 && Mathf.Min(crown.width, crown.height) > 9 || style == 1 && !tiered && h < 40; if (!roofed && dice == 0) Rooftop(crown, top + .02f, h, front, q);
            // Signs: painted ones that climb the corner by the street, and boards on the lower roofs.
            ads ??= Board(); if (I(5) < 2) { var side = front; var len = Face(r, side).len; var tall = Mathf.Min(breakY - first - 4, F(7, 11)); if (tall > 5 && len > 9) { var wide = tall / 8; var (a, d, o, _) = Face(r, side); var at = I(2) == 0 ? 1.0f : len - 1.0f; var y0 = first + 2.2f; var col = I(16); float u0 = .5f + col % 8 / 16f, v0 = col < 8 ? .5f : 0; Vector3 P(float n, float y, float t) { var p = a + d * (at + t) + o * (.45f + n); return new(p.x, y, p.y); } Vector2 U(float x, float y) => new(u0 + x / 16f, v0 + y / 2); const float half = .16f;
                s.Quad(ads, P(0, y0, -half), P(0, y0 + tall, -half), P(wide, y0 + tall, -half), P(wide, y0, -half), U(0, 0), U(0, 1), U(1, 1), U(1, 0)); s.Quad(ads, P(wide, y0, half), P(wide, y0 + tall, half), P(0, y0 + tall, half), P(0, y0, half), U(0, 0), U(0, 1), U(1, 1), U(1, 0)); s.Quad(pole, P(wide, y0, -half), P(wide, y0 + tall, -half), P(wide, y0 + tall, half), P(wide, y0, half)); s.Quad(pole, P(0, y0 + tall, -half), P(0, y0 + tall, half), P(wide, y0 + tall, half), P(wide, y0 + tall, -half)); On_(s, r, side, at - .05f, at + .05f, .5f, y0 + tall * .15f, y0 + tall * .15f + .1f, pole, Color.white); On_(s, r, side, at - .05f, at + .05f, .5f, y0 + tall * .85f, y0 + tall * .85f + .1f, pole, Color.white); } }
            if (!bare && !tiered && h < 42 && style != 1 && I(3) == 0) { var side = front; var (a, d, o, len) = Face(r, side); var wide = Mathf.Min(len - 2, F(10, 14)); var tall = wide / 2; var mid = a + d * len / 2 - o * 1.2f; var n = I(4); Vector2 U(float x, float y) => new(x * .5f, n / 4f + y / 4f); Vector3 P(float x, float y, float e) { var p = mid + d * x + o * e; return new(p.x, y, p.y); } var y0 = top + 2.2f; s.Quad(ads, P(-wide / 2, y0, .1f), P(-wide / 2, y0 + tall, .1f), P(wide / 2, y0 + tall, .1f), P(wide / 2, y0, .1f), U(0, 0), U(0, 1), U(1, 1), U(1, 0)); s.Quad(pole, P(wide / 2, y0, 0), P(wide / 2, y0 + tall, 0), P(-wide / 2, y0 + tall, 0), P(-wide / 2, y0, 0)); for (var k = 0; k < 4; k++) { var p = mid + d * (-wide / 2 + .6f + k * (wide - 1.2f) / 3) - o * .15f; s.Box(pole, new(p.x - .09f, top, p.y - .09f), new(p.x + .09f, y0 + tall, p.y + .09f), .25f, false); } }
            return (style, roofed);
        }
        static Color Mul(Color c, float k) => new(c.r * k, c.g * k, c.b * k, 1);
        /// A steep tiled roof sitting on the cornice, flat on top.
        void Tiles(Sheet s, Rect r, float y, float up, Color tone)
        {
            var tile = Art.Surface("rooftile", new Color(.62f, .60f, .60f), .35f, .25f, 1, .4f); var k = up * .62f; Vector3 L(int a, int b) => new(a == 0 ? r.xMin : r.xMax, y + .1f, b == 0 ? r.yMin : r.yMax); Vector3 H(int a, int b) => new(a == 0 ? r.xMin + k : r.xMax - k, y + up, b == 0 ? r.yMin + k : r.yMax - k); if (r.width < k * 2 + 2 || r.height < k * 2 + 2) return;
            void W(int a, int b, int c, int d, float len) => s.Quad(tile, L(a, b), H(a, b), H(c, d), L(c, d), new(0, 0), new(k, up), new(len - k, up), new(len, 0)); W(0, 0, 1, 0, r.width); W(1, 0, 1, 1, r.height); W(1, 1, 0, 1, r.width); W(0, 1, 0, 0, r.height); s.Quad(roof, H(0, 0), H(0, 1), H(1, 1), H(1, 0));
            // Dormers in the slope, one over every other window.
            for (var side = 0; side < 2; side++) for (var x = r.xMin + 3.5f; x < r.xMax - 3; x += 7) { float z = side == 0 ? r.yMin + .5f : r.yMax - .5f, n = side == 0 ? 1 : -1; s.Box(trim, new(x - .75f, y + .3f, Mathf.Min(z, z + n * 1.8f)), new(x + .75f, y + 2.0f, Mathf.Max(z, z + n * 1.8f)), .25f, true, tone); s.Box(roof, new(x - .95f, y + 2.0f, Mathf.Min(z - n * .2f, z + n * 2)), new(x + .95f, y + 2.18f, Mathf.Max(z - n * .2f, z + n * 2)), .25f, true, Color.white); var f = z - n * .02f; if (side == 0) s.Quad(dark, new(x - .5f, y + .55f, f), new(x - .5f, y + 1.8f, f), new(x + .5f, y + 1.8f, f), new(x + .5f, y + .55f, f)); else s.Quad(dark, new(x + .5f, y + .55f, f), new(x + .5f, y + 1.8f, f), new(x - .5f, y + 1.8f, f), new(x - .5f, y + .55f, f)); }
        }
        Material Board() { var m = Art.Front("ads", .3f); m.SetFloat("_Macro", 0); m.SetFloat("_Smooth", .35f); return m; }
        void Signs(float n) { foreach (var e in edges) { var c = e.GetColor("_Color"); e.SetColor("_Emit", new Color(c.r, c.g, c.b, -Mathf.Lerp(.5f, 5, n))); } if (ads) ads.SetColor("_Emit", new Color(1, 1, 1, Mathf.Lerp(.25f, 1.7f, n))); }
    }
}
