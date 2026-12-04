using System;
using System.Collections.Generic;
using System.Windows.Controls;
using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Plugins;

namespace CargoActivity
{
    public class CargoActivityPlugin : GenericPlugin
    {
        public static readonly Guid PluginId = Guid.Parse("7a1c2e9f-3b4d-4c8a-9e21-5f6d7c8b9a01");

        private readonly ILogger logger = LogManager.GetLogger();

        public event Action ActivityDataChanged;

        public override Guid Id
        {
            get { return PluginId; }
        }

        public CargoActivityPlugin(IPlayniteAPI api) : base(api)
        {
            Properties = new GenericPluginProperties
            {
                HasSettings = false
            };

            AddCustomElementSupport(new AddCustomElementSupportArgs
            {
                SourceName = "CargoActivity",
                ElementList = new List<string> { "Archive", "DetailsCard" }
            });
        }

        public override Control GetGameViewControl(GetGameViewControlArgs args)
        {
            if (args.Name != "Archive" && args.Name != "DetailsCard")
            {
                return null;
            }

            if (args.Mode != ApplicationMode.Desktop)
            {
                return null;
            }

            if (args.Name == "DetailsCard") { return new DetailsCardControl(this, PlayniteApi); }
            return new ActivityArchiveControl(this, PlayniteApi);
        }

        public override void OnGameStopped(OnGameStoppedEventArgs args)
        {
            RaiseDataChanged();
        }

        public override void OnLibraryUpdated(OnLibraryUpdatedEventArgs args)
        {
            RaiseDataChanged();
        }

        private void RaiseDataChanged()
        {
            try
            {
                var handler = ActivityDataChanged;
                if (handler != null)
                {
                    handler();
                }
            }
            catch (Exception ex)
            {
                logger.Error(ex, "CargoActivity: failed to notify data change.");
            }
        }
    }
}
