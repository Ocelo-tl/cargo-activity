using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace CargoActivity
{
    public sealed class CargoActivitySettings
    {
        public int RangeDays { get; set; }

        // 0 = selected game, 1 = whole library
        public int Scope { get; set; }

        public CargoActivitySettings()
        {
            RangeDays = 30;
            Scope = 0;
        }
    }

    internal static class SettingsStore
    {
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

        public static CargoActivitySettings Load(string extensionsDataPath)
        {
            try
            {
                var path = GetPath(extensionsDataPath);
                if (!File.Exists(path))
                {
                    return new CargoActivitySettings();
                }

                var settings = Json.Deserialize<CargoActivitySettings>(File.ReadAllText(path, Encoding.UTF8));
                if (settings == null)
                {
                    return new CargoActivitySettings();
                }

                if (settings.RangeDays != 7 && settings.RangeDays != 30 && settings.RangeDays != 90)
                {
                    settings.RangeDays = 30;
                }

                if (settings.Scope != 0 && settings.Scope != 1)
                {
                    settings.Scope = 0;
                }

                return settings;
            }
            catch
            {
                return new CargoActivitySettings();
            }
        }

        public static void Save(string extensionsDataPath, CargoActivitySettings settings)
        {
            try
            {
                var path = GetPath(extensionsDataPath);
                var folder = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }

                File.WriteAllText(path, Json.Serialize(settings), Encoding.UTF8);
            }
            catch
            {
                // Preferences are a nice-to-have, never a reason to fail.
            }
        }

        private static string GetPath(string extensionsDataPath)
        {
            return Path.Combine(extensionsDataPath, "CargoActivity", "settings.json");
        }
    }
}
