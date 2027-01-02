using System; using System.Linq; using UnityEngine; using UnityEngine.UI;
namespace PMW
{
    /// The harbour wall: ten names, who is next, what they still want from you, and what has been found out so far.
    public partial class Menu
    {
        RectTransform wall; void Wall(RectTransform page) => wall = Ui.Fill(page, "Wall");
        void DrawWall()
        {
            buttons.RemoveAll(b => b.page == 4); foreach (Transform t in wall) Destroy(t.gameObject); var now = Career.Now; var dim = new Color(1, 1, 1, .34f);
            for (var i = 0; i < 10; i++)
            {
                var r = Career.Ladder[9 - i]; var beaten = 10 - r.no < Career.Down; var on = r == now; var y = -176 - i * 82; var hide = r.no == 1 && Career.Down < 9; var turn = i % 2 == 0 ? -.8f : .8f; var t = Ui.Strip(wall, on ? "pink" : "black", $"{r.no}", Ui.Marker, 40, on ? Ui.Ink : beaten ? dim : Ui.Acid, TL, new(110, y), turn, 84);
                var name = Ui.Strip(wall, on ? "yellow" : "black", hide ? "?????" : r.name, Ui.Anton, 34, on ? Ui.Ink : beaten ? dim : Ui.Paper, TL, new(170, y), turn, 300, new(0, .5f)); Ui.Say(wall, hide ? "nobody has seen him" : Spec.All[r.ride].name, Ui.Typed, 22, beaten ? dim : Ui.Paper, TL, new(500, y), TextAnchor.MiddleLeft); if (beaten) { Ui.Pic(wall, "bar", TL, new(330, y), new(330, 7), Ui.Pink, 0, -2); Ui.Say(wall, "DOWN", Ui.Marker, 24, Ui.Pink, TL, new(740, y), TextAnchor.MiddleLeft, 4); }
            }
            Ui.Pic(wall, "panel", TL, new(1370, -390), new(980, 560), null, 34, .4f); Ui.Pic(wall, "tape", TL, new(930, -126), new(150, 36), null, 0, -18);
            if (now == null) { Ui.Say(wall, "NUMBER ONE", Ui.Marker, 62, Ui.Pink, TL, new(930, -190), TextAnchor.MiddleLeft, -1); Ui.Say(wall, Career.Ending == 2 ? "REBEL" : "ARJUN VARDHAN", Ui.Anton, 84, Ui.Acid, TL, new(930, -290), TextAnchor.MiddleLeft); Ui.Say(wall, Career.Ending == 2 ? "Never lift. Never lose. Never forgive." : "Never lift your hand against your own.", Ui.Typed, 30, Ui.Paper, TL, new(930, -370), TextAnchor.MiddleLeft); Ui.Say(wall, "Pick who drives at any safe house: Arjun has the cars, Dev has the bikes.", Ui.Typed, 23, Ui.Paper, TL, new(930, -430), TextAnchor.MiddleLeft); }
            else
            {
                Ui.Say(wall, $"NUMBER {now.no}", Ui.Marker, 34, Ui.Pink, TL, new(930, -172), TextAnchor.MiddleLeft, -1); Ui.Say(wall, now.no == 1 ? "VIKRAM VARDHAN" : now.name, Ui.Anton, 66, Ui.Acid, TL, new(930, -232), TextAnchor.MiddleLeft); Ui.Say(wall, $"{now.tag}   {Spec.All[now.ride].name}   {now.place}", Ui.Typed, 24, Ui.Paper, TL, new(930, -286), TextAnchor.MiddleLeft); Ui.Say(wall, now.taunt, Ui.Typed, 24, Ui.Mint, TL, new(930, -320), TextAnchor.MiddleLeft); var y = -376f;
                void Want(string what, string words, int have, int need) { if (need == 0) return; var ok = have >= need; Ui.Strip(wall, ok ? "yellow" : "black", ok ? "OK" : "-", Ui.Marker, 22, ok ? Ui.Ink : Ui.Paper, TL, new(960, y), -2, 56); Ui.Say(wall, words, Ui.Anton, 28, ok ? dim : Ui.Paper, TL, new(1010, y), TextAnchor.MiddleLeft); Ui.Say(wall, $"{Mathf.Min(have, need):N0} / {need:N0}", Ui.Anton, 28, ok ? dim : Ui.Acid, TL, new(1480, y), TextAnchor.MiddleRight); if (!ok && what != "") Label(wall, "pink", "SHOW ME", 22, TL, new(1620, y), 1, 130, 4, () => { Hide(); Spots.Seek(what); }); y -= 52; }
                Want("race", "RACES WON", Career.Won, now.races); Want("side", "POLICE AND DELIVERY JOBS", Career.Sides, now.sides); Want("", "BOUNTY FROM CHASES YOU GOT AWAY FROM", Career.Purse, now.bounty); if (now.dev) Want("dev", "DEV WINS A BIKE RACE", Career.DevDone ? 1 : 0, 1); foreach (var m in now.missions) Want("mission", Career.MissionName(m).ToUpperInvariant(), Career.MissionDone(m) ? 1 : 0, 1);
                if (Career.Ready) Label(wall, "yellow", $"GO AND RACE {(now.no == 2 ? "THE GHOST" : now.name.Split(' ')[0])}", 34, TL, new(1370, -630), -1, 420, 4, () => { Hide(); Spots.Seek("boss"); });
            }
            Ui.Say(wall, "THE CLUE BOARD", Ui.Marker, 30, Ui.Pink, TL, new(890, -716), TextAnchor.MiddleLeft, -1); var c = Career.Clues.ToList(); var from = Mathf.Max(0, c.Count - 5); for (var i = from; i < c.Count; i++) Ui.Strip(wall, i == c.Count - 1 ? "yellow" : "tape", c[i], Ui.Typed, 22, Ui.Ink, TL, new(890, -764 - (i - from) * 50), i % 2 == 0 ? -.5f : .5f, 0, new(0, .5f));
            if (Career.DevReady) Label(wall, "black", "DEV'S BIKE RACE IS ON", 24, TL, new(1680, -716), 1, 240, 4, () => { Hide(); Spots.Seek("dev"); });
        }
    }
}
