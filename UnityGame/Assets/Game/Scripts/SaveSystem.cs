using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace PMW
{
    [Serializable, UnityEngine.Scripting.Preserve]
    public class SaveEntry
    {
        [UnityEngine.Scripting.Preserve] public string key;
        [UnityEngine.Scripting.Preserve] public string type;
        [UnityEngine.Scripting.Preserve] public string value;
    }

    [Serializable, UnityEngine.Scripting.Preserve]
    public class SaveData
    {
        [UnityEngine.Scripting.Preserve] public int version = 2;
        [UnityEngine.Scripting.Preserve] public string name;
        [UnityEngine.Scripting.Preserve] public string savedAt;
        [UnityEngine.Scripting.Preserve] public float positionX;
        [UnityEngine.Scripting.Preserve] public float positionY;
        [UnityEngine.Scripting.Preserve] public float positionZ;
        [UnityEngine.Scripting.Preserve] public float heading;
        [UnityEngine.Scripting.Preserve] public string ride;
        [UnityEngine.Scripting.Preserve] public SaveEntry[] entries;
    }

    public static class SaveSystem
    {
        static readonly string[] OptionKeys = new[]
        {
            "nlr.sound", "nlr.mirror", "nlr.music", "nlr.miles", "nlr.traffic",
            "nlr.camera", "nlr.north", "nlr.skin", "nlr.quality", "nlr.clock",
            "nlr.weather", "nlr.hour", "nlr.sky", "nlr.ride", "nlr.rep",
            "nlr.bounty", "nlr.wins"
        }.Concat(Career.Keys).ToArray();

        static readonly HashSet<string> GlobalSettings = new()
        {
            "nlr.sound", "nlr.mirror", "nlr.music", "nlr.miles", "nlr.traffic",
            "nlr.camera", "nlr.north", "nlr.skin", "nlr.quality", "nlr.clock",
            "nlr.weather", "nlr.hour", "nlr.sky"
        };

        static bool IsIntegerKey(string key) =>
            key is "nlr.sound" or "nlr.mirror" or "nlr.music" or "nlr.miles" or "nlr.traffic"
                or "nlr.camera" or "nlr.north" or "nlr.skin" or "nlr.quality" or "nlr.clock"
                or "nlr.weather" or "nlr.sky" or "nlr.rep" or "nlr.bounty" or "nlr.wins"
            || key.StartsWith("nlr.c.", StringComparison.Ordinal) || key.StartsWith("nlr.photo.", StringComparison.Ordinal);

        static bool IsFloatKey(string key) =>
            key == "nlr.hour" || key.StartsWith("nlr.best.", StringComparison.Ordinal);

        // ------------------------------------------------------------------ the files: Documents/Never Lift Rebels/Saves/*.nlr, sealed
        const string GameFolder = "Never Lift Rebels"; static string folder;
        /// Where the player's saves live. Documents if the system lets us, otherwise the game's own folder.
        public static string SaveFolder
        {
            get
            {
                if (folder != null) return folder;
                var home = Application.platform is RuntimePlatform.OSXPlayer or RuntimePlatform.OSXEditor ? Path.Combine(Environment.GetEnvironmentVariable("HOME") ?? "", "Documents") : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                foreach (var root in new[] { home, Application.persistentDataPath })
                    try { var f = Path.Combine(root, GameFolder, "Saves"); Directory.CreateDirectory(f); var probe = Path.Combine(f, ".probe"); File.WriteAllText(probe, ""); File.Delete(probe); folder = f; break; }
                    catch (Exception e) { Debug.LogWarning($"[save] no saving in {root}: {e.Message}"); }
                folder ??= Application.persistentDataPath; BringOver(); return folder;
            }
        }
        static string SlotFile(int slot) => Path.Combine(SaveFolder, $"slot-{slot}.nlr");
        static string AutoFile => Path.Combine(SaveFolder, "auto.nlr");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => folder = null;

        /// Saves from before the files were sealed are read once and written again; the old ones are left alone.
        static void BringOver()
        {
            var old = Path.Combine(Application.persistentDataPath, "Saves"); if (!Directory.Exists(old)) return;
            foreach (var f in Directory.GetFiles(old, "*.json"))
                try { var to = Path.Combine(folder, Path.GetFileNameWithoutExtension(f) + ".nlr"); if (File.Exists(to)) continue; var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(f)); if (d?.entries != null) File.WriteAllBytes(to, Seal(JsonUtility.ToJson(d))); }
                catch (Exception e) { Debug.LogWarning($"[save] could not bring over {f}: {e.Message}"); }
        }

        static readonly byte[] Mark = { (byte)'N', (byte)'L', (byte)'R', 1 };
        static byte[] KeyFor(string use) { using var h = SHA256.Create(); return h.ComputeHash(Encoding.UTF8.GetBytes("never lift your foot|port-side|" + use + "|4560x2060")); }
        static byte[] Seal(string text)
        {
            using var aes = Aes.Create(); aes.Key = KeyFor("lock"); aes.GenerateIV(); using var enc = aes.CreateEncryptor(); var plain = Encoding.UTF8.GetBytes(text); var body = enc.TransformFinalBlock(plain, 0, plain.Length); var all = Mark.Concat(aes.IV).Concat(body).ToArray(); using var mac = new HMACSHA256(KeyFor("seal")); return all.Concat(mac.ComputeHash(all)).ToArray();
        }
        static string Unseal(byte[] d)
        {
            if (d.Length < 4 + 16 + 16 + 32 || !d.Take(4).SequenceEqual(Mark)) throw new InvalidDataException("not a save file"); var all = d.Take(d.Length - 32).ToArray(); using var mac = new HMACSHA256(KeyFor("seal")); if (!mac.ComputeHash(all).SequenceEqual(d.Skip(d.Length - 32))) throw new InvalidDataException("damaged or changed by hand");
            using var aes = Aes.Create(); aes.Key = KeyFor("lock"); aes.IV = all.Skip(4).Take(16).ToArray(); using var dec = aes.CreateDecryptor(); return Encoding.UTF8.GetString(dec.TransformFinalBlock(all, 20, all.Length - 20));
        }
        /// The save, or the copy kept from the time before if the save itself is damaged.
        static SaveData Read(string path)
        {
            foreach (var f in new[] { path, path + ".bak" })
            {
                if (!File.Exists(f)) continue;
                try { var d = JsonUtility.FromJson<SaveData>(Unseal(File.ReadAllBytes(f))); if (d?.entries != null) { if (f != path) Debug.LogWarning($"[save] {path} was damaged, used the copy before it"); return d; } }
                catch (Exception e) { Debug.LogWarning($"[save] could not read {f}: {e.Message}"); }
            }
            return null;
        }
        public static bool SlotExists(int slot) => File.Exists(SlotFile(slot));
        public static bool AutoExists => File.Exists(AutoFile);
        public static bool HasManualSave() { for (var slot = 1; slot <= 5; slot++) if (SlotExists(slot)) return true; return false; }
        public static SaveData ReadSlot(int slot) => Read(SlotFile(slot));
        public static SaveData ReadAuto() => Read(AutoFile);
        /// One line about a save: when, in what, and how far on.
        public static string Line(SaveData d)
        {
            if (d == null) return "EMPTY"; string Of(string k) => d.entries.FirstOrDefault(e => e.key == k)?.value ?? "0"; int.TryParse(Of("nlr.rep"), out var rep); int.TryParse(Of("nlr.wins"), out var wins); var ride = d.ride != null && Spec.All.TryGetValue(d.ride, out var s) ? s.name.ToUpperInvariant() : "-"; return $"{ride}   {rep:N0} REP   {Of("nlr.c.down")}/10 DOWN   {d.savedAt}";
        }
        public static void ShowFolder() => Application.OpenURL(new Uri(SaveFolder + "/").AbsoluteUri);

        static HashSet<string> ProfileKeys()
        {
            var keys = new HashSet<string>(OptionKeys);

            foreach (var spec in Spec.All.Values)
            {
                keys.Add("nlr.build." + spec.id); keys.Add("nlr.s.dmg." + spec.id); keys.Add("nlr.s.scars." + spec.id);
            }
            keys.Add("nlr.build.me");

            if (World.Places != null)
            {
                foreach (var place in World.Places)
                {
                    if (!string.IsNullOrEmpty(place.name))
                        keys.Add("nlr.photo." + place.name);
                    var kind = place.kind;
                    if (kind is "street" or "circuit" or "drag" or "offroad" or "boss" or "mall" or "port")
                        keys.Add("nlr.best." + kind + "." + place.name);
                }
            }
            keys.Add("nlr.position.x");
            keys.Add("nlr.position.y");
            keys.Add("nlr.position.z");
            keys.Add("nlr.position.heading");
            return keys;
        }

        static SaveData Capture(string name)
        {
            var game = Game.I; if (game) game.Note();      // a crash is not undone by leaving and coming back
            var vehicle = game && game.player ? game.player : null;
            var transform = vehicle ? vehicle.transform : null;
            var at = transform ? transform.position : Vector3.zero;
            var heading = transform ? transform.eulerAngles.y : 0;
            var entries = new List<SaveEntry>();

            foreach (var key in ProfileKeys())
            {
                if (!PlayerPrefs.HasKey(key)) continue;
                string type, value;
                if (IsIntegerKey(key))
                {
                    type = "int";
                    value = PlayerPrefs.GetInt(key).ToString(CultureInfo.InvariantCulture);
                }
                else if (IsFloatKey(key))
                {
                    type = "float";
                    value = PlayerPrefs.GetFloat(key).ToString("R", CultureInfo.InvariantCulture);
                }
                else { type = "string"; value = PlayerPrefs.GetString(key, ""); }
                entries.Add(new SaveEntry { key = key, type = type, value = value });
            }

            return new SaveData
            {
                name = name,
                savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                positionX = at.x,
                positionY = at.y,
                positionZ = at.z,
                heading = heading,
                ride = vehicle ? vehicle.spec.id : Garage.SelectedRide,
                entries = entries.ToArray()
            };
        }

        static void Write(SaveData data, string path)
        {
            if (Game.I) Game.I.ShowSaving();
            Directory.CreateDirectory(SaveFolder);
            var tmp = path + ".tmp"; File.WriteAllBytes(tmp, Seal(JsonUtility.ToJson(data)));
            if (File.Exists(path)) File.Replace(tmp, path, path + ".bak"); else File.Move(tmp, path);
        }

        public static SaveData SaveSlot(int slot)
        {
            var data = Capture($"SAVE {slot}");
            Write(data, SlotFile(slot));
            Write(data, AutoFile);
            return data;
        }

        public static SaveData AutoSave(string reason = "")
        {
            var data = Capture(string.IsNullOrEmpty(reason) ? "AUTO SAVE" : "AUTO SAVE - " + reason);
            if (!Perf.Testing) Write(data, AutoFile);   // trying things out in the editor never touches the real save
            return data;
        }

        public static void Restore(SaveData data)
        {
            if (data == null || data.entries == null) return;
            Game.Loading = true; var allowed = ProfileKeys();
            foreach (var key in ProfileKeys())
                if (!GlobalSettings.Contains(key)) PlayerPrefs.DeleteKey(key);

            foreach (var entry in data.entries)
            {
                if (entry == null || entry.key == null || !allowed.Contains(entry.key) || GlobalSettings.Contains(entry.key)) continue;
                if (IsIntegerKey(entry.key))
                {
                    if (int.TryParse(entry.value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedInt))
                        PlayerPrefs.SetInt(entry.key, parsedInt);
                    continue;
                }
                if (IsFloatKey(entry.key))
                {
                    if (float.TryParse(entry.value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedFloat))
                        PlayerPrefs.SetFloat(entry.key, parsedFloat);
                    continue;
                }
                if (entry.type == "int" && int.TryParse(entry.value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var legacyInt)) PlayerPrefs.SetInt(entry.key, legacyInt);
                else if (entry.type == "float" && float.TryParse(entry.value, NumberStyles.Float, CultureInfo.InvariantCulture, out var legacyFloat)) PlayerPrefs.SetFloat(entry.key, legacyFloat);
                else PlayerPrefs.SetString(entry.key, entry.value);
            }
            PlayerPrefs.SetString("nlr.ride", data.ride != null && Spec.All.ContainsKey(data.ride) ? data.ride : Garage.DefaultRide);
            PlayerPrefs.Save(); Garage.Forget(); Stunts.Reload();
        }

        public static void NewGame()
        {
            Game.Loading = true;
            foreach (var key in ProfileKeys())
            {
                if (GlobalSettings.Contains(key)) continue;
                PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.SetString("nlr.ride", Garage.DefaultRide);
            PlayerPrefs.Save(); Garage.Forget(); Stunts.Reload();
            if (File.Exists(AutoFile)) File.Delete(AutoFile);
        }
    }
}
