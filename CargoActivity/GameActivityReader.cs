using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace CargoActivity
{
    internal static class GameActivityReader
    {
        public const string GameActivityPluginId = "afbb1a0d-04a1-4d0c-9afa-c6e42ca855b4";

        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer
        {
            MaxJsonLength = int.MaxValue
        };

        public static string GetDataFolder(string extensionsDataPath)
        {
            return Path.Combine(extensionsDataPath, GameActivityPluginId, "GameActivity");
        }

        public static bool IsAvailable(string extensionsDataPath)
        {
            return Directory.Exists(GetDataFolder(extensionsDataPath));
        }

        public static List<GameSession> ReadGame(string folder, Guid gameId)
        {
            try
            {
                var path = Path.Combine(folder, gameId.ToString() + ".json");
                if (!File.Exists(path))
                {
                    return new List<GameSession>();
                }

                return ReadFile(path);
            }
            catch
            {
                return new List<GameSession>();
            }
        }

        public static List<GameSession> ReadAll(string folder)
        {
            var result = new List<GameSession>();
            if (!Directory.Exists(folder))
            {
                return result;
            }

            foreach (var file in Directory.EnumerateFiles(folder, "*.json"))
            {
                try
                {
                    result.AddRange(ReadFile(file));
                }
                catch
                {
                    // A corrupt or locked file must never break the dashboard.
                }
            }

            return result;
        }

        private static List<GameSession> ReadFile(string path)
        {
            var list = new List<GameSession>();
            var text = File.ReadAllText(path, Encoding.UTF8);
            var root = Json.DeserializeObject(text) as Dictionary<string, object>;
            if (root == null)
            {
                return list;
            }

            object itemsObject;
            if (!root.TryGetValue("Items", out itemsObject))
            {
                return list;
            }

            var items = itemsObject as object[];
            if (items == null)
            {
                return list;
            }

            foreach (var itemObject in items)
            {
                var item = itemObject as Dictionary<string, object>;
                if (item == null)
                {
                    continue;
                }

                object dateObject;
                object secondsObject;
                if (!item.TryGetValue("DateSession", out dateObject) ||
                    !item.TryGetValue("ElapsedSeconds", out secondsObject))
                {
                    continue;
                }

                var dateText = dateObject as string;
                if (string.IsNullOrEmpty(dateText))
                {
                    continue;
                }

                DateTimeOffset parsed;
                if (!DateTimeOffset.TryParse(
                        dateText,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind,
                        out parsed))
                {
                    continue;
                }

                double seconds;
                try
                {
                    seconds = Convert.ToDouble(secondsObject, CultureInfo.InvariantCulture);
                }
                catch
                {
                    continue;
                }

                if (seconds <= 0 || seconds > 60.0 * 60 * 24 * 30)
                {
                    continue;
                }

                list.Add(new GameSession
                {
                    LocalStart = parsed.LocalDateTime,
                    Seconds = seconds
                });
            }

            list.Sort((a, b) => a.LocalStart.CompareTo(b.LocalStart));
            return list;
        }
    }
}
