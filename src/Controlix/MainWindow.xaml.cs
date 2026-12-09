using System.IO;
using System.Diagnostics;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Controlix.Models;
using Controlix.Services;

namespace Controlix;

public partial class MainWindow : Window
{
    private readonly UserSettings _userSettings = UserSettings.Load();
    private readonly TweakService _tweakService = new();
    private readonly ObservableCollection<UIElement> _favoriteTiles = new();
    private string? _selectedCategory;
    private Point _dragStartPoint;
    private Point _dragGrabOffset;
    private Grid? _dragSourceTile;
    private FavoriteTileAdorner? _favoriteTileAdorner;
    private AdornerLayer? _favoriteAdornerLayer;
    private DispatcherTimer? _favoriteAnimationTimer;
    private readonly List<(FrameworkElement Tile, TranslateTransform Transform)> _activeFavoriteTransforms = new();

    private static readonly Brush IconBlue = new SolidColorBrush(Color.FromRgb(37, 99, 235));
    private static readonly Brush TextDark = new SolidColorBrush(Color.FromRgb(23, 32, 51));
    private static readonly Brush Muted = new SolidColorBrush(Color.FromRgb(100, 116, 139));
    private static readonly Brush FavoriteYellow = new SolidColorBrush(Color.FromRgb(245, 181, 35));

    public MainWindow()
    {
        InitializeComponent();
        FavoritesList.ItemsSource = _favoriteTiles;
        LoadSidebarMascot();
        BuildCategories();
        RefreshView();
    }

    private void BuildCategories()
    {
        var categories = SettingsCatalog.All.Select(x => x.Category)
            .Distinct().OrderBy(x => x).ToList();

        foreach (var category in categories)
        {
            var glyph = new TextBlock
            {
                Text = CategoryGlyph(category),
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                FontSize = 16,
                Width = 25,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = new SolidColorBrush(Color.FromRgb(147, 197, 253))
            };
            var label = new TextBlock
            {
                Text = category,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = new SolidColorBrush(Color.FromRgb(203, 213, 225))
            };
            var content = new StackPanel { Orientation = Orientation.Horizontal, Children = { glyph, label } };
            var button = new Button
            {
                Content = content,
                Tag = category,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Background = Brushes.Transparent,
                Foreground = Brushes.White,
                Padding = new Thickness(8, 8, 6, 8),
                Margin = new Thickness(0, 2, 0, 2)
            };
            button.Click += CategoryButton_Click;
            CategoryList.Items.Add(button);
        }

        var tweakGlyph = new TextBlock
        {
            Text = "\uE713",
            FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = 16,
            Width = 25,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = new SolidColorBrush(Color.FromRgb(147, 197, 253))
        };
        var tweakLabel = new TextBlock
        {
            Text = "Windows Tweaks",
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = new SolidColorBrush(Color.FromRgb(203, 213, 225))
        };
        var tweakButton = new Button
        {
            Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { tweakGlyph, tweakLabel } },
            Tag = "Windows Tweaks",
            HorizontalContentAlignment = HorizontalAlignment.Left,
            Background = Brushes.Transparent,
            Foreground = Brushes.White,
            Padding = new Thickness(8, 8, 6, 8),
            Margin = new Thickness(0, 10, 0, 2)
        };
        tweakButton.Click += CategoryButton_Click;
        CategoryList.Items.Add(tweakButton);
    }

    private static string CategoryGlyph(string category) => category switch
    {
        "Accessibility" => "\uE776",
        "Accounts" => "\uE77B",
        "Administration" => "\uE713",
        "Apps" => "\uE71D",
        "Devices" => "\uE7F4",
        "Files & folders" => "\uE8B7",
        "Gaming" => "\uE7FC",
        "Hardware" => "\uE950",
        "Network" => "\uE968",
        "Personalization" => "\uE771",
        "Privacy" => "\uE72E",
        "Security" => "\uE72E",
        "Search" => "\uE721",
        "Sound" => "\uE767",
        "System" => "\uE770",
        "Time & language" => "\uE787",
        "Update & recovery" => "\uE72C",
        _ => "\uE10F"
    };

    // Custom per-destination PNGs can be added as Assets/Icons/<entry-id>.png.
    // The existing glyph remains the fallback until a bespoke icon is supplied.
    private static UIElement CreateEntryIcon(SettingEntry entry)
    {
        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "Icons", $"{entry.Id}.png");
        if (File.Exists(iconPath))
        {
            try
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.UriSource = new Uri(iconPath, UriKind.Absolute);
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.EndInit();
                return new Image
                {
                    Source = image,
                    Width = 28,
                    Height = 28,
                    Stretch = Stretch.Uniform
                };
            }
            catch
            {
                // A missing or invalid custom asset falls back to the built-in glyph.
            }
        }

        return new TextBlock
        {
            Text = EntryGlyph(entry),
            FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = 25,
            Foreground = IconBlue,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    private static string EntryTypeLabel(string kind) => kind switch
    {
        "URI" => "SETTINGS",
        "CPL" => "CLASSIC",
        "MSC" => "CONSOLE",
        "Shell" => "SHELL",
        "EXE" => "UTILITY",
        _ => "COMMAND"
    };

    private static string EntryGlyph(SettingEntry entry) => entry.Id switch
    {
        "display" or "display-advanced" => "\uE7F4",
        "sound" or "sound-classic" or "sound-devices" => "\uE767",
        "notifications" => "\uE7F4",
        "power" or "power-classic" => "\uEBA5",
        "storage" or "disk-management" or "disks-volumes" => "\uEDA2",
        "about" or "system-information" => "\uE946",
        "bluetooth" => "\uE702",
        "printers" => "\uE749",
        "mouse" or "mouse-classic" => "\uE962",
        "keyboard" => "\uE765",
        "network" or "network-status" or "wifi" or "network-connections" or "network-advanced" => "\uE968",
        "vpn" or "proxy" => "\uE774",
        "apps" or "startup" or "default-apps" => "\uE71D",
        "accounts" or "signin" => "\uE77B",
        "privacy" => "\uE72E",
        "windows-security" => "\uE83D",
        "control-panel" => "\uE713",
        "programs" => "\uE74C",
        "date-time" => "\uE787",
        "region" => "\uE909",
        "system-properties" => "\uE770",
        "device-manager" => "\uE950",
        "services" => "\uE90F",
        "event-viewer" => "\uE9D9",
        "task-scheduler" => "\uE823",
        "computer-management" => "\uE7F4",
        "registry-editor" => "\uE943",
        "resource-monitor" or "task-manager" => "\uE9D9",
        "startup-folder" or "common-startup" or "sendto" => "\uE8B7",
        "fonts" => "\uE8D2",
        _ => CategoryGlyph(entry.Category)
    };

    private void CategoryButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string category })
        {
            _selectedCategory = category;
            PageTitle.Text = category;
            PageSubtitle.Text = category == "Windows Tweaks"
                ? "Carefully selected Windows customizations with backup and restore."
                : $"Settings and tools in {category}.";
            SearchBox.Clear();
            RefreshView();
        }
    }

    private void HomeButton_Click(object sender, RoutedEventArgs e)
    {
        _selectedCategory = null;
        PageTitle.Text = "Windows. Under Control.";
        PageSubtitle.Text = "The settings you use most, all in one place.";
        SearchBox.Clear();
        RefreshView();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (SearchPlaceholder is not null)
            SearchPlaceholder.Visibility = string.IsNullOrEmpty(SearchBox.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;
        RefreshView();
    }

    private void RefreshView()
    {
        if (FavoritesList is null) return;

        // A category/search navigation can replace the favorite tiles while
        // their drag visuals are still attached to the FavoritesList.
        // Remove those visuals before the collection is cleared or hidden.
        CleanupFavoriteDragVisuals();

        var query = SearchBox?.Text?.Trim() ?? string.Empty;
        var isHome = _selectedCategory is null && string.IsNullOrWhiteSpace(query);

        if (_selectedCategory == "Windows Tweaks")
        {
            _favoriteTiles.Clear();
            FavoritesHeader.Visibility = Visibility.Collapsed;
            FavoritesList.Visibility = Visibility.Collapsed;
            AllHeader.Visibility = Visibility.Collapsed;
            SettingsList.Visibility = Visibility.Collapsed;
            TweakPanel.Visibility = Visibility.Visible;
            BuildTweakItems(query);
            StatusText.Text = $"{TweakCatalog.All.Count} Windows tweaks";
            return;
        }

        TweakPanel.Visibility = Visibility.Collapsed;
        if (isHome)
        {
            var favorites = _userSettings.FavoriteIds
                .Select(id => SettingsCatalog.All.FirstOrDefault(x => x.Id == id))
                .Where(x => x is not null)
                .Cast<SettingEntry>()
                .ToList();

            _favoriteTiles.Clear();
            foreach (var favorite in favorites)
                _favoriteTiles.Add(CreateTile(favorite, true));
            FavoritesHeader.Visibility = Visibility.Visible;
            FavoritesList.Visibility = Visibility.Visible;
            AllHeader.Visibility = Visibility.Collapsed;
            SettingsList.Visibility = Visibility.Collapsed;
            StatusText.Text = $"{favorites.Count} favorites";
            return;
        }

        var entries = SettingsCatalog.All.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(_selectedCategory))
            entries = entries.Where(x => x.Category == _selectedCategory);

        if (!string.IsNullOrWhiteSpace(query))
            entries = entries.Where(x =>
                x.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                x.Category.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                x.Description.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                x.Command.Contains(query, StringComparison.OrdinalIgnoreCase));

        var filtered = entries.OrderBy(x => x.Name).ToList();
        _favoriteTiles.Clear();
        FavoritesHeader.Visibility = Visibility.Collapsed;
        FavoritesList.Visibility = Visibility.Collapsed;
        AllHeader.Visibility = Visibility.Visible;
        SettingsList.Visibility = Visibility.Visible;
        TweakPanel.Visibility = Visibility.Collapsed;
        AllHeader.Text = string.IsNullOrWhiteSpace(query) ? "SETTINGS" : $"SEARCH RESULTS ({filtered.Count})";
        SettingsList.ItemsSource = filtered.Select(x => CreateTile(x, false)).ToList();
        StatusText.Text = $"{filtered.Count} destinations";
    }

    private void BuildTweakItems(string query)
    {
        TweakItems.Children.Clear();

        var tweaks = TweakCatalog.All.Where(t =>
            string.IsNullOrWhiteSpace(query) ||
            t.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            t.Description.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            t.ValueName.Contains(query, StringComparison.OrdinalIgnoreCase));

        foreach (var tweak in tweaks)
        {
            bool? state;
            try
            {
                state = _tweakService.ReadState(tweak);
            }
            catch
            {
                state = null;
            }

            var stateText = state switch
            {
                true => "ON",
                false => "OFF",
                _ => "CUSTOM / NOT SET"
            };

            var name = new TextBlock
            {
                Text = tweak.Name,
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextDark
            };
            var description = new TextBlock
            {
                Text = tweak.Description,
                FontSize = 12,
                Foreground = Muted,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 12, 0)
            };
            var registry = new TextBlock
            {
                Text = $"{tweak.RegistryRoot}\\{tweak.RegistryPath}\\{tweak.ValueName}  •  {stateText}",
                FontSize = 10,
                Foreground = Muted,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 0)
            };

            var toggle = new CheckBox
            {
                Content = stateText,
                IsChecked = state,
                IsThreeState = true,
                VerticalAlignment = VerticalAlignment.Center,
                MinWidth = 112,
                FontWeight = FontWeights.SemiBold
            };
            toggle.Click += (_, _) =>
            {
                try
                {
                    _tweakService.SetEnabled(tweak, toggle.IsChecked == true);
                    BuildTweakItems(SearchBox.Text.Trim());
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Could not apply tweak",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    BuildTweakItems(SearchBox.Text.Trim());
                }
            };

            var reveal = new Button
            {
                Content = "Reveal call",
                Padding = new Thickness(10, 5, 10, 5),
                Margin = new Thickness(8, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            reveal.Click += (_, _) => ShowTweakRevealCall(tweak);

            var restore = new Button
            {
                Content = "Restore original",
                Padding = new Thickness(10, 5, 10, 5),
                Margin = new Thickness(8, 0, 0, 0),
                IsEnabled = _tweakService.HasBackup(tweak.Id),
                VerticalAlignment = VerticalAlignment.Center
            };
            restore.Click += (_, _) =>
            {
                try
                {
                    _tweakService.Restore(tweak);
                    BuildTweakItems(SearchBox.Text.Trim());
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Could not restore original value",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            };

            var actions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Children = { toggle, reveal, restore }
            };
            var content = new StackPanel
            {
                Margin = new Thickness(14, 11, 14, 11),
                Children = { name, description, registry }
            };
            var row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(content, 0);
            Grid.SetColumn(actions, 1);
            row.Children.Add(content);
            row.Children.Add(actions);

            var card = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Margin = new Thickness(0, 0, 0, 10),
                Child = row
            };
            TweakItems.Children.Add(card);
        }
    }

    private void ShowTweakRevealCall(TweakDefinition tweak)
    {
        var hiveName = tweak.RegistryRoot == "HKLM" ? "HKEY_LOCAL_MACHINE" : "HKEY_CURRENT_USER";
        var registryPath = $@"Computer\{hiveName}\{tweak.RegistryPath}";
        var lastKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Applets\Regedit";
        var invocation =
            "using Microsoft.Win32;\n" +
            "using System.Diagnostics;\n\n" +
            "using (var key = Registry.CurrentUser.CreateSubKey(" +
            System.Text.Json.JsonSerializer.Serialize(lastKeyPath) +
            "))\n{\n    key.SetValue(\"LastKey\", " +
            System.Text.Json.JsonSerializer.Serialize(registryPath) +
            ");\n}\n\n" +
            "Process.Start(new ProcessStartInfo(\"regedit.exe\") { UseShellExecute = true });";

        var revealText =
            $"SETTING: {tweak.Name}\n" +
            $"REGISTRY VALUE: {tweak.RegistryRoot}\\{tweak.RegistryPath}\\{tweak.ValueName}\n" +
            $"REGISTRY EDITOR LOCATION: {registryPath}\n\n" +
            "ACTUAL CONTROLIX INVOCATION (C#):\n" +
            invocation;

        var dialog = new Window
        {
            Title = $"Reveal call — {tweak.Name}",
            Owner = this,
            Width = 700,
            Height = 460,
            MinWidth = 540,
            MinHeight = 340,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = new SolidColorBrush(Color.FromRgb(244, 246, 250)),
            ResizeMode = ResizeMode.CanResize
        };
        dialog.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape) return;
            e.Handled = true;
            dialog.Close();
        };

        var layout = new Grid { Margin = new Thickness(16) };
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var heading = new TextBlock
        {
            Text = "Open this exact registry location in Registry Editor",
            FontSize = 17,
            FontWeight = FontWeights.SemiBold,
            Foreground = TextDark,
            Margin = new Thickness(0, 0, 0, 12)
        };
        Grid.SetRow(heading, 0);
        layout.Children.Add(heading);

        var details = new TextBox
        {
            Text = revealText,
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 12,
            Padding = new Thickness(10),
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromRgb(203, 213, 225))
        };
        Grid.SetRow(details, 1);
        layout.Children.Add(details);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 12, 0, 0)
        };
        var copyButton = new Button { Content = "Copy text", MinWidth = 100, Margin = new Thickness(0, 0, 8, 0) };
        copyButton.Click += (_, _) => { Clipboard.SetText(revealText); copyButton.Content = "Copied"; };
        var closeButton = new Button { Content = "Close", MinWidth = 80 };
        closeButton.Click += (_, _) => dialog.Close();
        buttons.Children.Add(copyButton);
        buttons.Children.Add(closeButton);
        Grid.SetRow(buttons, 2);
        layout.Children.Add(buttons);

        dialog.Content = layout;
        dialog.ShowDialog();
    }

    private void LoadSidebarMascot()
    {
        try
        {
            // The mascot is compiled into the application assembly as a WPF Resource.
            // No loose PNG file is needed beside the executable.
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(
                "pack://application:,,,/Assets/Controlix-Mascot.png",
                UriKind.Absolute);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
            bitmap.EndInit();
            bitmap.Freeze();

            // Uniform preserves the source aspect ratio; PNG alpha remains transparent.
            ControlixMascot.Source = bitmap;
        }
        catch
        {
            ControlixMascot.Visibility = Visibility.Collapsed;
        }
    }

    private UIElement CreateTile(SettingEntry entry, bool favoriteView)
    {
        var isFavorite = _userSettings.FavoriteIds.Contains(entry.Id);
        var icon = CreateEntryIcon(entry);
        var iconPlate = new Border
        {
            Width = 44,
            Height = 44,
            CornerRadius = new CornerRadius(10),
            Background = new SolidColorBrush(Color.FromRgb(239, 246, 255)),
            Child = icon,
            Margin = new Thickness(0, 0, 12, 0),
            VerticalAlignment = VerticalAlignment.Center
        };

        var textPanel = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Width = 148,
            MinWidth = 0
        };
        textPanel.Children.Add(new TextBlock
        {
            Text = entry.Name,
            FontWeight = FontWeights.SemiBold,
            FontSize = 14,
            Foreground = TextDark,
            TextWrapping = TextWrapping.Wrap,
            MaxHeight = 36,
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        textPanel.Children.Add(new TextBlock
        {
            Text = entry.Description,
            FontSize = 11,
            Foreground = Muted,
            TextWrapping = TextWrapping.Wrap,
            MaxHeight = 24,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 4, 0, 0)
        });
        textPanel.Children.Add(new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(239, 246, 255)),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(5, 1, 5, 1),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 4, 0, 0),
            Child = new TextBlock
            {
                Text = EntryTypeLabel(entry.Kind),
                FontSize = 9,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(37, 99, 235))
            }
        });
        textPanel.Children.Add(new TextBlock
        {
            Text = entry.Category,
            FontSize = 10,
            Foreground = IconBlue,
            Margin = new Thickness(0, 4, 0, 0)
        });

        var body = new StackPanel { Orientation = Orientation.Horizontal, Children = { iconPlate, textPanel } };
        var launch = new Button
        {
            Content = body,
            Width = 254,
            Height = 128,
            Padding = new Thickness(12, 12, 38, 12),
            Style = (Style)FindResource("TileButtonStyle"),
            HorizontalContentAlignment = HorizontalAlignment.Left,
            VerticalContentAlignment = VerticalAlignment.Center,
            ToolTip = $"Open {entry.Name}"
        };
        launch.Click += (_, _) => LaunchEntry(entry);

        var tileContextMenu = new ContextMenu();
        var runMenuItem = new MenuItem { Header = "Run" };
        runMenuItem.Click += (_, _) => LaunchEntry(entry);
        var revealMenuItem = new MenuItem { Header = "Reveal call" };
        revealMenuItem.Click += (_, _) => ShowRevealCall(entry);
        tileContextMenu.Items.Add(runMenuItem);
        tileContextMenu.Items.Add(revealMenuItem);
        launch.ContextMenu = tileContextMenu;

        var favoriteButton = new Button
        {
            Content = new TextBlock
            {
                Text = "★",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = isFavorite ? FavoriteYellow : new SolidColorBrush(Color.FromRgb(203, 213, 225)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            },
            Width = 27,
            Height = 27,
            Padding = new Thickness(0),
            Style = (Style)FindResource("FavoriteStarButtonStyle"),
            ToolTip = isFavorite ? "Remove from favorites" : "Add to favorites"
        };
        favoriteButton.Click += (_, e) => { e.Handled = true; ToggleFavorite(entry); };
        favoriteButton.ContextMenu = tileContextMenu;

        var container = new Grid
        {
            Width = 266,
            Height = 140,
            Tag = entry.Id,
            Background = Brushes.Transparent
        };
        container.Children.Add(launch);
        container.Children.Add(new Border
        {
            Width = 4,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Stretch,
            Margin = new Thickness(0, 10, 0, 10),
            CornerRadius = new CornerRadius(2),
            Background = new SolidColorBrush(Color.FromRgb(37, 99, 235)),
            Visibility = Visibility.Collapsed,
            IsHitTestVisible = false,
            Tag = "DropIndicatorLeft"
        });
        container.Children.Add(new Border
        {
            Width = 4,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Stretch,
            Margin = new Thickness(0, 10, 0, 10),
            CornerRadius = new CornerRadius(2),
            Background = new SolidColorBrush(Color.FromRgb(37, 99, 235)),
            Visibility = Visibility.Collapsed,
            IsHitTestVisible = false,
            Tag = "DropIndicatorRight"
        });
        container.Children.Add(favoriteButton);
        favoriteButton.HorizontalAlignment = HorizontalAlignment.Right;
        favoriteButton.VerticalAlignment = VerticalAlignment.Top;
        favoriteButton.Margin = new Thickness(0, 5, 7, 0);

        if (favoriteView)
        {
            container.AllowDrop = true;
            container.PreviewMouseLeftButtonDown += FavoriteTile_MouseLeftButtonDown;
            container.PreviewMouseMove += FavoriteTile_MouseMove;
            container.DragOver += FavoriteTile_DragOver;
            container.DragLeave += FavoriteTile_DragLeave;
            container.Drop += FavoriteTile_Drop;
            container.ToolTip = "Drag to rearrange favorites";
            container.Cursor = Cursors.SizeAll;
        }

        return container;
    }

    private void FavoriteTile_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStartPoint = e.GetPosition(null);
    }

    private void FavoriteTile_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || sender is not FrameworkElement tile ||
            tile.Tag is not string entryId)
            return;

        var current = e.GetPosition(null);
        if (Math.Abs(current.X - _dragStartPoint.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(current.Y - _dragStartPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;

        _dragSourceTile = tile as Grid;
        if (_dragSourceTile is not null)
        {
            _dragGrabOffset = e.GetPosition(_dragSourceTile);
            _favoriteAdornerLayer = AdornerLayer.GetAdornerLayer(FavoritesList);
            if (_favoriteAdornerLayer is not null)
            {
                _favoriteTileAdorner = new FavoriteTileAdorner(FavoritesList, _dragSourceTile);
                _favoriteAdornerLayer.Add(_favoriteTileAdorner);
                _favoriteTileAdorner.SetPosition(
                    e.GetPosition(FavoritesList).X - _dragGrabOffset.X,
                    e.GetPosition(FavoritesList).Y - _dragGrabOffset.Y);
                _dragSourceTile.Opacity = 0.25;
            }
        }

        try
        {
            DragDrop.DoDragDrop(tile, entryId, DragDropEffects.Move);
        }
        finally
        {
            CleanupFavoriteDragVisuals();
        }
    }

    private void FavoriteTile_DragOver(object sender, DragEventArgs e)
    {
        if (_favoriteTileAdorner is not null)
        {
            var pointer = e.GetPosition(FavoritesList);
            _favoriteTileAdorner.SetPosition(
                pointer.X - _dragGrabOffset.X,
                pointer.Y - _dragGrabOffset.Y);
            _favoriteAdornerLayer?.Update(FavoritesList);
        }

        if (sender is Grid tile)
        {
            var pointer = e.GetPosition(tile);
            var insertAfter = pointer.X >= tile.ActualWidth / 2;

            var left = tile.Children.OfType<Border>().FirstOrDefault(x => Equals(x.Tag, "DropIndicatorLeft"));
            var right = tile.Children.OfType<Border>().FirstOrDefault(x => Equals(x.Tag, "DropIndicatorRight"));

            if (left is not null)
                left.Visibility = insertAfter ? Visibility.Collapsed : Visibility.Visible;
            if (right is not null)
                right.Visibility = insertAfter ? Visibility.Visible : Visibility.Collapsed;

            tile.Background = new SolidColorBrush(Color.FromArgb(12, 37, 99, 235));
        }

        e.Effects = e.Data.GetDataPresent(typeof(string)) ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    private static void FavoriteTile_DragLeave(object sender, DragEventArgs e)
    {
        if (sender is Grid tile)
            ClearDropIndicator(tile);
    }

    private static void ClearDropIndicator(Grid tile)
    {
        foreach (var tag in new[] { "DropIndicatorLeft", "DropIndicatorRight" })
        {
            var indicator = tile.Children.OfType<Border>().FirstOrDefault(x => Equals(x.Tag, tag));
            if (indicator is not null)
                indicator.Visibility = Visibility.Collapsed;
        }

        tile.Background = Brushes.Transparent;
    }

    private void ClearAllDropIndicators()
    {
        foreach (var tile in _favoriteTiles.OfType<Grid>())
            ClearDropIndicator(tile);
    }

    private void CleanupFavoriteDragVisuals()
    {
        // Clear indicators while their original tile elements are still reachable.
        ClearAllDropIndicators();

        if (_dragSourceTile is not null)
            _dragSourceTile.Opacity = 1.0;

        // Remove the tracked adorner and any stale Controlix drag adorner
        // still registered for FavoritesList (for example after navigation).
        var layer = _favoriteAdornerLayer ?? AdornerLayer.GetAdornerLayer(FavoritesList);
        if (_favoriteTileAdorner is not null && layer is not null)
            layer.Remove(_favoriteTileAdorner);

        if (layer is not null)
        {
            var adorners = layer.GetAdorners(FavoritesList);
            if (adorners is not null)
            {
                foreach (var adorner in adorners.OfType<FavoriteTileAdorner>())
                    layer.Remove(adorner);
            }
        }

        // Reset every tile as a safeguard if navigation interrupted a drag.
        foreach (var tile in _favoriteTiles.OfType<FrameworkElement>())
            tile.Opacity = 1.0;

        _favoriteTileAdorner = null;
        _favoriteAdornerLayer = null;
        _dragSourceTile = null;
    }

    private void FavoriteTile_Drop(object sender, DragEventArgs e)
    {
        if (sender is not Grid target || target.Tag is not string targetId ||
            !e.Data.GetDataPresent(typeof(string)) || e.Data.GetData(typeof(string)) is not string sourceId ||
            sourceId == targetId)
            return;

        var sourceIndex = _userSettings.FavoriteIds.IndexOf(sourceId);
        var targetIndex = _userSettings.FavoriteIds.IndexOf(targetId);
        if (sourceIndex < 0 || targetIndex < 0)
            return;

        // The pointer's half of the target card defines the exact insertion side.
        var insertAfter = e.GetPosition(target).X >= target.ActualWidth / 2;
        var insertionIndex = targetIndex + (insertAfter ? 1 : 0);

        // Keep the existing tile controls alive. Moving the observable item reorders
        // their existing containers instead of rebuilding the entire Favorites view.
        var oldPositions = GetFavoriteTilePositions();

        _userSettings.FavoriteIds.RemoveAt(sourceIndex);
        if (sourceIndex < insertionIndex)
            insertionIndex--;

        insertionIndex = Math.Clamp(insertionIndex, 0, _userSettings.FavoriteIds.Count);
        _userSettings.FavoriteIds.Insert(insertionIndex, sourceId);

        var movingTileIndex = -1;
        for (var i = 0; i < _favoriteTiles.Count; i++)
        {
            if (_favoriteTiles[i] is FrameworkElement element && Equals(element.Tag, sourceId))
            {
                movingTileIndex = i;
                break;
            }
        }

        if (movingTileIndex >= 0 && movingTileIndex != insertionIndex)
            _favoriteTiles.Move(movingTileIndex, insertionIndex);

        ClearDropIndicator(target);
        _userSettings.Save();
        FavoritesList.UpdateLayout();
        AnimateFavoriteReorder(oldPositions, sourceId);
        StatusText.Text = $"{_favoriteTiles.Count} favorites";
        e.Handled = true;
    }

    private Dictionary<string, Point> GetFavoriteTilePositions()
    {
        var positions = new Dictionary<string, Point>();
        FavoritesList.UpdateLayout();

        // FavoritesList stores the Grid tiles themselves as UIElement items.
        // Read those exact elements directly; ItemContainerGenerator is unnecessary
        // and can return no usable visual container for this ItemsControl setup.
        foreach (var tile in _favoriteTiles.OfType<FrameworkElement>())
        {
            if (tile.Tag is not string id)
                continue;

            try
            {
                positions[id] = tile.TransformToAncestor(FavoritesList).Transform(new Point(0, 0));
            }
            catch (InvalidOperationException)
            {
                // A tile not yet connected to the visual tree is skipped.
            }
        }

        return positions;
    }

    private void AnimateFavoriteReorder(
        IReadOnlyDictionary<string, Point> oldPositions,
        string movingId)
    {
        // Cancel any previous reorder animation before applying new transforms.
        _favoriteAnimationTimer?.Stop();
        _favoriteAnimationTimer = null;

        foreach (var active in _activeFavoriteTransforms)
        {
            active.Transform.X = 0;
            active.Transform.Y = 0;
            active.Tile.RenderTransform = Transform.Identity;
        }
        _activeFavoriteTransforms.Clear();

        // Run after the collection change has been measured by the layout system.
        Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(() =>
        {
            FavoritesList.UpdateLayout();

            const double neighborDurationMs = 840;
            const double movingDurationMs = 1040;
            var animatedTiles = new List<(FrameworkElement Tile, TranslateTransform Transform,
                double OffsetX, double OffsetY, double DurationMs)>();

            foreach (var tile in _favoriteTiles.OfType<FrameworkElement>())
            {
                if (tile.Tag is not string id ||
                    !oldPositions.TryGetValue(id, out var oldPoint))
                    continue;

                Point newPoint;
                try
                {
                    newPoint = tile.TransformToAncestor(FavoritesList).Transform(new Point(0, 0));
                }
                catch (InvalidOperationException)
                {
                    continue;
                }

                var offsetX = oldPoint.X - newPoint.X;
                var offsetY = oldPoint.Y - newPoint.Y;
                if (Math.Abs(offsetX) < 0.5 && Math.Abs(offsetY) < 0.5)
                    continue;

                var transform = new TranslateTransform(offsetX, offsetY);
                tile.RenderTransform = transform;
                _activeFavoriteTransforms.Add((tile, transform));

                animatedTiles.Add((
                    tile,
                    transform,
                    offsetX,
                    offsetY,
                    id == movingId ? movingDurationMs : neighborDurationMs));
            }

            if (animatedTiles.Count == 0)
                return;

            // A DispatcherTimer actively schedules UI-thread updates. Unlike a
            // Rendering event subscription, it does not depend on WPF already
            // having another reason to produce continuous frames.
            var stopwatch = Stopwatch.StartNew();
            var timer = new DispatcherTimer(DispatcherPriority.Render, Dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(16)
            };
            _favoriteAnimationTimer = timer;

            timer.Tick += (_, _) =>
            {
                var elapsedMs = stopwatch.Elapsed.TotalMilliseconds;
                var allComplete = true;

                foreach (var item in animatedTiles)
                {
                    var progress = Math.Clamp(elapsedMs / item.DurationMs, 0d, 1d);
                    var eased = 1d - Math.Pow(1d - progress, 3d);
                    item.Transform.X = item.OffsetX * (1d - eased);
                    item.Transform.Y = item.OffsetY * (1d - eased);

                    if (progress < 1d)
                        allComplete = false;
                }

                // Keep the dragged tile blue for its entire flight, independent
                // of the pointer position. Other tiles still follow the pointer.
                UpdateAnimatedTileHover(movingId);

                if (!allComplete)
                    return;

                timer.Stop();
                stopwatch.Stop();
                if (ReferenceEquals(_favoriteAnimationTimer, timer))
                    _favoriteAnimationTimer = null;

                foreach (var item in animatedTiles)
                {
                    item.Transform.X = 0;
                    item.Transform.Y = 0;
                    item.Tile.RenderTransform = Transform.Identity;
                }
                _activeFavoriteTransforms.Clear();
                UpdateAnimatedTileHover();
            };

            timer.Start();
        }));
    }

    private void UpdateAnimatedTileHover(string? movingTileId = null)
    {
        var pointer = Mouse.GetPosition(FavoritesList);

        foreach (var tile in _favoriteTiles.OfType<Grid>())
        {
            var launch = tile.Children.OfType<Button>().FirstOrDefault();
            if (launch is null)
                continue;

            var isMovingTile = Equals(tile.Tag, movingTileId);
            var isUnderPointer = false;

            if (!isMovingTile)
            {
                try
                {
                    var bounds = tile.TransformToAncestor(FavoritesList)
                        .TransformBounds(new Rect(new Point(0, 0), tile.RenderSize));
                    isUnderPointer = bounds.Contains(pointer);
                }
                catch (InvalidOperationException)
                {
                    // The tile is temporarily outside the visual tree.
                }
            }

            if (isMovingTile || isUnderPointer)
            {
                launch.Background = new SolidColorBrush(Color.FromRgb(191, 219, 254));
                launch.BorderBrush = new SolidColorBrush(Color.FromRgb(37, 99, 235));
            }
            else
            {
                launch.ClearValue(Control.BackgroundProperty);
                launch.ClearValue(Control.BorderBrushProperty);
            }
        }
    }

    private void ToggleFavorite(SettingEntry entry)
    {
        if (_userSettings.FavoriteIds.Contains(entry.Id))
        {
            var answer = MessageBox.Show(this,
                $"Do you really want to remove “{entry.Name}” from your favorites?",
                "Remove favorite", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
            if (answer != MessageBoxResult.Yes)
                return;

            _userSettings.FavoriteIds.Remove(entry.Id);
        }
        else
        {
            _userSettings.FavoriteIds.Add(entry.Id);
        }

        _userSettings.Save();
        RefreshView();
    }

    private void ShowRevealCall(SettingEntry entry)
    {
        var command = entry.Command.Trim();
        var isShellTarget =
            command.StartsWith("ms-settings:", StringComparison.OrdinalIgnoreCase) ||
            command.StartsWith("shell:", StringComparison.OrdinalIgnoreCase) ||
            command.StartsWith("windowsdefender:", StringComparison.OrdinalIgnoreCase);

        string invocation;
        if (isShellTarget)
        {
            invocation =
                $"Process.Start(new ProcessStartInfo({System.Text.Json.JsonSerializer.Serialize(command)}) {{ UseShellExecute = true }});";
        }
        else
        {
            var separator = command.IndexOfAny([' ', '\t']);
            var fileName = separator < 0 ? command : command[..separator];
            var arguments = separator < 0 ? string.Empty : command[(separator + 1)..].Trim();
            invocation =
                $"Process.Start(new ProcessStartInfo({System.Text.Json.JsonSerializer.Serialize(fileName)})\n{{\n    Arguments = {System.Text.Json.JsonSerializer.Serialize(arguments)},\n    UseShellExecute = true\n}});";
        }

        var revealText =
            $"SETTING: {entry.Name}\n" +
            $"CATEGORY: {entry.Category}\n" +
            $"TYPE: {entry.Kind}\n" +
            $"CATALOG COMMAND: {command}\n\n" +
            "ACTUAL CONTROLIX INVOCATION (C#):\n" +
            invocation;

        var dialog = new Window
        {
            Title = $"Reveal call — {entry.Name}",
            Owner = this,
            Width = 680,
            Height = 440,
            MinWidth = 520,
            MinHeight = 320,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = new SolidColorBrush(Color.FromRgb(244, 246, 250)),
            ResizeMode = ResizeMode.CanResize
        };
        dialog.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape)
                return;

            e.Handled = true;
            dialog.Close();
        };

        var layout = new Grid { Margin = new Thickness(16) };
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var heading = new TextBlock
        {
            Text = "How this destination is launched",
            FontSize = 17,
            FontWeight = FontWeights.SemiBold,
            Foreground = TextDark,
            Margin = new Thickness(0, 0, 0, 12)
        };
        Grid.SetRow(heading, 0);
        layout.Children.Add(heading);

        var details = new TextBox
        {
            Text = revealText,
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 12,
            Padding = new Thickness(10),
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromRgb(203, 213, 225))
        };
        Grid.SetRow(details, 1);
        layout.Children.Add(details);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 12, 0, 0)
        };
        var copyButton = new Button
        {
            Content = "Copy text",
            MinWidth = 100,
            Margin = new Thickness(0, 0, 8, 0)
        };
        copyButton.Click += (_, _) =>
        {
            Clipboard.SetText(revealText);
            copyButton.Content = "Copied";
        };
        var closeButton = new Button { Content = "Close", MinWidth = 80 };
        closeButton.Click += (_, _) => dialog.Close();
        buttons.Children.Add(copyButton);
        buttons.Children.Add(closeButton);
        Grid.SetRow(buttons, 2);
        layout.Children.Add(buttons);

        dialog.Content = layout;
        dialog.ShowDialog();
    }

    private void LaunchEntry(SettingEntry entry)
    {
        try
        {
            SettingsLauncher.Launch(entry.Command);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                $"Windows could not open '{entry.Name}'.\n\nCommand: {entry.Command}\n\n{ex.Message}",
                "Controlix – Launch failed", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}

internal sealed class FavoriteTileAdorner : Adorner
{
    private readonly VisualBrush _visualBrush;
    private readonly double _width;
    private readonly double _height;
    private double _left;
    private double _top;

    public FavoriteTileAdorner(UIElement adornedElement, UIElement visual)
        : base(adornedElement)
    {
        _width = visual.RenderSize.Width;
        _height = visual.RenderSize.Height;
        var pixelWidth = Math.Max(1, (int)Math.Ceiling(_width));
        var pixelHeight = Math.Max(1, (int)Math.Ceiling(_height));
        var snapshot = new RenderTargetBitmap(
            pixelWidth, pixelHeight, 96, 96, PixelFormats.Pbgra32);
        snapshot.Render(visual);
        snapshot.Freeze();

        _visualBrush = new VisualBrush
        {
            Visual = new Image
            {
                Source = snapshot,
                Width = _width,
                Height = _height,
                Stretch = Stretch.Fill
            },
            Stretch = Stretch.Fill,
            Opacity = 0.96,
            AlignmentX = AlignmentX.Left,
            AlignmentY = AlignmentY.Top
        };
        IsHitTestVisible = false;
        SnapsToDevicePixels = true;
    }

    public void SetPosition(double left, double top)
    {
        _left = left;
        _top = top;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        drawingContext.DrawRectangle(
            _visualBrush,
            new Pen(new SolidColorBrush(Color.FromArgb(90, 37, 99, 235)), 1.5),
            new Rect(_left, _top, _width, _height));
    }
}
