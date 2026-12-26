using System;
using System.Collections.Generic;
using System.Text;
using System.Web.Script.Serialization;

namespace Sesle
{
    // Language of the local pipe: one JSON line in, one JSON line out (docs/yerel-baglanti.md), the same as tSes.
    // Levels and the selected device can be changed; the equalizer and settings cannot.
    internal static class LocalCommands
    {
        private const int Version = 1;

        private static string Reply(Dictionary<string, object> body)
        {
            Dictionary<string, object> full = new Dictionary<string, object> { { "surum", Version } };
            foreach (KeyValuePair<string, object> kv in body) full[kv.Key] = kv.Value;
            return new JavaScriptSerializer().Serialize(full);
        }

        private static string Done()
        {
            return Reply(new Dictionary<string, object>());
        }

        private static string Error(string code)
        {
            return Reply(new Dictionary<string, object> { { "hata", code } });
        }

        private static Dictionary<string, object> Parse(byte[] raw)
        {
            if (raw == null) return null;
            try
            {
                string text = new UTF8Encoding(false, true).GetString(raw);
                return new JavaScriptSerializer().DeserializeObject(text) as Dictionary<string, object>;
            }
            catch (Exception)
            {
                return null;
            }
        }

        // False when the field is present but has the wrong type; a missing field gives null.
        private static bool Read<T>(Dictionary<string, object> request, string name, out object value)
        {
            return !request.TryGetValue(name, out value) || value == null || value is T;
        }

        // Requests run one at a time: a "level only" request must not undo a mute change made meanwhile.
        private static readonly object Gate = new object();

        public static string Answer(byte[] raw, Action show)
        {
            Dictionary<string, object> request = Parse(raw);
            object version, action, idValue, volume, muted;
            if (request == null
                || !Read<int>(request, "surum", out version) || version == null
                || !Read<string>(request, "islem", out action) || action == null
                || !Read<string>(request, "kimlik", out idValue)
                || !Read<int>(request, "ses", out volume)
                || !Read<bool>(request, "sessiz", out muted))
            {
                return Error("istek");
            }
            if ((int)version != Version) return Error("surum");

            string id = (string)idValue ?? "";
            lock (Gate)
            {
                switch ((string)action)
                {
                    case "durum":
                        return State();
                    case "goster":
                        show();
                        return Done();
                    case "ses":
                    case "mikrofon":
                    case "uygulama":
                        if ((volume == null && muted == null) || (volume != null && ((int)volume < 0 || (int)volume > 100)))
                            return Error("istek");
                        return SetLevel((string)action, id, (int?)volume, (bool?)muted);
                    case "cikis":
                        return Select(AudioEngine.GetSnapshot().Devices, id);
                    case "giris":
                        return Select(AudioEngine.GetInputDevices(), id);
                    default:
                        return Error("islem");
                }
            }
        }

        // A field that is not given keeps its current value.
        private static string SetLevel(string action, string id, int? volume, bool? muted)
        {
            if (action == "uygulama")
            {
                AudioSessionItem s = AudioEngine.GetSnapshot().Sessions.Find(x => x.Id == id);
                if (s == null) return Error("kimlik");
                return Result(AudioEngine.SetSessionVolume(id, volume ?? s.Volume, muted ?? s.Muted));
            }

            bool input = action == "mikrofon";
            int currentVolume;
            bool currentMuted;
            if (!AudioEngine.GetEndpointVolume(input, out currentVolume, out currentMuted)) return Error("cihaz");
            return Result(AudioEngine.SetEndpointVolume(input, volume ?? currentVolume, muted ?? currentMuted));
        }

        // Only a device from the list can be selected.
        private static string Select(List<AudioDeviceItem> devices, string id)
        {
            if (!devices.Exists(d => d.Id == id)) return Error("kimlik");
            return Result(AudioEngine.SetDefaultDevice(id));
        }

        private static string Result(bool ok)
        {
            return ok ? Done() : Error("uygulanamadi");
        }

        private static string State()
        {
            AudioSnapshot snap = AudioEngine.GetSnapshot();
            // An app can own several sessions with the same id; changes go to the first one, so only that is listed.
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<object> apps = new List<object>();
            foreach (AudioSessionItem s in snap.Sessions)
            {
                if (!seen.Add(s.Id)) continue;
                apps.Add(new Dictionary<string, object> { { "kimlik", s.Id }, { "ad", s.Name }, { "ses", s.Volume }, { "sessiz", s.Muted } });
            }
            return Reply(new Dictionary<string, object>
            {
                { "cikis", Endpoint(false, snap.Devices) },
                { "giris", Endpoint(true, AudioEngine.GetInputDevices()) },
                { "uygulamalar", apps }
            });
        }

        // With no selected device the level is null instead of a made-up number.
        private static Dictionary<string, object> Endpoint(bool input, List<AudioDeviceItem> devices)
        {
            int volume;
            bool muted;
            bool known = AudioEngine.GetEndpointVolume(input, out volume, out muted);
            List<object> list = new List<object>();
            foreach (AudioDeviceItem d in devices)
            {
                list.Add(new Dictionary<string, object> { { "kimlik", d.Id }, { "ad", d.Name }, { "secili", d.IsDefault } });
            }
            return new Dictionary<string, object>
            {
                { "ses", known ? (object)volume : null },
                { "sessiz", known ? (object)muted : null },
                { "cihazlar", list }
            };
        }
    }
}
