using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Playnite.SDK;
using Playnite.SDK.Controls;
using Playnite.SDK.Models;

namespace CargoActivity
{
    public class DetailsCardControl : PluginUserControl
    {
        private readonly IPlayniteAPI api;
        private readonly ILogger logger = LogManager.GetLogger();
        private readonly StackPanel content = new StackPanel();

        private FontFamily displayFont;
        private FontFamily monoFont;
        private Brush accentBrush;
        private Brush textBrush;
        private Brush dimBrush;
        private Brush lineBrush;
        private Brush backgroundBrush;
        private bool built;

        public DetailsCardControl(CargoActivityPlugin plugin, IPlayniteAPI api)
        {
            this.api = api;

            var card = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x05, 0x05, 0x07)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(0),
                Child = content
            };

            Content = card;
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (!built)
            {
                CaptureResources();
                built = true;
            }

            Build();
        }

        public override void GameContextChanged(Game oldContext, Game newContext)
        {
            base.GameContextChanged(oldContext, newContext);

            if (built)
            {
                Build();
            }
        }

        private void CaptureResources()
        {
            displayFont = FindFont("CargoActivityDisplayFont", "Segoe UI Black");
            monoFont = FindFont("MonospaceFontFamily", "Consolas");
            accentBrush = FindBrush("CargoAccentBrush", Color.FromRgb(0x4F, 0xC3, 0xF7));
            textBrush = FindBrush("TextBrush", Color.FromRgb(0xEA, 0xEA, 0xEA));
            dimBrush = FindBrush("CargoDimBrush", Color.FromRgb(0x8C, 0x8C, 0x8C));
            lineBrush = FindBrush("LineBrush", Color.FromRgb(0x33, 0x33, 0x33));
            backgroundBrush = FindBrush("PanelBrush", Color.FromRgb(0x05, 0x05, 0x07));

            if (Content is Border border)
            {
                border.BorderBrush = lineBrush;
                border.Background = backgroundBrush;
            }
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

        private void Build()
        {
            try
            {
                CaptureResources();
                content.Children.Clear();

                var game = GameContext;
                var code = NameCode(game);
                var number = Number(game);
                var fullCode = code + "-" + Year(game) + "-" + PlatformCode(game);

                content.Children.Add(BuildHeader(number));
                content.Children.Add(BuildTitle(game));
                content.Children.Add(BuildAccent(fullCode));
                content.Children.Add(BuildPairs(game));
                content.Children.Add(BuildCategory(game));
                content.Children.Add(BuildInstall(game));
                content.Children.Add(BuildLowerFields(game));
                content.Children.Add(BuildFooter(code, number));
            }
            catch (Exception ex)
            {
                logger.Error(ex, "CargoActivity: details card build failed.");
            }
        }

        #region sections

        private FrameworkElement BuildHeader(string number)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            grid.Children.Add(Label("ARCHIVE SYSTEM v4.09", 7, dimBrush));
            var collection = Label("COLLECTION #" + number, 7, textBrush);
            collection.HorizontalAlignment = HorizontalAlignment.Center;
            Grid.SetColumn(collection, 1);
            grid.Children.Add(collection);
            var vol = Label("VOL.04_SPEC_CLASSIF", 7, dimBrush);
            Grid.SetColumn(vol, 2);
            grid.Children.Add(vol);

            return new Border
            {
                BorderBrush = lineBrush,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(6, 4, 6, 4),
                Child = grid
            };
        }

        private FrameworkElement BuildTitle(Game game)
        {
            var title = new TextBlock
            {
                Text = game != null ? game.Name : "--",
                FontFamily = displayFont,
                FontSize = 38,
                Foreground = textBrush,
                TextWrapping = TextWrapping.NoWrap
            };

            var viewbox = new Viewbox
            {
                Stretch = Stretch.Uniform,
                StretchDirection = StretchDirection.DownOnly,
                MaxHeight = 72,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Child = title
            };

            return new Border
            {
                Padding = new Thickness(6, 6, 6, 2),
                Child = viewbox
            };
        }

        private FrameworkElement BuildAccent(string code)
        {
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock
            {
                Text = code,
                FontFamily = displayFont,
                FontSize = 26,
                Foreground = Brushes.Black,
                TextAlignment = TextAlignment.Right
            });
            panel.Children.Add(new TextBlock
            {
                Text = "DATA_FILE // GAME_ARCHIVE_ID",
                FontFamily = monoFont,
                FontSize = 7,
                Foreground = new SolidColorBrush(Color.FromArgb(0xCC, 0, 0, 0))
            });

            return new Border
            {
                Background = accentBrush,
                Padding = new Thickness(6, 3, 6, 5),
                Child = panel
            };
        }

        private FrameworkElement BuildPairs(Game game)
        {
            var stack = new StackPanel { Margin = new Thickness(6, 6, 6, 0) };
            stack.Children.Add(Pair(
                "DEVELOPER", Names(game != null ? game.Developers : null),
                "PUBLISHER", Names(game != null ? game.Publishers : null)));
            stack.Children.Add(Pair(
                "LAUNCH_DATE", Year(game),
                "PLATFORM", FirstName(game != null ? game.Platforms : null)));
            return stack;
        }

        private FrameworkElement Pair(string leftLabel, string leftValue, string rightLabel, string rightValue)
        {
            var grid = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            grid.Children.Add(Field(leftLabel, leftValue, 0));
            var divider = new Rectangle { Fill = lineBrush, Width = 1 };
            Grid.SetColumn(divider, 1);
            grid.Children.Add(divider);
            var right = Field(rightLabel, rightValue, 2);
            right.Margin = new Thickness(6, 0, 0, 0);
            grid.Children.Add(right);

            return grid;
        }

        private FrameworkElement Field(string label, string value, int column)
        {
            var panel = new StackPanel();
            panel.Children.Add(Label(label, 8, dimBrush));
            panel.Children.Add(new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(value) ? "--" : value,
                FontFamily = displayFont,
                FontSize = 17,
                Foreground = textBrush,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 1, 0, 2)
            });
            panel.Children.Add(new Rectangle { Height = 1, Fill = accentBrush, HorizontalAlignment = HorizontalAlignment.Left, Width = 44 });

            Grid.SetColumn(panel, column);
            return panel;
        }

        private FrameworkElement BuildCategory(Game game)
        {
            var panel = new StackPanel { Margin = new Thickness(6, 2, 6, 0) };
            panel.Children.Add(Label("CATEGORY", 8, dimBrush));
            panel.Children.Add(new TextBlock
            {
                Text = Names(game != null ? game.Genres : null),
                FontFamily = displayFont,
                FontSize = 17,
                Foreground = textBrush,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 1, 0, 3)
            });
            panel.Children.Add(new Rectangle { Height = 1, Fill = accentBrush, HorizontalAlignment = HorizontalAlignment.Left, Width = 44 });
            return panel;
        }

        private FrameworkElement BuildInstall(Game game)
        {
            var stack = new StackPanel { Margin = new Thickness(6, 6, 6, 0) };
            stack.Children.Add(Box("INSTALL_SIZE", InstallSize(game), 22, accentBrush, true));
            stack.Children.Add(Box("DIRECTORY", game != null && !string.IsNullOrWhiteSpace(game.InstallDirectory) ? game.InstallDirectory : "--", 9, textBrush, false));
            return stack;
        }

        private FrameworkElement Box(string label, string value, double size, Brush brush, bool brackets)
        {
            var panel = new StackPanel();
            panel.Children.Add(Label(label, 8, dimBrush));
            panel.Children.Add(new TextBlock
            {
                Text = brackets ? "[ " + value + " ]" : value,
                FontFamily = brackets ? displayFont : monoFont,
                FontSize = size,
                Foreground = brush,
                TextWrapping = brackets ? TextWrapping.NoWrap : TextWrapping.Wrap,
                MaxHeight = brackets ? 26 : 34,
                Margin = new Thickness(0, 1, 0, 0)
            });

            return new Border
            {
                BorderBrush = lineBrush,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(6, 4, 6, 4),
                Margin = new Thickness(0, 0, 0, 4),
                Child = panel
            };
        }

        private FrameworkElement BuildLowerFields(Game game)
        {
            var grid = new Grid { Margin = new Thickness(6, 4, 6, 0) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            grid.Children.Add(Field("LIB_SOURCE", LibrarySource(game), 0));

            var age = Field("AGE_RATING", AgeRating(game), 2);
            age.Margin = new Thickness(6, 0, 0, 0);
            grid.Children.Add(age);

            var score = new StackPanel { Margin = new Thickness(6, 6, 0, 0) };
            score.Children.Add(Label("COM_SCORE", 8, dimBrush));
            var scoreRow = new StackPanel { Orientation = Orientation.Horizontal };
            scoreRow.Children.Add(new TextBlock
            {
                Text = game != null && game.CommunityScore.HasValue ? game.CommunityScore.Value.ToString(CultureInfo.InvariantCulture) : "--",
                FontFamily = displayFont,
                FontSize = 18,
                Foreground = textBrush,
                Margin = new Thickness(0, 0, 5, 0)
            });
            scoreRow.Children.Add(new TextBlock
            {
                Text = Stars(game != null ? game.CommunityScore : null),
                FontFamily = displayFont,
                FontSize = 15,
                Foreground = accentBrush,
                VerticalAlignment = VerticalAlignment.Center
            });
            score.Children.Add(scoreRow);

            return new StackPanel { Children = { grid, score } };
        }

        private FrameworkElement BuildFooter(string code, string number)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };

            panel.Children.Add(new Border
            {
                BorderBrush = lineBrush,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Margin = new Thickness(6, 0, 6, 4)
            });

            panel.Children.Add(new TextBlock
            {
                Text = "ARC_SYS_" + number + "_" + code,
                FontFamily = displayFont,
                FontSize = 18,
                Foreground = textBrush,
                Margin = new Thickness(6, 0, 6, 3)
            });

            panel.Children.Add(Barcode(code));

            panel.Children.Add(new TextBlock
            {
                Text = "CLASSIFICATION // PUBLIC_DATA_012",
                FontFamily = monoFont,
                FontSize = 7,
                Foreground = dimBrush,
                Margin = new Thickness(6, 3, 6, 6)
            });

            return panel;
        }

        private FrameworkElement Barcode(string seed)
        {
            var random = new Random(seed != null ? seed.GetHashCode() : 0);
            var panel = new StackPanel { Orientation = Orientation.Horizontal, Height = 14, Margin = new Thickness(6, 0, 6, 0) };

            for (var i = 0; i < 34; i++)
            {
                panel.Children.Add(new Rectangle
                {
                    Width = random.Next(1, 4),
                    Height = 14,
                    Fill = textBrush,
                    Margin = new Thickness(0, 0, 1, 0)
                });
            }

            return panel;
        }

        #endregion

        #region values

        private TextBlock Label(string text, double size, Brush brush)
        {
            return new TextBlock
            {
                Text = text,
                FontFamily = monoFont,
                FontSize = size,
                Foreground = brush
            };
        }

        private static string Names(IEnumerable<DatabaseObject> items)
        {
            if (items == null)
            {
                return "--";
            }

            var names = items.Where(a => a != null && !string.IsNullOrWhiteSpace(a.Name)).Select(a => a.Name.ToUpperInvariant()).ToList();
            return names.Count == 0 ? "--" : string.Join(" / ", names);
        }

        private static string FirstName(IEnumerable<DatabaseObject> items)
        {
            if (items == null)
            {
                return "--";
            }

            var first = items.FirstOrDefault(a => a != null && !string.IsNullOrWhiteSpace(a.Name));
            return first == null ? "--" : first.Name.ToUpperInvariant();
        }

        private static string Year(Game game)
        {
            if (game == null || !game.ReleaseDate.HasValue || game.ReleaseDate.Value.Year <= 0)
            {
                return "--";
            }

            return game.ReleaseDate.Value.Year.ToString("0000", CultureInfo.InvariantCulture);
        }

        private static string InstallSize(Game game)
        {
            if (game == null || !game.InstallSize.HasValue || game.InstallSize.Value == 0)
            {
                return "--";
            }

            var gb = game.InstallSize.Value / 1073741824.0;
            return gb.ToString("0.000", CultureInfo.InvariantCulture) + " GB";
        }

        private static string LibrarySource(Game game)
        {
            var source = game != null && game.Source != null ? game.Source.Name : null;
            if (string.IsNullOrWhiteSpace(source))
            {
                return "--";
            }

            return source.ToUpperInvariant().Replace(" ", "_") + "_LIB";
        }

        private static string AgeRating(Game game)
        {
            if (game == null || game.AgeRatings == null || game.AgeRatings.Count == 0)
            {
                return "--";
            }

            var rating = game.AgeRatings.FirstOrDefault(a => a != null && !string.IsNullOrWhiteSpace(a.Name));
            return rating == null ? "--" : rating.Name.ToUpperInvariant();
        }

        private static string Stars(int? score)
        {
            if (!score.HasValue)
            {
                return "-----";
            }

            var filled = (int)Math.Round(Math.Max(0, Math.Min(100, score.Value)) / 20.0);
            return new string('★', filled) + new string('☆', 5 - filled);
        }

        private static string NameCode(Game game)
        {
            if (game == null || string.IsNullOrWhiteSpace(game.Name))
            {
                return "UNK";
            }

            var letters = game.Name.Where(char.IsLetter).ToList();
            var consonants = letters.Where(c => !"AEIOU".Contains(char.ToUpperInvariant(c))).ToList();
            var source = consonants.Count >= 3 ? consonants : letters;
            var code = new string(source.Take(3).ToArray()).ToUpperInvariant();
            return code.Length == 0 ? "UNK" : code;
        }

        private static string PlatformCode(Game game)
        {
            if (game == null || game.Platforms == null || game.Platforms.Count == 0)
            {
                return "UNK";
            }

            var name = game.Platforms[0].Name;
            if (string.IsNullOrWhiteSpace(name))
            {
                return "UNK";
            }

            if (name.IndexOf("PC", StringComparison.OrdinalIgnoreCase) >= 0) return "PC";
            if (name.IndexOf("PlayStation 5", StringComparison.OrdinalIgnoreCase) >= 0) return "PS5";
            if (name.IndexOf("PlayStation 4", StringComparison.OrdinalIgnoreCase) >= 0) return "PS4";
            if (name.IndexOf("Xbox Series", StringComparison.OrdinalIgnoreCase) >= 0) return "XSX";
            if (name.IndexOf("Xbox One", StringComparison.OrdinalIgnoreCase) >= 0) return "XB1";
            if (name.IndexOf("Switch", StringComparison.OrdinalIgnoreCase) >= 0) return "NSW";

            var chars = name.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray();
            return chars.Length == 0 ? "UNK" : new string(chars.Take(3).ToArray());
        }

        private static string Number(Game game)
        {
            if (game == null)
            {
                return "0000";
            }

            unchecked
            {
                var hash = 2166136261u;
                foreach (var b in game.Id.ToByteArray())
                {
                    hash ^= b;
                    hash *= 16777619u;
                }

                return (hash % 10000u).ToString("0000", CultureInfo.InvariantCulture);
            }
        }

        #endregion
    }
}
