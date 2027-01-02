using System.Collections.Generic; using UnityEngine;
namespace PMW
{
    /// The buildings you steer by: a gothic cathedral in the old quarter and a brick railway viaduct striding over the harbour streets.
    /// Each looks for ground that is free of roads, houses and water, so nothing already in the city gives way to it.
    public partial class Island
    {
        Material ashlar, lead, clinker; Material[] panes;
        void Landmarks()
        {
            ashlar = Art.Surface("plaster", new Color(1.25f, 1.17f, 1.02f), .5f, .12f, 1.5f, .35f); lead = Art.Surface("rooftile", new Color(.34f, .40f, .44f), 1.1f, .25f, 1.2f); clinker = Art.Surface("brick", new Color(1.55f, 1.15f, .95f), .5f, .12f, 1.5f, .4f); panes = new Material[5]; var hues = new[] { new Color(.75f, .06f, .09f), new(.07f, .20f, .80f), new(.95f, .60f, .08f), new(.10f, .55f, .30f), new(.48f, .10f, .62f) }; for (var k = 0; k < 5; k++) panes[k] = Art.Plain("stained " + k, hues[k], .8f, 0, .55f);
            if (Plot_(Quarter.Old, 17, 42, out var at, out var ahead)) { var s = new Sheet(); Cathedral(s); s.Place(0, at, new Vector3(ahead.z, 0, -ahead.x), ahead); Stand(s, "Cathedral", at, ahead, new(0, 9, -6), new(30, 30, 66)); Debug.Log($"[pmw] cathedral at {at}"); } else Debug.Log("[pmw] no room for the cathedral");
            Viaduct();
        }
        void Stand(Sheet s, string name, Vector3 at, Vector3 ahead, Vector3 mid, Vector3 size) { var g = s.Build(name, transform); Reach.Add(g, 1800, 4200); var b = new GameObject(name + " solid"); b.transform.SetParent(transform, false); b.transform.SetPositionAndRotation(at, Quaternion.LookRotation(ahead)); var c = b.AddComponent<BoxCollider>(); c.center = mid; c.size = size; }
        bool Empty(float x, float z, float pad, float road) => Clear(x, z) > road && !Inside(x, z, pad) && !Yard_(x, z, pad) && Height(x, z) > 1.5f && Out(x, z) > 70;
        /// Level ground of a size in a quarter, facing the nearest street.
        bool Plot_(Quarter what, float hw, float hd, out Vector3 at, out Vector3 ahead)
        {
            at = ahead = default; var best = 1e9f; for (var k = 0; k < houses.Length / 10; k += 2)
            {
                var o = k * 10; var h = new Vector3(houses[o], 0, houses[o + 1]); if (At_(h) != what) continue; for (var q = 0; q < 8; q++) for (var d = 30f; d < 110; d += 20)
                {
                    var w = Quaternion.Euler(0, q * 45, 0) * Vector3.forward; var c = h + w * d; if (!Empty(c.x, c.z, 4, 20)) continue; var n = Nearest(c); var f = P[n] - c; f.y = 0; var far = f.magnitude; if (far < hd + 5 || far > 115) continue; f /= far; var r = new Vector3(f.z, 0, -f.x); float lo = 1e9f, hi = -1e9f; var ok = true; for (var a = -1f; a <= 1.01f && ok; a += .5f) for (var b = -1f; b <= 1.01f; b += .2f) { var p = c + r * (a * hw) + f * (b * hd); if (!Empty(p.x, p.z, 3, 7.5f)) { ok = false; break; } var y = Height(p.x, p.z); lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); } if (!ok || hi - lo > 7) continue;
                    var score = (hi - lo) * 12 + far; foreach (var t in Round(c, 1)) foreach (var j in t.trees) if (Flat(Tree(j), c) < hd) score += 9; if (score < best) { best = score; at = new Vector3(c.x, hi, c.z); ahead = f; }
                }
            }
            return best < 1e9f;
        }
        /// Something round laid out as a pointed arch: the outline from the left foot up over the point to the right foot.
        static List<Vector2> Ogive(float w, float foot, float spring, float top) { var l = new List<Vector2> { new(-w, foot), new(-w, spring) }; const int n = 6; for (var k = 1; k <= n; k++) { var t = k / (float)n; l.Add(new(-w * Mathf.Cos(t * Mathf.PI / 2) * (1 - .0f * t), Mathf.Lerp(spring, top, Mathf.Sin(t * Mathf.PI / 2) * .62f + t * t * .38f))); } for (var k = n - 1; k >= 1; k--) l.Add(new(-l[k + 1].x, l[k + 1].y)); l.Add(new(w, spring)); l.Add(new(w, foot)); return l; }
        /// A window of coloured glass in a stone frame, on a wall whose outward direction is `o`.
        void Light_(Sheet s, Vector3 p, Vector3 o, float w, float tall, int seed)
        {
            var x = Vector3.Cross(Vector3.up, o).normalized; Vector3 At(Vector2 q, float deep) => p - x * q.x + Vector3.up * q.y + o * deep; var inner = Ogive(w, 0, tall * .62f, tall); var outer = Ogive(w + .34f, -.3f, tall * .62f, tall + .5f);
            for (var k = 0; k + 1 < inner.Count; k++) { Vector3 a = At(inner[k], .12f), b = At(inner[k + 1], .12f), c = At(outer[k + 1], .30f), d = At(outer[k], .30f); s.Quad(ashlar, d, c, b, a); var m = panes[(seed + k * 2) % 5]; var mid = At(new(0, tall * .42f), .12f); int i = s.Vertex(mid, o, new(.5f, .5f)), j = s.Vertex(a, o, new(0, 0)), e = s.Vertex(b, o, new(1, 1)); s.Out(m, i, j, e); }
            for (var k = -1; k <= 1; k++) { var h = k == 0 ? tall * .93f : tall * .74f; var c = At(new(k * w * .36f, 0), .14f); Vector3 u = Vector3.up * h, r = x * .07f; s.Quad(ashlar, c + r, c + r + u, c - r + u, c - r); } foreach (var h in new[] { .24f, .48f }) { Vector3 a = At(new(-w, tall * h), .15f), b = At(new(w, tall * h), .15f), u = Vector3.up * .10f; s.Quad(ashlar, a, a + u, b + u, b); }
        }
        void Spire(Sheet s, Material m, Vector3 p, float r, float tall, int n = 8) { for (var k = 0; k < n; k++) { float a = (k + .5f) * Mathf.PI * 2 / n, b = (k + 1.5f) * Mathf.PI * 2 / n; Vector3 x = p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r, y = p + new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * r, top = p + Vector3.up * tall; var o = (x + y) / 2 - p + Vector3.up * r * r / tall; o.Normalize(); int i = s.Vertex(x, o, new(0, 0)), j = s.Vertex(y, o, new(r * .8f, 0)), e = s.Vertex(top, o, new(r * .4f, tall * .35f)); s.Out(m, i, j, e); } }
        void Pinnacle(Sheet s, Vector3 p, float r, float tall) { s.Box(ashlar, p - new Vector3(r, .4f, r), p + new Vector3(r, tall * .42f, r), .5f); Spire(s, ashlar, p + Vector3.up * tall * .42f, r * 1.35f, tall * .58f, 4); }
        /// Drawn about the middle of its floor, its front towards +z.
        void Cathedral(Sheet s)
        {
            void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => s.Box(m, new(x0, y0, z0), new(x1, y1, z1), .5f); const float nave = 6.5f, aisle = 12, back = -32, front = 20, wall = 19, low = 9;
            B(city.kerb, -16, 16, -8, .25f, -38, 34); B(ashlar, -14.5f, 14.5f, .2f, .55f, -36, 31); B(ashlar, -nave, nave, 0, wall, back, front); B(ashlar, -aisle, aisle, 0, low, back + 2, front);
            void Ridge(Material m, float w, float y, float up, float z0, float z1) { Vector3 a = new(-w, y, z0), b = new(-w, y, z1), c = new(w, y, z1), d = new(w, y, z0), e = new(0, y + up, z0), f = new(0, y + up, z1); var l = Mathf.Sqrt(w * w + up * up); s.Quad(m, b, f, e, a, new(z1, 0), new(z1, l), new(z0, l), new(z0, 0)); s.Quad(m, d, e, f, c, new(z0, 0), new(z0, l), new(z1, l), new(z1, 0)); int i = s.Vertex(a, Vector3.back, new(0, 0)), j = s.Vertex(d, Vector3.back, new(w, 0)), k = s.Vertex(e, Vector3.back, new(w / 2, up)); s.Out(ashlar, i, j, k); i = s.Vertex(b, Vector3.forward, new(0, 0)); j = s.Vertex(c, Vector3.forward, new(w, 0)); k = s.Vertex(f, Vector3.forward, new(w / 2, up)); s.Out(ashlar, i, j, k); }
            Ridge(lead, nave + .5f, wall, 10, back, front); foreach (var q in new[] { -1, 1 }) { Vector3 a = new(q * (aisle + .5f), low, back + 2), b = new(q * (aisle + .5f), low, front), c = new(q * nave, low + 3.6f, front), d = new(q * nave, low + 3.6f, back + 2); if (q > 0) s.Quad(lead, a, d, c, b); else s.Quad(lead, b, c, d, a); }
            // the arms of the cross
            B(ashlar, -17, 17, 0, wall, -15, -4); { Vector3 L(float x, float y, float z) => new(x, y, z); foreach (var q in new[] { -1, 1 }) { Vector3 a = L(q * 17.3f, wall, -15.5f), b = L(q * 17.3f, wall, -3.5f), e = L(q * 17.3f, wall + 10, -9.5f), f = L(0, wall + 10, -9.5f), g = L(0, wall, -15.5f), h = L(0, wall, -3.5f); if (q > 0) { s.Quad(lead, a, g, f, e); s.Quad(lead, h, b, e, f); } else { s.Quad(lead, g, a, e, f); s.Quad(lead, b, h, f, e); } var o = Vector3.right * q; int i = s.Vertex(a, o, new(0, 0)), j = s.Vertex(b, o, new(6, 0)), k = s.Vertex(e, o, new(3, 5)); s.Out(ashlar, i, j, k); Light_(s, L(q * 17, 4, -9.5f), o, 2.9f, 13, 3); foreach (var z in new[] { -15, -4 }) Pinnacle(s, L(q * 16.6f, wall, z), .7f, 8); } }
            // bays: a tall light above, a smaller one below, a buttress flying between them
            for (var k = 0; k < 9; k++)
            {
                var z = back + 4.6f + k * 5.6f; if (z > -17 && z < -2 || z > 15) continue; foreach (var q in new[] { -1, 1 })
                {
                    var o = Vector3.right * q; Light_(s, new(q * nave, low + 4.4f, z), o, 1.35f, 5.2f, k); Light_(s, new(q * aisle, 2, z), o, 1.3f, 5.4f, k + 2); var e = z + 2.8f; B(ashlar, q > 0 ? aisle : -aisle - 2.2f, q > 0 ? aisle + 2.2f : -aisle, -2, 12.5f, e - .6f, e + .6f); Pinnacle(s, new(q * (aisle + 1.1f), 12.5f, e), .75f, 6);
                    for (var n = 0; n < 6; n++) { float t0 = n / 6f, t1 = (n + 1) / 6f; Vector3 C(float t, float d) => new(q * Mathf.Lerp(aisle + .6f, nave, t), Mathf.Lerp(10.6f, 17, Mathf.Sin(t * 1.5708f)) + d, 0); Vector3 a = C(t0, 0), b = C(t1, 0), c = C(t1, .95f), d = C(t0, .95f); Vector3 f = Vector3.forward * .38f, m = Vector3.forward * e; void F(Vector3 i, Vector3 j, Vector3 g, Vector3 h, Vector3 no) { int i0 = s.Vertex(i + m, no, new(i.x, i.y)), i1 = s.Vertex(j + m, no, new(j.x, j.y)), i2 = s.Vertex(g + m, no, new(g.x, g.y)), i3 = s.Vertex(h + m, no, new(h.x, h.y)); s.Out(ashlar, i0, i1, i2); s.Out(ashlar, i0, i2, i3); } F(a + f, b + f, c + f, d + f, Vector3.forward); F(a - f, b - f, c - f, d - f, Vector3.back); F(d - f, c - f, c + f, d + f, Vector3.up); F(a - f, b - f, b + f, a + f, Vector3.down); }
                }
            }
            // the round east end
            for (var k = 0; k < 7; k++) { float a = Mathf.PI + k * Mathf.PI / 7, b = a + Mathf.PI / 7; Vector3 x = new(Mathf.Cos(a) * nave, 0, back + Mathf.Sin(a) * nave), y = new(Mathf.Cos(b) * nave, 0, back + Mathf.Sin(b) * nave), u = Vector3.up * wall, mid = (x + y) / 2; var o = (mid - new Vector3(0, 0, back)).normalized; int i0 = s.Vertex(x, o, new(0, 0)), i1 = s.Vertex(x + u, o, new(0, 9)), i2 = s.Vertex(y + u, o, new(1.5f, 9)), i3 = s.Vertex(y, o, new(1.5f, 0)); s.Out(ashlar, i0, i1, i2); s.Out(ashlar, i0, i2, i3); var top = new Vector3(0, wall + 10, back); int j0 = s.Vertex(x + u, o + Vector3.up * .6f, new(0, 0)), j1 = s.Vertex(y + u, o + Vector3.up * .6f, new(3, 0)), j2 = s.Vertex(top, o + Vector3.up * .6f, new(1.5f, 6)); s.Out(lead, j0, j1, j2); Light_(s, mid + Vector3.up * 5, o, 1.0f, 11, k); }
            // two towers, a door and a rose between them
            foreach (var q in new[] { -1, 1 })
            {
                float x0 = q > 0 ? 5 : -14, x1 = x0 + 9; var c = new Vector3(q * 9.5f, 0, 24.5f); B(ashlar, x0, x1, 0, 36, 20, 29); foreach (var h in new[] { 11f, 21.5f, 36f }) B(city.trim, x0 - .35f, x1 + .35f, h - .35f, h + .35f, 19.65f, 29.35f); foreach (var x in new[] { x0, x1 }) foreach (var z in new[] { 20f, 29f }) { B(ashlar, x - .8f, x + .8f, 0, 33, z - .8f, z + .8f); Pinnacle(s, new(x, 36, z), .95f, 8); }
                Light_(s, new(c.x, 24, 29), Vector3.forward, 1.9f, 9.5f, 1); Light_(s, new(c.x, 13.2f, 29), Vector3.forward, 1.6f, 6.6f, 4); Light_(s, new(q > 0 ? x1 : x0, 24, 24.5f), Vector3.right * q, 1.9f, 9.5f, 2); Light_(s, new(q > 0 ? x0 : x1, 24, 24.5f), Vector3.left * q, 1.9f, 9.5f, 2); Light_(s, new(c.x, 24, 20), Vector3.back, 1.9f, 9.5f, 0); Spire(s, lead, c + Vector3.up * 36, 4.6f, 30); s.Box(city.pole, c + new Vector3(-.1f, 65, -.1f), c + new Vector3(.1f, 70, .1f)); s.Box(city.pole, c + new Vector3(-.9f, 68, -.1f), c + new Vector3(.9f, 68.2f, .1f));
            }
            B(ashlar, -5, 5, 0, 24, 20, 27.6f); Ridge(ashlar, 5.2f, 24, 5.5f, 22, 27.6f); for (var n = 0; n < 4; n++) { var a = Ogive(3.3f - n * .45f, 0, 4.6f - n * .2f, 9 - n * .55f); var b = Ogive(3.3f - (n + 1) * .45f, 0, 4.6f - (n + 1) * .2f, 9 - (n + 1) * .55f); var z0 = 28.5f - n * .22f; for (var k = 0; k + 1 < a.Count; k++) { Vector3 V(Vector2 p, float z) => new(-p.x, p.y + .5f, z); Vector3 i = V(a[k], z0), j = V(a[k + 1], z0), g = V(b[k + 1], z0 - .22f), h = V(b[k], z0 - .22f); s.Quad(n % 2 == 0 ? city.trim : ashlar, i, j, g, h); } } { var d = Ogive(1.5f, 0, 3.8f, 6.8f); for (var k = 0; k + 1 < d.Count; k++) { int i = s.Vertex(new(0, 3, 27.72f), Vector3.forward, new(.5f, .5f)), j = s.Vertex(new(-d[k].x, d[k].y + .5f, 27.72f), Vector3.forward, new(d[k].x, d[k].y)), e = s.Vertex(new(-d[k + 1].x, d[k + 1].y + .5f, 27.72f), Vector3.forward, new(d[k + 1].x, d[k + 1].y)); s.Out(plank, i, j, e); } }
            { var c = new Vector3(0, 16.5f, 27.75f); const int n = 16; for (var k = 0; k < n; k++) { float a = k * Mathf.PI * 2 / n, b = (k + 1) * Mathf.PI * 2 / n, m = (a + b) / 2; Vector3 D(float t, float r, float z = 0) => c + new Vector3(Mathf.Cos(t) * r, Mathf.Sin(t) * r, z); void T(Material w, Vector3 x, Vector3 y, Vector3 z) { int i = s.Vertex(x, Vector3.forward, new(0, 0)), j = s.Vertex(y, Vector3.forward, new(1, 0)), e = s.Vertex(z, Vector3.forward, new(0, 1)); s.Out(w, i, j, e); } T(panes[k % 2 == 0 ? 0 : 2], c, D(a, 1.5f), D(b, 1.5f)); T(panes[1 + k % 3], D(a, 1.5f), D(a, 3.7f), D(b, 3.7f)); T(panes[1 + k % 3], D(a, 1.5f), D(b, 3.7f), D(b, 1.5f)); var side = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0) * .08f; s.Quad(ashlar, D(a, .5f, .06f) - side, D(a, 3.8f, .06f) - side, D(a, 3.8f, .06f) + side, D(a, .5f, .06f) + side); s.Quad(ashlar, D(a, .5f, .06f) + side, D(a, 3.8f, .06f) + side, D(a, 3.8f, .06f) - side, D(a, .5f, .06f) - side); T(city.trim, D(a, 3.7f, .1f), D(a, 4.3f, .25f), D(b, 4.3f, .25f)); T(city.trim, D(a, 3.7f, .1f), D(b, 4.3f, .25f), D(b, 3.7f, .1f)); } }
            Drum(s, ashlar, new(0, wall + 8, -9.5f), 1.9f, 6); Spire(s, lead, new(0, wall + 14, -9.5f), 2.3f, 19); for (var n = 0; n < 5; n++) B(city.kerb, -8 + n * .4f, 8 - n * .4f, 0, .12f + n * .12f, 29, 33.5f - n * .5f);
        }
        /// Brick arches in a straight line, high enough for the streets to pass beneath, with a train standing on top.
        void Viaduct()
        {
            const float span = 17; const int most = 15; Vector3 best = default, go = default; var score = 0f; var many = 0; for (var k = 0; k < houses.Length / 10; k += 3)
            {
                var o = k * 10; var h = new Vector3(houses[o], 0, houses[o + 1]); if (At_(h) != Quarter.Docks) continue; for (var q = 0; q < 24; q++)
                {
                    var f = Quaternion.Euler(0, q * 15, 0) * Vector3.forward; var r = new Vector3(f.z, 0, -f.x); var at = h + r * 24; int n = 0, over = 0; for (; n < most; n++) { var p = at + f * (n * span); if (!Empty(p.x, p.z, 4.2f, 2.6f)) break; if (n > 0) { var ok = true; var road = false; for (var t = 1; t < 8; t++) { var m = p - f * (span * t / 8); if (Inside(m.x, m.z, 4.6f) || Yard_(m.x, m.z, 3)) { ok = false; break; } if (Clear(m.x, m.z) < 0) road = true; } if (!ok) break; if (road) over++; } } var v = n + over * 2.5f; if (n >= 6 && over > 0 && v > score) { score = v; best = at; go = f; many = n; }
                }
            }
            if (many == 0) { Debug.Log("[pmw] no room for the viaduct"); return; } var s = new Sheet(); var side = new Vector3(go.z, 0, -go.x); var hi = -1e9f; for (var n = 0; n < many; n++) for (var t = 0; t < 4; t++) { var p = best + go * (span * (n + t / 4f)); hi = Mathf.Max(hi, Height(p.x, p.z)); } var deck = hi + 14.5f; const float half = 3.6f, leg = 1.9f; var hold = new GameObject("Viaduct solid").transform; hold.SetParent(transform, false); void Hard(Vector3 c, float y0, float y1, float a, float b) { var g = new GameObject("pier"); g.transform.SetParent(hold, false); g.transform.SetPositionAndRotation(new(c.x, (y0 + y1) / 2, c.z), Quaternion.LookRotation(go)); g.AddComponent<BoxCollider>().size = new(a * 2, y1 - y0, b * 2); }
            Vector3 At(float along, float y, float across) { var p = best + go * along + side * across; return new(p.x, y, p.z); }
            for (var n = 0; n < many; n++)
            {
                var c = At(n * span, 0, 0); var y = Height(c.x, c.z); var ends = n == 0 || n == many - 1; Block(s, clinker, c, go, half, ends ? leg + 1.6f : leg, y - 2, deck - 1.2f, .5f); Block(s, city.trim, c, go, half + .25f, (ends ? leg + 1.6f : leg) + .25f, y - 1, y + 1.1f, .5f); Hard(c, y - 1, deck, half, ends ? leg + 1.6f : leg); if (n + 1 == many) break;
                const int cuts = 12; var rad = span / 2 - leg; var spring = deck - 1.6f - rad; var mid = (n + .5f) * span; for (var k = 0; k < cuts; k++)
                {
                    float a = Mathf.PI * k / cuts, b = Mathf.PI * (k + 1) / cuts; float xa = mid - Mathf.Cos(a) * rad, xb = mid - Mathf.Cos(b) * rad, ya = spring + Mathf.Sin(a) * rad, yb = spring + Mathf.Sin(b) * rad; foreach (var q in new[] { -1, 1 }) { void F(Material m, float u0, float v0, float u1, float v1, float u2, float v2, float u3, float v3, float w) { var no = side * q; int i0 = s.Vertex(At(u0, v0, q * w), no, new(u0 * .5f, v0 * .5f)), i1 = s.Vertex(At(u1, v1, q * w), no, new(u1 * .5f, v1 * .5f)), i2 = s.Vertex(At(u2, v2, q * w), no, new(u2 * .5f, v2 * .5f)), i3 = s.Vertex(At(u3, v3, q * w), no, new(u3 * .5f, v3 * .5f)); s.Out(m, i0, i1, i2); s.Out(m, i0, i2, i3); } F(clinker, xa, ya, xa, deck, xb, deck, xb, yb, half); float ra = rad + .75f; F(city.trim, xa, ya, mid - Mathf.Cos(a) * ra, spring + Mathf.Sin(a) * ra, mid - Mathf.Cos(b) * ra, spring + Mathf.Sin(b) * ra, xb, yb, half + .09f); }
                    var inn = (At(mid, spring, 0) - At((xa + xb) / 2, (ya + yb) / 2, 0)).normalized; int j0 = s.Vertex(At(xa, ya, -half), inn, new(0, a * 4)), j1 = s.Vertex(At(xa, ya, half), inn, new(3.6f, a * 4)), j2 = s.Vertex(At(xb, yb, half), inn, new(3.6f, b * 4)), j3 = s.Vertex(At(xb, yb, -half), inn, new(0, b * 4)); s.Out(clinker, j0, j1, j2); s.Out(clinker, j0, j2, j3);
                }
            }
            var len = (many - 1) * span; var centre = At(len / 2, 0, 0); Block(s, city.trim, centre, go, half + .35f, len / 2 + leg + 1.9f, deck - .25f, deck + .2f, .5f); foreach (var q in new[] { -1, 1 }) { Block(s, clinker, centre + side * q * (half - .1f), go, .2f, len / 2 + leg + 1.6f, deck + .2f, deck + 1.15f, .5f); Block(s, city.trim, centre + side * q * (half - .1f), go, .28f, len / 2 + leg + 1.7f, deck + 1.15f, deck + 1.3f, .5f); Block(s, iron, centre + side * q * .72f, go, .05f, len / 2 + leg, deck + .2f, deck + .36f); }
            // three carriages waiting for a signal
            var red_ = Art.Plain("train red", new Color(.62f, .07f, .08f), .75f); var win = Art.Plain("train glass", new Color(.95f, .80f, .50f), .9f, 0, .5f); for (var n = 0; n < 3; n++) { var c = At(len * .5f + (n - 1) * 17.6f, 0, 0); Block(s, iron, c, go, 1.2f, 7.8f, deck + .35f, deck + .95f); Block(s, red_, c, go, 1.42f, 8.4f, deck + .95f, deck + 2.1f); Block(s, win, c, go, 1.38f, 8.3f, deck + 2.1f, deck + 3.1f); Block(s, white, c, go, 1.42f, 8.4f, deck + 3.1f, deck + 3.55f); for (var k = -4; k <= 4; k++) Block(s, red_, c + go * (k * 2.05f), go, 1.43f, .16f, deck + 2.1f, deck + 3.1f); Block(s, iron, c, go, 1.1f, 7.6f, deck + 3.55f, deck + 3.8f); }
            Reach.Add(s.Build("Viaduct", transform), 1500, 3200); Debug.Log($"[pmw] viaduct of {many - 1} arches from {best} heading {Mathf.Atan2(go.x, go.z) * Mathf.Rad2Deg:0}");
        }
    }
}
