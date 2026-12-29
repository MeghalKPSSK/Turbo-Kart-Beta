using System; using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.UI;
namespace PMW
{
    /// The garage page: pick a ride, then go round it part by part. The camera walks to whatever you are changing.
    public partial class Menu
    {
        RectTransform side, tray, shop, shut; Text shutName; Text machine, kind, title, rep; readonly Image[][] stats = new Image[4][]; readonly Text[] groups = new Text[Garage.Groups.Length]; readonly List<Button> temp = new(); int group, slot; bool typing; string typed = ""; float yaw = 40, pitch = 10, dist = 6.4f, high = .55f, along, wantYaw = 40, wantPitch = 10, wantDist = 6.4f, wantHigh = .55f, wantAlong, touched = -9; public static float Zoom = 42; static Vector2 grab;
        static readonly Vector2 BC = new(.5f, 0);
        void Cars(RectTransform page)
        {
            shut = Ui.Fill(page, "Shut"); shop = Ui.Fill(page, "Shop"); Ui.Pic(shut, "icons/garage", Mid, new(0, 190), new(190, 190)); Ui.Strip(shut, "pink", "DRIVE TO A GARAGE", Ui.Marker, 72, Ui.Ink, Mid, new(0, 30), -2); Ui.Say(shut, "Parts, paint and power are fitted in the workshop. Look for the yellow glow.", Ui.Typed, 28, Ui.Paper, Mid, new(0, -60)); Label(shut, "yellow", "SHOW ME THE NEAREST GARAGE", 38, Mid, new(0, -150), 1, 0, 1, () => Point("garage")); Label(shut, "black", "NEAREST SAFE HOUSE: SWAP RIDES", 28, Mid, new(0, -230), -1, 0, 1, () => Point("safe")); page = shop;
            for (var i = 0; i < Garage.Groups.Length; i++) { var k = i; groups[i] = Label(page, "black", Garage.Groups[i], 32, TL, new(140, -190 - i * 74), i % 2 == 0 ? -1 : 1, 196, 1, () => Group(k)); } side = Ui.Box(page, "Side", TL, new(0, 0), new(10, 10)); tray = Ui.Box(page, "Tray", BC, new(0, 0), new(10, 10));
            machine = Ui.Strip(page, "pink", "-", Ui.Marker, 52, Ui.Ink, BR, new(-60, 330), -2, 0, new(1, .5f)); kind = Ui.Strip(page, "tape", "-", Ui.Typed, 24, Ui.Ink, BR, new(-90, 272), 1, 0, new(1, .5f)); Ui.Pic(page, "panel", BR, new(-262, 138), new(460, 212), null, 34, -.5f); var names = new[] { "SPEED", "PUSH", "GRIP", "TOUGH" };
            for (var i = 0; i < 4; i++) { Ui.Say(page, names[i], Ui.Anton, 22, Ui.Paper, BR, new(-462, 204 - i * 42), TextAnchor.MiddleLeft); stats[i] = new Image[12]; for (var n = 0; n < 12; n++) stats[i][n] = Ui.Pic(page, "bar", BR, new(-366 + n * 25, 204 - i * 42), new(30, 26)); }
            title = Ui.Strip(page, "yellow", "-", Ui.Anton, 34, Ui.Ink, BC, new(0, 232), -1); rep = Ui.Strip(page, "black", "REP 0", Ui.Anton, 28, Ui.Acid, TR, new(-120, -130), 1.5f); Ui.Say(page, "ARROWS  choose     DRAG  look round     SCROLL  closer     R  rev", Ui.Typed, 19, new(1, 1, 1, .62f), BC, new(0, 26));
        }
        static string Id => Game.I.player.spec.id; bool Fits(Garage.Slot s) => (Game.I.player.spec.bike ? s.bike : s.car) && (s.colour || s.level || s.text || Garage.Choices(s, Id).Count > 1); List<Garage.Slot> Here => Garage.Slots.Where(s => s.group == Garage.Groups[group] && Fits(s)).ToList();
        static bool Offers(int g) => Spots.Visiting switch { "garage" => true, "safe" => g == 0 || Garage.Groups[g] == "YOU", _ => g == 0 };
        void Point(string what) { Hide(); Spots.Lead(what); }
        void Open_() { var here = Spots.Visiting != ""; shop.gameObject.SetActive(here); shut.gameObject.SetActive(!here); if (!here) return; var y = 0; for (var i = 0; i < groups.Length; i++) { var r = (RectTransform)groups[i].transform.parent; r.gameObject.SetActive(Offers(i)); if (Offers(i)) r.anchoredPosition = new(140, -190 - y++ * 74); } Group(Spots.Visiting == "garage" ? group == 0 ? 1 : group : 0); }
        void Clear() { foreach (var b in temp) { buttons.Remove(b); } temp.Clear(); foreach (Transform t in side) Destroy(t.gameObject); foreach (Transform t in tray) Destroy(t.gameObject); }
        Text Slip(Transform on, string paper, string words, int size, Vector2 anchor, Vector2 at, float turn, float min, Action press, Vector2? pivot = null) { var t = Label(on, paper, words, size, anchor, at, turn, min, 1, press, pivot); temp.Add(buttons[^1]); return t; }
        void Group(int g) { group = g; slot = 0; typing = false; for (var i = 0; i < groups.Length; i++) { groups[i].transform.parent.GetComponent<Image>().sprite = Ui.Art(i == g ? "pink" : "black", 14); groups[i].color = i == g ? Ui.Ink : Ui.Paper; } Draw(); }
        void Draw()
        {
            Clear(); var p = Game.I.player; var s = p.spec; Ui.Refit(machine, s.name.ToUpperInvariant()); Ui.Refit(kind, s.bike ? "motorcycle" : "car"); Ui.Refit(rep, $"REP {Stunts.Rep:N0}"); var v = new[] { s.speed * 2 + s.up[0], s.accel * 2 + s.up[1], s.handling * 2 + s.up[2], s.armor * 2 + s.up[4] }; for (var i = 0; i < 4; i++) for (var n = 0; n < 12; n++) stats[i][n].color = n < v[i] ? i % 2 == 0 ? Ui.Acid : Ui.Pink : new Color(1, 1, 1, .12f);
            if (group == 0)
            {
                int a = 0, b = 0; foreach (var q in Spec.All.Values) { if (Spots.Visiting == "cars" && q.bike || Spots.Visiting == "bikes" && !q.bike) continue; var id = q.id; var on = id == s.id; var t = Slip(side, on ? "yellow" : "black", q.name.ToUpperInvariant(), 21, TL, new(q.bike ? 640 : 390, -190 - (q.bike ? b++ : a++) * 54), 0, 226, () => { var at = Game.I.player.transform; Game.I.Drive(id, at.position, at.rotation); Draw(); }); if (on) t.color = Ui.Ink; }
                Ui.Refit(title, "PICK YOUR RIDE"); Aim(38, 10, 1, .55f, 0); return;
            }
            var l = Here; if (l.Count == 0) { Ui.Refit(title, "NOTHING HERE FOR THIS ONE"); return; } slot = Mathf.Clamp(slot, 0, l.Count - 1); for (var i = 0; i < l.Count; i++) { var k = i; var t = Slip(side, i == slot ? "yellow" : "black", l[i].name, 24, TL, new(390, -190 - i * 58), i % 2 == 0 ? -.6f : .6f, 236, () => { slot = k; typing = false; Draw(); }); if (i == slot) t.color = Ui.Ink; }
            var z = l[slot]; Aim(z.yaw, z.pitch, z.dist, z.high, z.along); Tray(z);
        }
        void Tray(Garage.Slot z)
        {
            var id = Id; if (z.colour)
            {
                var now = Garage.Get(id, z.id); var all = Garage.Paints; Ui.Refit(title, z.name); void Dot(int i, Color c, string key, bool none) { var at = new Vector2((i % 13 - 6) * 62, 164 - i / 13 * 62); var on = key == now; if (on) { var ring = Ui.Pic(tray, "tile", BC, at, new(66, 66), Ui.Paper, 0, 4); } var spot = Ui.Pic(tray, "tile", BC, at, new(on ? 50 : 54, on ? 50 : 54), none ? new Color(.16f, .16f, .18f) : c, 0, i % 2 * 8 - 4); spot.sprite = Ui.Art("bar"); if (none) Ui.Say(spot.transform, "X", Ui.Marker, 26, Ui.Pink, Mid, Vector2.zero); temp.Add(Press(spot.rectTransform, 1, () => Choose(z, key), spot)); }
                Dot(0, Color.black, "", true); for (var i = 0; i < all.Length; i++) Dot(i + 1, all[i], Garage.Key(all[i]), false); return;
            }
            if (z.text) { Ui.Refit(title, z.name); Slip(tray, "paper", typing ? typed + "_" : Garage.Plate(id), 64, BC, new(0, 142), 0, 420, () => { typing = true; typed = ""; Draw(); }).color = Ui.Ink; Ui.Say(tray, typing ? "type up to 8 letters, then ENTER" : "click to write your own", Ui.Typed, 22, Ui.Paper, BC, new(0, 72)); return; }
            if (z.level)
            {
                var own = Garage.Owned(id, z.id); var use = Garage.Level(id, z.id); Ui.Refit(title, $"{z.name}   {Garage.Levels[use].ToUpperInvariant()}"); for (var i = 0; i < 5; i++) { var k = i; var next = i == own + 1; var t = Slip(tray, i == use ? "yellow" : "black", Garage.Levels[i].ToUpperInvariant(), 28, BC, new((i - 2) * 176, 160), i % 2 == 0 ? -1 : 1, 160, () => Upgrade(z, k)); t.color = i == use ? Ui.Ink : i <= own ? Ui.Paper : next ? Ui.Acid : new Color(1, 1, 1, .35f); if (i > own) Ui.Say(tray, $"{Garage.Prices[i]:N0} REP", Ui.Marker, 22, next ? Ui.Acid : new Color(1, 1, 1, .35f), BC, new((i - 2) * 176, 114)); } return;
            }
            var c_ = Garage.Choices(z, id); var cur = Garage.Current(z, id); var at_ = Mathf.Max(0, c_.FindIndex(o => o.key == cur)); Ui.Refit(title, $"{z.name}   {c_[at_].label.ToUpperInvariant()}"); var per = c_.Count > 5 ? (c_.Count + 1) / 2 : c_.Count; for (var i = 0; i < c_.Count; i++) { var o = c_[i]; var row = i / per; var many = Mathf.Min(per, c_.Count - row * per); var t = Slip(tray, i == at_ ? "yellow" : "black", o.label.ToUpperInvariant(), 26, BC, new((i % per - (many - 1) / 2f) * 214, c_.Count > 5 ? 164 - row * 60 : 140), i % 2 == 0 ? -.8f : .8f, 198, () => Choose(z, o.key)); if (i == at_) t.color = Ui.Ink; }
        }
        void Choose(Garage.Slot z, string key)
        {
            Garage.Set(Id, z.id, key); Garage.Fit(Game.I.player); Sound.Play(z.colour || z.group == "PAINT" ? "spray" : z.group == "YOU" ? "paper" : "wrench", .7f, UnityEngine.Random.Range(.93f, 1.07f)); if (z.id == "horn") Sound.Play(Garage.Horn(Id), .5f); if (z.id == "note") revAt = Time.unscaledTime; Draw();
        }
        void Upgrade(Garage.Slot z, int k)
        {
            var own = Garage.Owned(Id, z.id); if (k > own + 1) { Ui.Refit(title, $"{Garage.Levels[own + 1].ToUpperInvariant()} COMES FIRST"); return; } if (k == own + 1) { if (!Stunts.Spend(Garage.Prices[k])) { Sound.Play("lost", .5f); Ui.Refit(title, $"YOU NEED {Garage.Prices[k] - Stunts.Rep:N0} MORE REP"); return; } Garage.Set(Id, z.id + "own", k.ToString()); } Garage.Set(Id, z.id, k.ToString()); Garage.Fit(Game.I.player); Sound.Play("wrench", .8f); if (z.id == "up1") revAt = Time.unscaledTime; Draw();
        }
        float revAt = -9; void Aim(float y, float p, float d, float h, float a) { var s = Game.I.player.spec; wantYaw = y; wantPitch = p; wantDist = d * (s.bike ? 4.3f : 6.3f); wantHigh = h * (s.bike ? .82f : 1); wantAlong = a * (s.bike ? .55f : 1); touched = Time.unscaledTime; }
        void Shop(Mouse mouse, Keyboard k)
        {
            if (typing && k != null)
            {
                foreach (var q in k.allKeys) if (q != null && q.wasPressedThisFrame) { var n = q.displayName; if (n != null && n.Length == 1 && char.IsLetterOrDigit(n[0]) && typed.Length < 8) typed += char.ToUpperInvariant(n[0]); } if (k.spaceKey.wasPressedThisFrame && typed.Length > 0 && typed.Length < 8) typed += " "; if (k.backspaceKey.wasPressedThisFrame && typed.Length > 0) typed = typed[..^1];
                if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) { typing = false; if (typed.Trim() != "") Garage.Set(Id, "plate", typed.Trim()); Garage.Fit(Game.I.player); Sound.Play("stamp", .6f); Draw(); } else if (k.escapeKey.wasPressedThisFrame) { typing = false; since = Time.frameCount; Draw(); } else if (k.anyKey.wasPressedThisFrame) Draw(); return;
            }
            Rev = Mathf.MoveTowards(Rev, k != null && k.rKey.isPressed || Time.unscaledTime - revAt < .55f && Time.unscaledTime - revAt > .12f ? 1 : 0, Time.unscaledDeltaTime * (Rev > .5f ? 2.6f : 3.4f));
            if (k != null && group > 0)
            {
                var l = Here; if (l.Count > 0) { var move = (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame ? 1 : 0) - (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame ? 1 : 0); if (move != 0) { slot = (slot + move + l.Count) % l.Count; Sound.Play("tick", .5f); Draw(); return; }
                    var step = (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame ? 1 : 0) - (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame ? 1 : 0); if (step != 0) { var z = l[slot]; var id = Id; if (z.colour) { var keys = new List<string> { "" }; keys.AddRange(Garage.Paints.Select(Garage.Key)); var i = Mathf.Max(0, keys.IndexOf(Garage.Get(id, z.id))); Choose(z, keys[(i + step + keys.Count) % keys.Count]); } else if (z.level) { var n = Garage.Level(id, z.id) + step; if (n >= 0 && n < 5) Upgrade(z, n); } else if (!z.text) { var c = Garage.Choices(z, id); var i = Mathf.Max(0, c.FindIndex(o => o.key == Garage.Current(z, id))); Choose(z, c[(i + step + c.Count) % c.Count].key); } return; } }
            }
            if (mouse == null) return; var over = false; foreach (var b in buttons) if ((b.page == 1 || b.page < 0) && Over(b, mouse)) over = true; var m = mouse.position.ReadValue(); if (mouse.leftButton.wasPressedThisFrame && !over) { dragging = true; grab = m; } if (dragging) { var d = m - grab; grab = m; wantYaw += d.x * .22f; wantPitch = Mathf.Clamp(wantPitch - d.y * .14f, 1.5f, 50); yaw = Mathf.Lerp(yaw, wantYaw, .5f); touched = Time.unscaledTime + 6; if (!mouse.leftButton.isPressed) dragging = false; } var wheel = mouse.scroll.ReadValue().y; if (Mathf.Abs(wheel) > .01f) wantDist = Mathf.Clamp(wantDist * Mathf.Pow(.92f, Mathf.Clamp(wheel, -3, 3)), Game.I.player.spec.bike ? 1.9f : 2.9f, 7.4f);
        }
        /// The camera while the garage is open. It stays inside the walls.
        public static void Look(Transform cam, Transform car, bool bike)
        {
            var i = I; var dt = Mathf.Min(.05f, Time.unscaledDeltaTime); if (i.group == 0 && Time.unscaledTime - i.touched > 3) i.wantYaw += dt * 9; var k = 1 - Mathf.Exp(-5.5f * dt); i.yaw = Mathf.LerpAngle(i.yaw, i.wantYaw, k); i.pitch = Mathf.Lerp(i.pitch, i.wantPitch, k); i.dist = Mathf.Lerp(i.dist, i.wantDist, k); i.high = Mathf.Lerp(i.high, i.wantHigh, k); i.along = Mathf.Lerp(i.along, i.wantAlong, k);
            var floor = car.position + Vector3.up * .0f; var frame = Quaternion.Euler(0, car.eulerAngles.y, 0); var aim = new Vector3(0, i.high, i.along); var at = aim + Quaternion.Euler(-i.pitch, i.yaw, 0) * new Vector3(0, 0, i.dist); at.x = Mathf.Clamp(at.x, -6.2f, 6.2f); at.z = Mathf.Clamp(at.z, -7.9f, 7.9f); at.y = Mathf.Clamp(at.y, .16f, 3.6f); cam.position = floor + frame * at; cam.rotation = Quaternion.LookRotation(frame * (aim - at)); cam.position -= cam.right * (i.dist * .075f); cam.position -= cam.up * (i.dist * .045f); Zoom = 42;
        }
    }
}
