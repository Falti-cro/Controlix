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
            var button = new Button
            {
                Content = category,
                Tag = category,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Background = Brushes.Transparent,
                Foreground = new SolidColorBrush(Color.FromRgb(203, 213, 225)),
                Margin = new Thickness(0, 2, 0, 2)
            };
            button.Click += CategoryButton_Click;
            CategoryList.Items.Add(button);
        }
    }

    private void CategoryButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string category })
        {
            _selectedCategory = category;
            PageTitle.Text = category;
            PageSubtitle.Text = $"Settings and tools in {category}.";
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
        var query = SearchBox?.Text?.Trim() ?? string.Empty;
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
        var favorites = filtered.Where(x => _userSettings.FavoriteIds.Contains(x.Id)).ToList();
        FavoritesList.ItemsSource = favorites.Select(CreateTile).ToList();
        SettingsList.ItemsSource = filtered.Select(CreateTile).ToList();
        FavoritesHeader.Visibility = string.IsNullOrWhiteSpace(query) && _selectedCategory is null
            ? Visibility.Visible : Visibility.Collapsed;
        AllHeader.Text = string.IsNullOrWhiteSpace(query) ? "ALL SETTINGS" : $"SEARCH RESULTS ({filtered.Count})";
        StatusText.Text = $"{filtered.Count} destinations  •  {favorites.Count} favorites";
    }

    private UIElement CreateTile(SettingEntry entry)
    {
        var isFavorite = _userSettings.FavoriteIds.Contains(entry.Id);
        var panel = new StackPanel { Margin = new Thickness(0) };
        panel.Children.Add(new TextBlock
        {
            Text = entry.Name,
            FontWeight = FontWeights.SemiBold,
            FontSize = 14,
            Foreground = new SolidColorBrush(Color.FromRgb(23, 32, 51)),
            TextWrapping = TextWrapping.Wrap
        });
        panel.Children.Add(new TextBlock
        {
            Text = entry.Description,
            FontSize = 11,
            Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 5, 0, 0)
        });
        panel.Children.Add(new TextBlock
        {
            Text = entry.Category,
            FontSize = 10,
            Foreground = new SolidColorBrush(Color.FromRgb(37, 99, 235)),
            Margin = new Thickness(0, 8, 0, 0)
        });

        var launch = new Button
        {
            Content = panel,
            Width = 205,
            Height = 112,
            Margin = new Thickness(0, 0, 12, 12),
            Padding = new Thickness(13),
            Background = Brushes.White,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            VerticalContentAlignment = VerticalAlignment.Top,
            ToolTip = $"Open {entry.Name}\n{entry.Command}"
        };
        launch.Click += (_, _) => LaunchEntry(entry);

        var favorite = new Button
        {
            Content = isFavorite ? "★" : "☆",
            Width = 28,
            Height = 26,
            Padding = new Thickness(0),
            Margin = new Thickness(0, 0, 0, 0),
            Background = Brushes.Transparent,
            Foreground = new SolidColorBrush(Color.FromRgb(37, 99, 235)),
            ToolTip = isFavorite ? "Remove from favorites" : "Add to favorites"
        };
        favorite.Click += (_, _) => ToggleFavorite(entry);

        var container = new Grid { Width = 217, Height = 124 };
        container.Children.Add(launch);
        container.Children.Add(favorite);
        favorite.HorizontalAlignment = HorizontalAlignment.Right;
        favorite.VerticalAlignment = VerticalAlignment.Top;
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
