using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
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
        static readonly string[] OptionKeys =
        {
            "nlr.sound", "nlr.mirror", "nlr.music", "nlr.miles", "nlr.traffic",
            "nlr.camera", "nlr.north", "nlr.skin", "nlr.quality", "nlr.clock",
            "nlr.weather", "nlr.hour", "nlr.sky", "nlr.ride", "nlr.rep",
            "nlr.bounty", "nlr.wins"
        };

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
            || key.StartsWith("nlr.photo.", StringComparison.Ordinal);

        static bool IsFloatKey(string key) =>
            key == "nlr.hour" || key.StartsWith("nlr.best.", StringComparison.Ordinal);

        static string SaveFolder => Path.Combine(Application.persistentDataPath, "Saves");
        static string SlotFile(int slot) => Path.Combine(SaveFolder, $"slot-{slot}.json");
        static string AutoFile => Path.Combine(SaveFolder, "auto.json");

        public static bool SlotExists(int slot) => File.Exists(SlotFile(slot));
        public static bool AutoExists => File.Exists(AutoFile);
        public static bool HasManualSave() { for (var slot = 1; slot <= 5; slot++) if (SlotExists(slot)) return true; return false; }

        public static SaveData ReadSlot(int slot)
        {
            if (!SlotExists(slot)) return null;
            try { return JsonUtility.FromJson<SaveData>(File.ReadAllText(SlotFile(slot))); }
            catch (Exception e) { Debug.LogWarning($"[save] could not read slot {slot}: {e.Message}"); return null; }
        }

        public static SaveData ReadAuto()
        {
            if (!AutoExists) return null;
            try { return JsonUtility.FromJson<SaveData>(File.ReadAllText(AutoFile)); }
            catch (Exception e) { Debug.LogWarning($"[save] could not read autosave: {e.Message}"); return null; }
        }

        static HashSet<string> ProfileKeys()
        {
            var keys = new HashSet<string>(OptionKeys);
            foreach (var action in Enum.GetValues(typeof(ControlAction)))
                keys.Add("nlr.control." + action);

            foreach (var spec in Spec.All.Values)
            {
                keys.Add("nlr.build." + spec.id);
                foreach (var slot in Garage.Slots)
                    if (slot.group != "YOU") keys.Add("nlr.build." + spec.id);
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
            var game = Game.I;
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
            var tmp = path + ".tmp"; File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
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
            Write(data, AutoFile);
            return data;
        }

        public static void Restore(SaveData data)
        {
            if (data == null || data.entries == null) return;
            var allowed = ProfileKeys();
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
            PlayerPrefs.SetString("nlr.ride", Spec.All.ContainsKey(data.ride) ? data.ride : Garage.DefaultRide);
            PlayerPrefs.Save(); Garage.Forget();
        }

        public static void NewGame()
        {
            foreach (var key in ProfileKeys())
            {
                if (OptionKeys.Length > 0)
                {
                    var setting = false;
                    foreach (var option in OptionKeys) if (key == option) { setting = true; break; }
                    if (setting) continue;
                }
                if (key.StartsWith("nlr.control.", StringComparison.Ordinal)) continue;
                PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.SetString("nlr.ride", Garage.DefaultRide);
            PlayerPrefs.Save(); Garage.Forget();
            if (File.Exists(AutoFile)) File.Delete(AutoFile);
        }
    }
}
