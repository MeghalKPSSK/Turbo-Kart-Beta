using System.Collections.Generic; using System.Linq; using UnityEngine;
namespace PMW
{
    /// The way up the wall: ten names, one at a time. Each wants so many races won, side jobs done and bounty banked before they will race you, and each one beaten opens their machine and the next shelf of parts.
    public static class Career
    {
        public class Rival
        {
            public int no, races, sides, bounty, laps = 1, heat; public string name, tag, ride, place, mode = "sprint", taunt, lost, meet, after; public string[] legs = { }, missions = { }; public bool closed, dev; public float skill = .8f, hour = -1; public Sky.Kind? sky;
        }
        static readonly Dictionary<string, string> Missions = new() { ["rescue"] = "The Docks", ["father"] = "Rajan Vardhan Circuit", ["gauntlet"] = "Neon Mile" };
        static readonly Dictionary<string, string> MissionNames = new() { ["rescue"] = "The ambush", ["father"] = "Father's route", ["gauntlet"] = "The gauntlet" };
        public static string MissionName(string m) => MissionNames[m]; public static string MissionPlace(string m) => Missions[m];

        // ------------------------------------------------------------------ what is kept
        static int Get(string k, int d = 0) => PlayerPrefs.GetInt("nlr.c." + k, d); static void Set(string k, int v) { PlayerPrefs.SetInt("nlr.c." + k, v); at.Clear(); }
        public static readonly string[] Keys = { "nlr.c.down", "nlr.c.won", "nlr.c.side", "nlr.c.purse", "nlr.c.dev", "nlr.c.devnow", "nlr.c.honour", "nlr.c.who", "nlr.c.end", "nlr.c.begun", "nlr.c.saved", "nlr.c.ghost", "nlr.s.done", "nlr.s.missions", "nlr.s.bike", "nlr.s.car" };
        public static int Down => Mathf.Clamp(Get("down"), 0, 10); public static bool Over => Down >= 10; public static int Won => Get("won"); public static int Sides => Get("side"); public static int Purse => Get("purse"); public static int DevWins => Get("dev"); public static bool DevDone => Get("devnow") > 0; public static int Honour => Get("honour"); public static int Ending => Get("end");
        static List<string> Words(string k) => PlayerPrefs.GetString("nlr.s." + k, "").Split('|').Where(x => x != "").ToList(); static void Words(string k, List<string> l) { PlayerPrefs.SetString("nlr.s." + k, string.Join("|", l)); at.Clear(); }
        public static bool Did(string place) => Words("done").Contains(place); public static bool MissionDone(string m) => Words("missions").Contains(m);
        public static Rival Now => Over ? null : Ladder[Down]; public static bool Dev => Get("who") == 1;

        // ------------------------------------------------------------------ what is open
        /// A machine belongs to whoever lost it. Cars are Arjun's, bikes are Dev's.
        static readonly Dictionary<string, int> Opens = new() { ["car_northstar_gp"] = 0, ["car_pip"] = 1, ["car_vector_gp"] = 2, ["car_norden"] = 2, ["car_emberline_gp"] = 3, ["car_kitsune"] = 4, ["car_apex_gp"] = 4, ["car_regent"] = 5, ["car_brigand"] = 6, ["car_bastion"] = 6, ["car_tempest"] = 7, ["car_halcyon"] = 8, ["car_rebel_gtr"] = 9, ["car_meridian"] = 10 };
        public static readonly string[] Bikes = { "bike_nightjar", "bike_wasp", "bike_magpie", "bike_driftwood", "bike_solstice", "bike_vector", "bike_phantasm", "bike_goliath" };
        static bool free; public static bool Free { get => free; set { free = value; at.Clear(); } } // the editor's test keys may look at everything
        /// Why this machine cannot be had yet, or nothing if it can.
        public static string Locked(string ride)
        {
            if (Free) return null; if (ride.StartsWith("bike_")) { if (!Over) return "DEV'S BIKES OPEN UP WHEN THE STORY IS DONE"; var n = System.Array.IndexOf(Bikes, ride); return n <= DevWins ? null : $"WIN {n - DevWins} MORE OF DEV'S RACES"; }
            var need = Opens.TryGetValue(ride, out var d) ? d : 0; if (Down >= need) return null; var who = Ladder.FirstOrDefault(r => r.ride == ride); return who != null ? $"TAKE DOWN {who.name} FIRST, NUMBER {who.no}" : $"OPENS AFTER {need} TAKEDOWN{(need == 1 ? "" : "S")}";
        }
        public static bool Mine(Spec s) => Free || s.bike == (Over && Dev);
        /// What the driver may sit in: the stored ride, or the one they started with.
        public static string Ride(string id) { if (Perf.Testing || Spec.All.TryGetValue(id ?? "", out var s) && Mine(s) && Locked(id) == null) return id; return Over && Dev ? "bike_nightjar" : Garage.DefaultRide; }
        public static bool Nitro => Free || Over || Down >= 2; public static readonly int[] LevelNeeds = { 0, 1, 3, 5, 8 };
        /// How many names have to fall before this part goes on the shelf.
        public static int Needs(Garage.Slot z, int choice) { if (Free) return 0; if (z.level) return Mathf.Max(LevelNeeds[Mathf.Clamp(choice, 0, 4)], z.id == "up3" && choice > 0 ? 2 : 0); if (z.kit || z.id is "rim" or "width" or "camber") return choice <= 1 ? 0 : Mathf.Min(8, choice - 1); return z.id switch { "glow" => 1, "smoke" => 2, "flame" => 2, "lamp" => choice > 0 ? 1 : 0, _ => 0 }; }
        public static bool OnShelf(Garage.Slot z, int choice) => Down >= Needs(z, choice); public static string Shelf(Garage.Slot z, int choice) { var n = Needs(z, choice) - Down; return $"TAKE DOWN {n} MORE TO OPEN THIS"; }

        // ------------------------------------------------------------------ how far along
        public static int Left(string what) { var r = Now; if (r == null) return 0; return what switch { "race" => Mathf.Max(0, r.races - Won), "side" => Mathf.Max(0, r.sides - Sides), "bounty" => Mathf.Max(0, r.bounty - Purse), "dev" => r.dev && !DevDone ? 1 : 0, _ => r.missions.Count(m => !MissionDone(m)) }; }
        public static bool Ready => Now != null && Left("race") == 0 && Left("side") == 0 && Left("bounty") == 0 && Left("dev") == 0 && Left("mission") == 0;
        /// The story's own event at this place, if there is one now: "boss", "dev" or a mission's name.
        static readonly Dictionary<World.Place, string> at = new(); public static string At(World.Place p) => at.TryGetValue(p, out var v) ? v : at[p] = Look(p);
        static string Look(World.Place p)
        {
            if (Now == null) return Over && p.kind == "bikes" && Dev && DevWins < 7 ? "dev" : null; if (Ready && p.name == Now.place) return "boss"; foreach (var m in Now.missions) if (!MissionDone(m) && Missions[m] == p.name) return m;
            return p.kind == "bikes" && DevReady ? "dev" : null;
        }
        /// One of Dev's races waits for each name that has fallen; not while he is in hospital.
        public static bool DevReady => !Over && Down is > 0 and < 8 && DevWins < Mathf.Min(7, Down);
        static void Check() { PlayerPrefs.Save(); if (Ready && !told) { told = true; Story.Radio($"DELL: {Now.name} has seen enough, Rebel. {Now.place}. Go and take that name off the wall."); } } static bool told;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { told = begun = false; Free = false; at.Clear(); }
        public static void Forget() { told = begun = false; at.Clear(); Spots.Calm(); } static bool begun;
        public static void RaceWon(string place) { Set("won", Won + 1); var l = Words("done"); if (!l.Contains(place)) l.Add(place); Words("done", l); Check(); }
        public static void SideDone() { Set("side", Sides + 1); Check(); }
        public static void Banked(int bounty) { Set("purse", Purse + bounty); Check(); }
        public static void DevWon() { Set("dev", DevWins + 1); Set("devnow", 1); Check(); }
        public static void Finished(string mission) { var l = Words("missions"); if (!l.Contains(mission)) l.Add(mission); Words("missions", l); Check(); }
        public static void Judge(int honour) => Set("honour", Honour + honour);
        public static void Flag(string k, int v) => Set(k, v); public static int Flag(string k) => Get(k);
        public static void Be(bool dev) { Set("who", dev ? 1 : 0); PlayerPrefs.Save(); }
        /// A name comes off the wall.
        public static void Fell()
        {
            Set("down", Down + 1); foreach (var k in new[] { "won", "side", "purse", "devnow" }) Set(k, 0); Words("done", new()); told = false; PlayerPrefs.Save();
        }
        /// For trying things out: everything this name asks for is done, and we are at the door.
        public static void Skip() { var r = Now; if (r == null) { Spots.Goto("bikes"); return; } Set("won", r.races); Set("side", r.sides); Set("purse", r.bounty); Set("devnow", 1); told = true; var m = r.missions.FirstOrDefault(q => !MissionDone(q)); Spots.Goto(m != null ? Missions[m] : r.place); }
        /// The first minutes of a new game.
        public static void Begin() { if (begun) return; begun = true; if (Get("begun") == 1) return; Set("begun", 1); PlayerPrefs.Save(); Story.Scene(Script.Opening, () => { Story.Radio(Script.FirstTip); Spots.Seek("race"); }); }

        // ------------------------------------------------------------------ the wall
        public static readonly Rival[] Ladder = {
            new() { no = 10, name = "PIP COLE", tag = "\"STATIC\"", ride = "car_pip", place = "The Docks", legs = new[] { "Dockside Dash", "Harbour Police", "Harbour Primary School" }, races = 2, sides = 1, bounty = 0, skill = .74f, taunt = "Loud, live and late on the brakes.", lost = "Clip that. No. DELETE that.", meet = Script.Pip, after = Script.Nightjar },
            new() { no = 9, name = "SANA IQBAL", tag = "\"CLEAN LINE\"", ride = "car_vector_gp", place = "Rajan Vardhan Circuit", mode = "circuit", laps = 2, closed = true, races = 2, sides = 1, bounty = 1500, skill = .80f, taunt = "Perfect lines. She compliments you while passing.", lost = "You drive like your father. Angry, but honest.", meet = Script.Sana, after = Script.Salim },
            new() { no = 8, name = "MARCO D'SOUZA", tag = "\"TORQUE\"", ride = "car_emberline_gp", place = "Neon Mile", legs = new[] { "Downtown Fire Station", "Industrial Strip", "Downtown Ground" }, races = 3, sides = 1, bounty = 3000, dev = true, skill = .83f, sky = Sky.Kind.Rain, taunt = "All power, no brakes. Rain is his funeral.", lost = "She's yours. Treat her loud.", meet = Script.Marco, after = Script.Board },
            new() { no = 7, name = "YUKI TANAKA", tag = "\"FALLING\"", ride = "car_kitsune", place = "Old Town Point", legs = new[] { "Old Town Hospital", "Old Town Slashes", "Old Town Police", "Old Town Garage" }, races = 3, sides = 2, bounty = 5000, skill = .87f, hour = 18.3f, taunt = "Drift queen of the old town alleys.", lost = "Take her. She likes you. Traitor.", meet = Script.Yuki, after = Script.Call },
            new() { no = 6, name = "PRINCE ADEYEMI", tag = "\"THE SUIT\"", ride = "car_regent", place = "Metro Pillars Run", legs = new[] { "Dev's safe house", "Port Vardhan General", "Neon Mile", "Ria's Cars" }, races = 3, sides = 2, bounty = 8000, dev = true, skill = .89f, hour = 21, taunt = "Races in a suit. He will not scratch the car.", lost = "This suit costs more than your garage.", meet = Script.Prince, after = Script.PrinceAfter },
            new() { no = 5, name = "OLD TOMAS", tag = "\"THE DEBT\"", ride = "car_brigand", place = "Causeway Drag", legs = new[] { "South Highway Fuel", "Harbour Police", "The Docks" }, races = 4, sides = 2, bounty = 11000, skill = .92f, sky = Sky.Kind.Rain, taunt = "Your father's old rival. He wants his rematch.", lost = "Your father checked his brakes twice. Every time.", meet = Script.Tomas, after = Script.TomasAfter },
            new() { no = 4, name = "LENA VOGT", tag = "\"THE PRO\"", ride = "car_tempest", place = "Island Circuit", mode = "circuit", laps = 2, closed = true, races = 4, sides = 2, bounty = 15000, dev = true, skill = .94f, taunt = "Thrown out of legal racing for fixing it.", lost = "Ask Adrian who signed the telemetry order.", meet = Script.Lena, after = Script.LenaAfter },
            new() { no = 3, name = "ADRIAN VALE", tag = "\"THE FIXER\"", ride = "car_halcyon", place = "Neon Mile", legs = new[] { "Neon Mall", "Metro Pillars Run", "Industrial Fuel", "Circuit Medical Centre" }, races = 4, sides = 3, bounty = 20000, dev = true, heat = 3, skill = .96f, hour = 22, taunt = "Smiles like a contract. Panics when he hears sirens.", lost = "VLIFT. The account. God, just take the car.", meet = Script.Adrian, after = Script.AdrianAfter },
            new() { no = 2, name = "THE GHOST", tag = "\"...\"", ride = "car_rebel_gtr", place = "Causeway Drag", legs = new[] { "Island Gate", "Island Motors", "Causeway Drag", "South Highway Fuel" }, missions = new[] { "rescue", "father" }, races = 4, sides = 3, bounty = 26000, skill = .99f, hour = 18.6f, sky = Sky.Kind.Cloudy, taunt = "Masked. Silent. He never rams you. Why?", lost = "Debt doesn't die, Dev. It drives.", meet = Script.Ghost, after = null },
            new() { no = 1, name = "VIKRAM VARDHAN", tag = "\"NEVER LIFT\"", ride = "car_meridian", place = "The Docks", mode = "duel", legs = new[] { "Old Town Point", "Old Town Hospital", "Neon Mile", "Metro Pillars Run", "Causeway Drag", "Island Gate", "Island Motors" }, missions = new[] { "gauntlet" }, races = 5, sides = 3, bounty = 35000, heat = 5, skill = 1.02f, hour = 5.6f, sky = Sky.Kind.Clear, taunt = "Never seen. Never raced. Never lifted.", lost = "You never lifted.", meet = Script.Vikram, after = null } };
        /// The notes on the safe house wall, one more as each name falls.
        static readonly string[] Board = { "FATHER DIED ON LIVE TELEVISION. \"BRAKE FAILURE\".", "TELEMETRY EDITED. SOMEONE WITH TEAM ACCESS.", "BRAKE LINE CUT. NOT WORN. ONLY FAMILY CODES OPEN THAT GARAGE.", "THE EDIT WAS PAID FOR. ACCOUNT: VLIFT.", "THE CALL. HE KNEW THE MANTRA.", "PRINCE PAYS THE LIFT. EVERYONE DOES.", "FATHER CHECKED HIS BRAKES TWICE. ADRIAN VALE SIGNED THE ORDER.", "LENA: ASK WHO SIGNED ADRIAN'S.", "THE ORDER CAME FROM VLIFT. THE CODE WAS FAMILY.", "THE CODE WAS VIKRAM'S. THE GHOST IS DEV'S BROTHER.", "NEVER LIFT YOUR HAND AGAINST YOUR OWN." };
        public static IEnumerable<string> Clues => Board.Take(Down + 1);
        /// Who else turns up to an ordinary race: the crew around whoever is on top of the list now.
        public static List<(string ride, string name, float skill)> Crowd(int n, int seed, bool bikes)
        {
            var names = new[] { "Ravi", "Zoya", "Kabir", "Ines", "Tariq", "Mo", "Leela", "Juno", "Sameer", "Nika", "Bash", "Priya" }; var pool = bikes ? Bikes.Where(b => b != "bike_nightjar").ToArray() : Opens.Where(o => o.Value <= Down + 2 && o.Key is not "car_meridian" and not "car_northstar_gp" and not "car_rebel_gtr").Select(o => o.Key).ToArray(); var l = new List<(string, string, float)>();
            for (var i = 0; i < n; i++) l.Add((pool[(seed + i * 5) % pool.Length], names[(seed * 3 + i * 7) % names.Length].ToUpperInvariant(), Mathf.Min(.96f, .68f + .028f * Down + .035f * (n - i)))); return l;
        }
    }
}
