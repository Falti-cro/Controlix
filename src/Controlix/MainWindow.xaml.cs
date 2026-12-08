using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Controlix.Models;
using Controlix.Services;

namespace Controlix;

public partial class MainWindow : Window
{
    private readonly UserSettings _userSettings = UserSettings.Load();
    private string? _selectedCategory;

    private static readonly Brush IconBlue = new SolidColorBrush(Color.FromRgb(37, 99, 235));
    private static readonly Brush TextDark = new SolidColorBrush(Color.FromRgb(23, 32, 51));
    private static readonly Brush Muted = new SolidColorBrush(Color.FromRgb(100, 116, 139));

    public MainWindow()
    {
        InitializeComponent();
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
    }

    private static string CategoryGlyph(string category) => category switch
    {
        "Accounts" => "\uE77B",
        "Administration" => "\uE713",
        "Apps" => "\uE71D",
        "Devices" => "\uE7F4",
        "Files & folders" => "\uE8B7",
        "Hardware" => "\uE950",
        "Network" => "\uE968",
        "Privacy" => "\uE72E",
        "Security" => "\uE72E",
        "System" => "\uE770",
        _ => "\uE10F"
    };

    private static string EntryGlyph(SettingEntry entry) => entry.Id switch
    {
        "display" => "\uE7F4",
        "sound" or "sound-classic" => "\uE767",
        "notifications" => "\uE7F4",
        "power" => "\uEBA5",
        "storage" or "disk-management" => "\uEDA2",
        "about" or "system-information" => "\uE946",
        "bluetooth" => "\uE702",
        "printers" => "\uE749",
        "mouse" or "mouse-classic" => "\uE962",
        "keyboard" => "\uE765",
        "network" or "wifi" or "network-connections" => "\uE968",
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
        "resource-monitor" => "\uE9D9",
        "task-manager" => "\uE9D9",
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
            PageSubtitle.Text = $"Settings and tools in {category}.";
            SearchBox.Clear();
            RefreshView();
        }
    }

    private void HomeButton_Click(object sender, RoutedEventArgs e)
    {
        _selectedCategory = null;
        PageTitle.Text = "Your Windows, at a glance";
        PageSubtitle.Text = "The settings you use most, all in one place.";
        SearchBox.Clear();
        RefreshView();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => RefreshView();

    private void RefreshView()
    {
        if (FavoritesList is null) return;

        var query = SearchBox?.Text?.Trim() ?? string.Empty;
        var isHome = _selectedCategory is null && string.IsNullOrWhiteSpace(query);

        if (isHome)
        {
            var favorites = SettingsCatalog.All
                .Where(x => _userSettings.FavoriteIds.Contains(x.Id))
                .OrderBy(x => x.Name).ToList();

            FavoritesList.ItemsSource = favorites.Select(x => CreateTile(x, true)).ToList();
            FavoritesHeader.Visibility = Visibility.Visible;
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
        FavoritesList.ItemsSource = new List<UIElement>();
        FavoritesHeader.Visibility = Visibility.Collapsed;
        AllHeader.Visibility = Visibility.Visible;
        SettingsList.Visibility = Visibility.Visible;
        AllHeader.Text = string.IsNullOrWhiteSpace(query) ? "SETTINGS" : $"SEARCH RESULTS ({filtered.Count})";
        SettingsList.ItemsSource = filtered.Select(x => CreateTile(x, false)).ToList();
        StatusText.Text = $"{filtered.Count} destinations";
    }

    private UIElement CreateTile(SettingEntry entry, bool favoriteView)
    {
        var isFavorite = _userSettings.FavoriteIds.Contains(entry.Id);
        var icon = new TextBlock
        {
            Text = EntryGlyph(entry),
            FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = 25,
            Foreground = IconBlue,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var iconPlate = new Border
        {
            Width = 44,
            Height = 44,
            CornerRadius = new CornerRadius(10),
            Background = new SolidColorBrush(Color.FromRgb(239, 246, 255)),
            Child = icon,
            Margin = new Thickness(0, 0, 12, 0)
        };

        var textPanel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        textPanel.Children.Add(new TextBlock
        {
            Text = entry.Name,
            FontWeight = FontWeights.SemiBold,
            FontSize = 14,
            Foreground = TextDark,
            TextWrapping = TextWrapping.Wrap
        });
        textPanel.Children.Add(new TextBlock
        {
            Text = entry.Description,
            FontSize = 11,
            Foreground = Muted,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 5, 0, 0)
        });
        textPanel.Children.Add(new TextBlock
        {
            Text = entry.Category,
            FontSize = 10,
            Foreground = IconBlue,
            Margin = new Thickness(0, 7, 0, 0)
        });

        var body = new StackPanel { Orientation = Orientation.Horizontal, Children = { iconPlate, textPanel } };
        var launch = new Button
        {
            Content = body,
            Width = 205,
            Height = 112,
            Margin = new Thickness(0, 0, 12, 12),
            Padding = new Thickness(12),
            Background = Brushes.White,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            VerticalContentAlignment = VerticalAlignment.Center,
            ToolTip = $"Open {entry.Name}\n{entry.Command}"
        };
        launch.Click += (_, _) => LaunchEntry(entry);

        var overflow = new Button
        {
            Content = "···",
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            Width = 26,
            Height = 24,
            Padding = new Thickness(0),
            Background = Brushes.Transparent,
            Foreground = Muted,
            ToolTip = "More options"
        };
        var menu = new ContextMenu();
        var favoriteItem = new MenuItem { Header = isFavorite ? "Remove from favorites" : "Add to favorites" };
        favoriteItem.Click += (_, _) => ToggleFavorite(entry);
        var openItem = new MenuItem { Header = "Open" };
        openItem.Click += (_, _) => LaunchEntry(entry);
        menu.Items.Add(openItem);
        menu.Items.Add(favoriteItem);
        overflow.Click += (_, _) => menu.IsOpen = true;

        var container = new Grid { Width = 217, Height = 124 };
        container.Children.Add(launch);
        container.Children.Add(overflow);
        overflow.HorizontalAlignment = HorizontalAlignment.Right;
        overflow.VerticalAlignment = VerticalAlignment.Top;
        return container;
    }

    private void ToggleFavorite(SettingEntry entry)
    {
        if (!_userSettings.FavoriteIds.Remove(entry.Id))
            _userSettings.FavoriteIds.Add(entry.Id);

        _userSettings.Save();
        RefreshView();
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
