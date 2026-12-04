using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using Playnite.SDK;
using Playnite.SDK.Controls;
using Playnite.SDK.Models;

namespace CargoActivity
{
    public class ActivityArchiveControl : PluginUserControl
    {
        private const int BarAreaHeight = 100;
        private const int MiniChartHeight = 40;

        private static readonly object LibraryCacheLock = new object();
        private static List<GameSession> libraryCache;
        private static DateTime libraryCacheUtc = DateTime.MinValue;

        private readonly CargoActivityPlugin plugin;
        private readonly IPlayniteAPI api;
        private readonly ILogger logger = LogManager.GetLogger();

        private CargoActivitySettings settings;
        private ActivitySummary lastSummary;
        private int refreshToken;
        private bool compact;
        private bool eventsHooked;
        private bool built;

        private readonly Grid root = new Grid();
        private readonly TextBlock rangeText = new TextBlock();
        private readonly StackPanel controlsPanel = new StackPanel();
        private readonly WrapPanel kpiPanel = new WrapPanel();
        private readonly Grid barsGrid = new Grid();
        private readonly Border barsHost = new Border();
        private readonly UniformGrid miniGrid = new UniformGrid();
        private readonly WrapPanel footerPanel = new WrapPanel();
        private readonly StackPanel barcodePanel = new StackPanel();

        private Brush accentBrush;
        private Brush textBrush;
        private Brush dimBrush;
        private Brush lineBrush;
        private Brush trackBrush;
        private Brush backgroundBrush;
        private FontFamily displayFont;
        private FontFamily monoFont;

        public ActivityArchiveControl(CargoActivityPlugin plugin, IPlayniteAPI api)
        {
            this.plugin = plugin;
            this.api = api;

            settings = SettingsStore.Load(api.Paths.ExtensionsDataPath);

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
            SizeChanged += OnSizeChanged;
        }

        #region events

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (!built)
            {
                CaptureResources();
                BuildUi();
                built = true;
            }

            if (!eventsHooked)
            {
                plugin.ActivityDataChanged += OnPluginDataChanged;
                eventsHooked = true;
            }

            RefreshAsync();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (eventsHooked)
            {
                plugin.ActivityDataChanged -= OnPluginDataChanged;
                eventsHooked = false;
            }
        }

        private void OnPluginDataChanged()
        {
            lock (LibraryCacheLock)
            {
                libraryCache = null;
            }

            Dispatcher.BeginInvoke(new Action(RefreshAsync));
        }

        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (!built)
            {
                return;
            }

            var isCompact = e.NewSize.Width > 0 && e.NewSize.Width < 660;
            if (isCompact == compact)
            {
                return;
            }

            compact = isCompact;
            Render(lastSummary);
        }

        public override void GameContextChanged(Game oldContext, Game newContext)
        {
            base.GameContextChanged(oldContext, newContext);

            if (settings != null && settings.Scope == 0)
            {
                Dispatcher.BeginInvoke(new Action(RefreshAsync));
            }
        }

        #endregion

        #region ui construction

        private void BuildUi()
        {
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var header = BuildHeader();
            Grid.SetRow(header, 0);
            root.Children.Add(header);

            kpiPanel.Margin = new Thickness(0, 10, 0, 0);
            Grid.SetRow(kpiPanel, 1);
            root.Children.Add(kpiPanel);

            barsHost.Margin = new Thickness(0, 12, 0, 0);
            barsHost.BorderThickness = new Thickness(1);
            barsHost.Padding = new Thickness(0, 6, 0, 6);
            barsHost.Height = 210;
            barsHost.Child = barsGrid;
            Grid.SetRow(barsHost, 2);
            root.Children.Add(barsHost);

            miniGrid.Margin = new Thickness(0, 12, 0, 0);
            Grid.SetRow(miniGrid, 3);
            root.Children.Add(miniGrid);

            footerPanel.Margin = new Thickness(0, 12, 0, 0);
            Grid.SetRow(footerPanel, 4);
            root.Children.Add(footerPanel);

            barcodePanel.Orientation = Orientation.Horizontal;
            Grid.SetRow(barcodePanel, 5);
            root.Children.Add(barcodePanel);

            Content = root;
            MinHeight = 420;
        }

        private FrameworkElement BuildHeader()
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var title = new Border
            {
                Padding = new Thickness(0, 0, 12, 0),
                BorderThickness = new Thickness(0, 0, 1, 0)
            };
            title.Child = MakeText("ACTIVITY ARCHIVE", 11, true, true);
            Grid.SetColumn(title, 0);
            grid.Children.Add(title);

            var subtitle = new Border
            {
                Padding = new Thickness(12, 0, 12, 0),
                BorderThickness = new Thickness(0, 0, 1, 0)
            };
            subtitle.Child = MakeText("DATA VISUALIZATION", 9, false, true);
            Grid.SetColumn(subtitle, 1);
            grid.Children.Add(subtitle);

            var rangeHost = new Border
            {
                Padding = new Thickness(12, 0, 12, 0),
                BorderThickness = new Thickness(0, 0, 1, 0)
            };
            rangeText.FontFamily = monoFont;
            rangeText.FontSize = 10;
            rangeText.VerticalAlignment = VerticalAlignment.Center;
            rangeHost.Child = rangeText;
            Grid.SetColumn(rangeHost, 2);
            grid.Children.Add(rangeHost);

            controlsPanel.Orientation = Orientation.Horizontal;
            controlsPanel.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(controlsPanel, 3);
            grid.Children.Add(controlsPanel);

            return grid;
        }

        #endregion

        #region resourcing

        private void CaptureResources()
        {
            accentBrush = FindBrush("CargoAccentBrush", Color.FromRgb(0x4F, 0xC3, 0xF7));
            textBrush = FindBrush("TextBrush", Color.FromRgb(0xEA, 0xEA, 0xEA));
            dimBrush = FindBrush("CargoDimBrush", Color.FromRgb(0x8C, 0x8C, 0x8C));
            lineBrush = FindBrush("LineBrush", Color.FromRgb(0x33, 0x33, 0x33));
            trackBrush = FindBrush("CargoTickTrackBrush", Color.FromRgb(0x1E, 0x1E, 0x1E));
            backgroundBrush = FindBrush("PanelBrush", Color.FromRgb(0x08, 0x08, 0x0A));

            displayFont = FindFont("CargoActivityDisplayFont", "Segoe UI Black");
            monoFont = FindFont("MonospaceFontFamily", "Consolas");
        }

        private Brush FindBrush(string key, Color fallback)
        {
            try
            {
                var brush = TryFindResource(key) as Brush;
                if (brush != null)
                {
                    return brush;
                }
            }
            catch
            {
            }

            var solid = new SolidColorBrush(fallback);
            solid.Freeze();
            return solid;
        }

        private FontFamily FindFont(string key, string fallback)
        {
            try
            {
                var font = TryFindResource(key) as FontFamily;
                if (font != null)
                {
                    return font;
                }
            }
            catch
            {
            }

            return new FontFamily(fallback);
        }

        #endregion

        #region data

        private void RefreshAsync()
        {
            if (!IsLoaded)
            {
                return;
            }

            var token = ++refreshToken;
            var game = GameContext;
            var scope = settings.Scope;
            var range = settings.RangeDays;
            var extensionsRoot = api.Paths.ExtensionsDataPath;

            Task.Run(() =>
            {
                try
                {
                    var folder = GameActivityReader.GetDataFolder(extensionsRoot);
                    if (!GameActivityReader.IsAvailable(extensionsRoot))
                    {
                        return null;
                    }

                    List<GameSession> sessions;
                    if (scope == 1)
                    {
                        sessions = ReadLibraryCached(folder);
                    }
                    else
                    {
                        if (game == null)
                        {
                            return ActivityCalculator.Build(
                                new List<GameSession>(),
                                range,
                                scope,
                                false,
                                DateTime.Now);
                        }

                        sessions = GameActivityReader.ReadGame(folder, game.Id);
                    }

                    return ActivityCalculator.Build(
                        sessions,
                        range,
                        scope,
                        game != null,
                        DateTime.Now);
                }
                catch (Exception ex)
                {
                    logger.Error(ex, "CargoActivity: failed to compute activity data.");
                    return null;
                }
            }).ContinueWith(task =>
            {
                if (token != refreshToken)
                {
                    return;
                }

                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (token == refreshToken)
                    {
                        Render(task.Result);
                    }
                }));
            });
        }

        private static List<GameSession> ReadLibraryCached(string folder)
        {
            lock (LibraryCacheLock)
            {
                if (libraryCache != null && (DateTime.UtcNow - libraryCacheUtc).TotalSeconds < 60)
                {
                    return libraryCache;
                }
            }

            var sessions = GameActivityReader.ReadAll(folder);

            lock (LibraryCacheLock)
            {
                libraryCache = sessions;
                libraryCacheUtc = DateTime.UtcNow;
            }

            return sessions;
        }

        #endregion

        #region rendering

        private void Render(ActivitySummary summary)
        {
            lastSummary = summary;
            CaptureResources();

            barsHost.BorderBrush = lineBrush;
            barsHost.Background = WithOpacity(backgroundBrush, 0.55);

            BuildControls();

            if (summary == null)
            {
                rangeText.Text = "--/--/---- - --/--/----";
                rangeText.Foreground = dimBrush;
                kpiPanel.Children.Clear();
                miniGrid.Children.Clear();
                footerPanel.Children.Clear();
                barcodePanel.Children.Clear();
                ShowBarsMessage("GAME ACTIVITY DATA NOT FOUND");
                return;
            }

            rangeText.Text = string.Format(
                CultureInfo.InvariantCulture,
                "{0:dd/MM/yyyy} - {1:dd/MM/yyyy}",
                summary.StartDate,
                summary.EndDate);
            rangeText.Foreground = textBrush;

            BuildKpis(summary);
            BuildBars(summary);
            BuildMiniCharts(summary);
            BuildFooter(summary);
        }

        private void ShowBarsMessage(string message)
        {
            barsGrid.Children.Clear();
            barsGrid.ColumnDefinitions.Clear();
            barsGrid.Children.Add(new TextBlock
            {
                Text = message,
                FontFamily = monoFont,
                FontSize = 10,
                Foreground = dimBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(8, 24, 8, 24)
            });
        }

        private void BuildControls()
        {
            controlsPanel.Children.Clear();

            controlsPanel.Children.Add(MakeChip("GAME", settings.Scope == 0, delegate
            {
                settings.Scope = 0;
                SettingsStore.Save(api.Paths.ExtensionsDataPath, settings);
                RefreshAsync();
            }));

            controlsPanel.Children.Add(MakeChip("LIBRARY", settings.Scope == 1, delegate
            {
                settings.Scope = 1;
                SettingsStore.Save(api.Paths.ExtensionsDataPath, settings);
                RefreshAsync();
            }));

            controlsPanel.Children.Add(new Border { Width = 8 });

            controlsPanel.Children.Add(MakeChip("7", settings.RangeDays == 7, delegate
            {
                settings.RangeDays = 7;
                SettingsStore.Save(api.Paths.ExtensionsDataPath, settings);
                RefreshAsync();
            }));

            controlsPanel.Children.Add(MakeChip("30", settings.RangeDays == 30, delegate
            {
                settings.RangeDays = 30;
                SettingsStore.Save(api.Paths.ExtensionsDataPath, settings);
                RefreshAsync();
            }));

            controlsPanel.Children.Add(MakeChip("90", settings.RangeDays == 90, delegate
            {
                settings.RangeDays = 90;
                SettingsStore.Save(api.Paths.ExtensionsDataPath, settings);
                RefreshAsync();
            }));
        }

        private Border MakeChip(string text, bool active, Action onClick)
        {
            var border = new Border
            {
                Padding = new Thickness(6, 2, 6, 2),
                Margin = new Thickness(0, 0, 3, 0),
                BorderThickness = new Thickness(1),
                BorderBrush = active ? accentBrush : lineBrush,
                Background = active ? accentBrush : Brushes.Transparent,
                Cursor = System.Windows.Input.Cursors.Hand
            };

            var label = new TextBlock
            {
                Text = text,
                FontFamily = monoFont,
                FontSize = 9,
                FontWeight = FontWeights.SemiBold,
                Foreground = active ? Brushes.Black : textBrush
            };

            border.Child = label;
            border.MouseLeftButtonUp += delegate { onClick(); };
            return border;
        }

        private void BuildKpis(ActivitySummary summary)
        {
            kpiPanel.Children.Clear();

            kpiPanel.Children.Add(KpiBlock(
                Duration(summary.TotalMinutes),
                "TOTAL PLAYTIME",
                true));

            kpiPanel.Children.Add(KpiBlock(
                string.Format(CultureInfo.InvariantCulture, "{0} DAYS", summary.ActiveDays) +
                "\n" + string.Format(CultureInfo.InvariantCulture, "{0} TOTAL", summary.TotalDays),
                "ACTIVE DAYS",
                false));

            kpiPanel.Children.Add(KpiBlock(
                Duration(summary.AverageMinutes),
                "DAILY AVERAGE",
                false));

            kpiPanel.Children.Add(KpiBlock(
                summary.MostActiveDate.HasValue
                    ? Duration(summary.MostActiveMinutes) + "\n" + summary.MostActiveDate.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
                    : "--",
                "MOST ACTIVE ON",
                false));

            kpiPanel.Children.Add(KpiBlock(
                string.Format(CultureInfo.InvariantCulture, "{0} DAYS", summary.StreakDays),
                "CURRENT STREAK",
                false));
        }

        private FrameworkElement KpiBlock(string value, string label, bool accent)
        {
            var border = new Border
            {
                Padding = new Thickness(10, 6, 12, 6),
                Margin = new Thickness(0, 0, 0, 6),
                BorderThickness = new Thickness(0, 0, 1, 0),
                BorderBrush = lineBrush,
                Background = accent ? accentBrush : Brushes.Transparent,
                MinWidth = accent ? 190 : 110
            };

            var panel = new StackPanel();
            var valueText = new TextBlock
            {
                Text = value,
                FontFamily = displayFont,
                FontSize = accent ? 34 : 22,
                Foreground = accent ? Brushes.Black : textBrush,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = accent ? 38 : 26
            };

            var labelText = new TextBlock
            {
                Text = label,
                FontFamily = monoFont,
                FontSize = 8,
                Margin = new Thickness(0, 2, 0, 0),
                Foreground = accent ? Brushes.Black : dimBrush
            };

            panel.Children.Add(valueText);
            panel.Children.Add(labelText);
            border.Child = panel;
            return border;
        }

        private void BuildBars(ActivitySummary summary)
        {
            barsGrid.Children.Clear();
            barsGrid.ColumnDefinitions.Clear();

            if (summary.TotalDays == 0)
            {
                ShowBarsMessage("NO ACTIVITY IN THIS RANGE");
                return;
            }

            var segments = BuildSegments(summary.Minutes);
            var width = barsGrid.ActualWidth > 0 ? barsGrid.ActualWidth : ActualWidth;
            if (width <= 0)
            {
                width = 800;
            }

            var dayWidth = width / Math.Max(1, summary.TotalDays);
            var showLabels = dayWidth >= 20 && summary.TotalDays <= 45;
            var showMinutes = dayWidth >= 14;
            var narrowMinutes = dayWidth < 30;

            for (var i = 0; i < segments.Count; i++)
            {
                var segment = segments[i];
                barsGrid.ColumnDefinitions.Add(new ColumnDefinition
                {
                    Width = new GridLength(segment.Length, GridUnitType.Star)
                });

                var host = new Border
                {
                    BorderThickness = new Thickness(1, 0, 0, 0),
                    BorderBrush = WithOpacity(lineBrush, 0.6),
                    Padding = new Thickness(1, 0, 1, 0)
                };

                if (segment.IsGap)
                {
                    host.Background = new SolidColorBrush(Color.FromRgb(0x04, 0x04, 0x05));
                    host.Child = new TextBlock
                    {
                        Text = "0h 00m\n// NO ACTIVITY",
                        FontFamily = monoFont,
                        FontSize = 8,
                        Foreground = dimBrush,
                        TextAlignment = TextAlignment.Center,
                        TextWrapping = TextWrapping.Wrap,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                }
                else
                {
                    host.Child = BuildDayColumn(
                        summary,
                        segment.Start,
                        showLabels,
                        showMinutes,
                        narrowMinutes);
                }

                Grid.SetColumn(host, i);
                barsGrid.Children.Add(host);
            }
        }

        private FrameworkElement BuildDayColumn(
            ActivitySummary summary,
            int dayIndex,
            bool showLabel,
            bool showMinutes,
            bool narrowMinutes)
        {
            var day = summary.StartDate.AddDays(dayIndex);
            var minutes = summary.Minutes[dayIndex];
            var max = 1.0;

            for (var i = 0; i < summary.Minutes.Length; i++)
            {
                if (summary.Minutes[i] > max)
                {
                    max = summary.Minutes[i];
                }
            }

            var column = new Grid();
            column.ClipToBounds = true;
            column.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            column.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            column.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            if (showLabel)
            {
                var dateHost = new Grid
                {
                    Height = 50,
                    ClipToBounds = true
                };
                dateHost.Children.Add(new TextBlock
                {
                    Text = day.ToString("dd/MM", CultureInfo.InvariantCulture),
                    FontFamily = monoFont,
                    FontSize = 9,
                    Foreground = dimBrush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    LayoutTransform = new RotateTransform(-90)
                });
                Grid.SetRow(dateHost, 0);
                column.Children.Add(dateHost);
            }

            var barHost = new Grid
            {
                Margin = new Thickness(0, 2, 0, 2),
                VerticalAlignment = VerticalAlignment.Stretch
            };

            var ratio = minutes <= 0.5 ? 0 : Math.Min(1.0, minutes / max);
            var bar = new Rectangle
            {
                Fill = minutes <= 0.5 ? trackBrush : accentBrush,
                VerticalAlignment = VerticalAlignment.Bottom,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Height = minutes <= 0.5 ? 2 : Math.Max(3, ratio * BarAreaHeight),
                RadiusX = 0,
                RadiusY = 0,
                Opacity = minutes <= 0.5 ? 0.7 : 1.0
            };

            barHost.Children.Add(bar);
            Grid.SetRow(barHost, 1);
            column.Children.Add(barHost);

            if (showMinutes)
            {
                var text = minutes <= 0.5 ? "0h 00m" : Duration(minutes);
                var color = minutes <= 0.5 ? dimBrush : textBrush;

                if (narrowMinutes)
                {
                    var host = new Grid
                    {
                        Height = 40,
                        ClipToBounds = true
                    };
                    host.Children.Add(new TextBlock
                    {
                        Text = text,
                        FontFamily = monoFont,
                        FontSize = 8,
                        Foreground = color,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        LayoutTransform = new RotateTransform(-90)
                    });
                    Grid.SetRow(host, 2);
                    column.Children.Add(host);
                }
                else
                {
                    var label = new TextBlock
                    {
                        Text = text,
                        FontFamily = monoFont,
                        FontSize = 8,
                        Foreground = color,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 2, 0, 0)
                    };
                    Grid.SetRow(label, 2);
                    column.Children.Add(label);
                }
            }

            return column;
        }

        private sealed class BarSegment
        {
            public int Start { get; set; }
            public int Length { get; set; }
            public bool IsGap { get; set; }
        }

        private static List<BarSegment> BuildSegments(double[] minutes)
        {
            var result = new List<BarSegment>();
            var i = 0;

            while (i < minutes.Length)
            {
                if (minutes[i] <= 0.5)
                {
                    var end = i;
                    while (end < minutes.Length && minutes[end] <= 0.5)
                    {
                        end++;
                    }

                    if (end - i >= 2)
                    {
                        result.Add(new BarSegment { Start = i, Length = end - i, IsGap = true });
                        i = end;
                        continue;
                    }
                }

                result.Add(new BarSegment { Start = i, Length = 1, IsGap = false });
                i++;
            }

            return result;
        }

        private void BuildMiniCharts(ActivitySummary summary)
        {
            miniGrid.Children.Clear();
            miniGrid.Columns = compact ? 1 : 2;
            miniGrid.Rows = compact ? 2 : 1;
            miniGrid.Margin = new Thickness(0, 12, 0, 0);

            miniGrid.Children.Add(BuildWeeklyChart(summary));
            miniGrid.Children.Add(BuildPeakChart(summary));
        }

        private FrameworkElement BuildWeeklyChart(ActivitySummary summary)
        {
            var panel = new StackPanel();
            panel.Children.Add(MiniTitle("WEEKLY VOLUMES"));

            var chart = new Grid { Height = MiniChartHeight + 40 };
            chart.ColumnDefinitions.Add(new ColumnDefinition());
            chart.ColumnDefinitions.Add(new ColumnDefinition());

            chart.Children.Add(WeekBar("WEEK 1", summary.PreviousWeekMinutes, 0));
            chart.Children.Add(WeekBar("WEEK 2", summary.CurrentWeekMinutes, 1));

            panel.Children.Add(chart);
            return Frame(panel);
        }

        private FrameworkElement WeekBar(string label, double minutes, int column)
        {
            var max = Math.Max(
                Math.Max(lastSummary != null ? lastSummary.PreviousWeekMinutes : 0, lastSummary != null ? lastSummary.CurrentWeekMinutes : 0),
                1);

            var stack = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Bottom,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(8, 0, 8, 0)
            };

            var bar = new Rectangle
            {
                Fill = accentBrush,
                Width = 26,
                Height = Math.Max(2, Math.Min(1.0, minutes / max) * MiniChartHeight),
                VerticalAlignment = VerticalAlignment.Bottom,
                HorizontalAlignment = HorizontalAlignment.Left
            };

            stack.Children.Add(new TextBlock
            {
                Text = Duration(minutes),
                FontFamily = monoFont,
                FontSize = 9,
                Foreground = textBrush,
                Margin = new Thickness(0, 0, 0, 3)
            });
            stack.Children.Add(bar);
            stack.Children.Add(new TextBlock
            {
                Text = label,
                FontFamily = monoFont,
                FontSize = 8,
                Foreground = dimBrush,
                Margin = new Thickness(0, 3, 0, 0)
            });

            Grid.SetColumn(stack, column);
            return stack;
        }

        private FrameworkElement BuildPeakChart(ActivitySummary summary)
        {
            var panel = new StackPanel();
            panel.Children.Add(MiniTitle("PEAK DISTRIBUTION PATTERNS"));

            var checker = new Border
            {
                Height = MiniChartHeight + 40,
                Background = BuildCheckerBrush(),
                Padding = new Thickness(4)
            };

            var bars = new UniformGrid
            {
                Rows = 1,
                Columns = 24
            };

            var max = 1.0;
            for (var i = 0; i < summary.PeakMinutesByHour.Length; i++)
            {
                if (summary.PeakMinutesByHour[i] > max)
                {
                    max = summary.PeakMinutesByHour[i];
                }
            }

            for (var i = 0; i < summary.PeakMinutesByHour.Length; i++)
            {
                var value = summary.PeakMinutesByHour[i];
                var host = new Grid { Margin = new Thickness(1, 0, 1, 0) };
                host.Children.Add(new Rectangle
                {
                    Fill = accentBrush,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    Height = Math.Max(1, (value / max) * MiniChartHeight),
                    Opacity = value > 0 ? 1.0 : 0.25
                });
                bars.Children.Add(host);
            }

            checker.Child = bars;
            panel.Children.Add(checker);
            return Frame(panel);
        }

        private FrameworkElement Frame(StackPanel content)
        {
            var border = new Border
            {
                BorderBrush = lineBrush,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 6, 8, 8),
                Margin = new Thickness(0, 0, compact ? 0 : 6, compact ? 6 : 0)
            };

            border.Child = content;
            return border;
        }

        private TextBlock MiniTitle(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontFamily = monoFont,
                FontSize = 8,
                Foreground = accentBrush,
                Margin = new Thickness(0, 0, 0, 6)
            };
        }

        private void BuildFooter(ActivitySummary summary)
        {
            footerPanel.Children.Clear();

            footerPanel.Children.Add(FooterItem("DATA SOURCE", "GAME ACTIVITY"));
            footerPanel.Children.Add(FooterItem(
                "TIME RANGE",
                string.Format(
                    CultureInfo.InvariantCulture,
                    "{0:dd/MM/yyyy} > {1:dd/MM/yyyy}",
                    summary.StartDate,
                    summary.EndDate)));
            footerPanel.Children.Add(FooterItem(
                "LAST UPDATE",
                summary.LastSession.HasValue
                    ? summary.LastSession.Value.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)
                    : "--"));
            footerPanel.Children.Add(FooterItem(
                "TOTAL RECORDS",
                string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} DAYS // {1} MIN",
                    summary.TotalDays,
                    (int)Math.Round(summary.TotalMinutes))));

            barcodePanel.Children.Clear();
            barcodePanel.Orientation = Orientation.Horizontal;
            barcodePanel.Margin = new Thickness(0, 8, 0, 0);

            var seed = (int)(summary.TotalMinutes * 31) ^ summary.ActiveDays ^ 0x08;
            barcodePanel.Children.Add(BuildBarcode(seed));
            var spacer = new Border { Width = 12 };
            barcodePanel.Children.Add(spacer);
            barcodePanel.Children.Add(new TextBlock
            {
                Text = "SERIAL 0x08 // CARGO ACTIVITY",
                FontFamily = monoFont,
                FontSize = 7,
                Foreground = dimBrush,
                VerticalAlignment = VerticalAlignment.Center
            });
        }

        private FrameworkElement FooterItem(string label, string value)
        {
            var panel = new StackPanel
            {
                Margin = new Thickness(0, 0, 18, 4)
            };

            panel.Children.Add(new TextBlock
            {
                Text = label,
                FontFamily = monoFont,
                FontSize = 7,
                Foreground = dimBrush
            });
            panel.Children.Add(new TextBlock
            {
                Text = value,
                FontFamily = monoFont,
                FontSize = 9,
                Foreground = textBrush
            });

            return panel;
        }

        private FrameworkElement BuildBarcode(int seed)
        {
            var random = new Random(seed);
            var panel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Height = 20,
                Margin = new Thickness(0, 0, 8, 0)
            };

            for (var i = 0; i < 46; i++)
            {
                var filled = random.Next(0, 3) != 0;
                panel.Children.Add(new Rectangle
                {
                    Width = random.Next(1, 4),
                    Height = 20,
                    Fill = filled ? textBrush : Brushes.Transparent,
                    Margin = new Thickness(0, 0, 1, 0),
                    Opacity = filled ? 0.8 : 0
                });
            }

            return panel;
        }

        private DrawingBrush BuildCheckerBrush()
        {
            var drawing = new DrawingGroup();
            drawing.Children.Add(new GeometryDrawing(WithOpacity(textBrush, 0.035), null, new RectangleGeometry(new Rect(0, 0, 8, 8))));
            drawing.Children.Add(new GeometryDrawing(WithOpacity(textBrush, 0.12), null, new RectangleGeometry(new Rect(0, 0, 4, 4))));
            drawing.Children.Add(new GeometryDrawing(WithOpacity(textBrush, 0.12), null, new RectangleGeometry(new Rect(4, 4, 4, 4))));

            var brush = new DrawingBrush(drawing)
            {
                TileMode = TileMode.Tile,
                Viewport = new Rect(0, 0, 8, 8),
                ViewportUnits = BrushMappingMode.Absolute,
                Stretch = Stretch.None
            };

            brush.Freeze();
            return brush;
        }

        private static Brush WithOpacity(Brush source, double opacity)
        {
            var solid = source as SolidColorBrush;
            if (solid != null)
            {
                var copy = new SolidColorBrush(solid.Color) { Opacity = opacity };
                copy.Freeze();
                return copy;
            }

            if (source != null && source.CanFreeze)
            {
                var clone = source.Clone();
                clone.Opacity = opacity;
                clone.Freeze();
                return clone;
            }

            return source ?? Brushes.Transparent;
        }

        private TextBlock MakeText(string text, double size, bool bold, bool mono)
        {
            return new TextBlock
            {
                Text = text,
                FontFamily = mono ? monoFont : displayFont,
                FontSize = size,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                Foreground = textBrush,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        private static string Duration(double minutes)
        {
            if (double.IsNaN(minutes) || double.IsInfinity(minutes) || minutes <= 0)
            {
                return "0h 00m";
            }

            var total = (int)Math.Round(minutes);
            var hours = total / 60;
            var rest = total % 60;
            return string.Format(CultureInfo.InvariantCulture, "{0}h {1:00}m", hours, rest);
        }

        #endregion
    }
}
