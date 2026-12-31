using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using CursorCore;

namespace ModernCursorStudio;

public partial class MainWindow : Window
{
    private readonly string _workspaceRoot;
    private AppSettings _settings = new();
    private List<CursorPack> _allPacks = [];
    private string _selectedFamily = "Bubbly (Ref)";
    private CursorPack? _selectedPack;
    private string? _selectedColorFolder;
    private CursorRole _inspectedRole = CursorRole.Pointer;
    private int _selectedScalePx = 32;
    private bool _isInitializing = true;
    private readonly Random _rng = new();

    private readonly Dictionary<CursorRole, ParsedCursorFile> _parsedCursors = new();
    private readonly Dictionary<CursorRole, Image> _cardImages = new();
    private readonly Dictionary<CursorRole, Border> _cardBorders = new();
    private readonly Dictionary<CursorRole, Cursor?> _liveWin32Cursors = new();
    private readonly DispatcherTimer _animTimer;
    private readonly DispatcherTimer _toastTimer;
    private int _animTick;

    private static readonly Dictionary<string, (string Icon, string SubKey, Color Accent)> FamilyUiMeta = new()
    {
        ["Bubbly (Ref)"]   = ("✨", "fam_bubbly",  Color.FromRgb(0x96, 0x73, 0xFF)),
        ["Bubbly Pastel"]  = ("🎨", "fam_pastel",  Color.FromRgb(0xF4, 0x72, 0xB6)),
        ["Neon Cyber"]     = ("⚡", "fam_neon",    Color.FromRgb(0x00, 0xF5, 0xFF)),
        ["Sharp Minimal"]  = ("💎", "fam_sharp",   Color.FromRgb(0x38, 0xBD, 0xF8)),
        ["Glass Frosted"]  = ("🫧", "fam_glass",   Color.FromRgb(0x67, 0xE8, 0xF9)),
        ["Modern Classic"] = ("🖥️", "fam_classic", Color.FromRgb(0x60, 0xA5, 0xFA)),
    };

    public MainWindow()
    {
        InitializeComponent();
        _workspaceRoot = CursorPackCatalog.FindWorkspaceRoot();

        _animTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        _animTimer.Tick += AnimTimer_Tick;

        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.4) };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            ToastBanner.Visibility = Visibility.Collapsed;
        };

        SourceInitialized += (_, _) => Win32CursorHelper.EnableDarkTitleBar(this);
        Loaded += MainWindow_Loaded;
        Closed += (_, _) =>
        {
            _animTimer.Stop();
            SaveCurrentSettings();
        };
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        _settings = AppSettings.Load();
        string lang = string.IsNullOrWhiteSpace(_settings.Language)
            ? LocalizationManager.DetectDefaultLanguage()
            : _settings.Language;
        LocalizationManager.SetLanguage(lang);

        CmbLanguage.ItemsSource = LocalizationManager.SupportedLanguages;
        CmbLanguage.SelectedValue = LocalizationManager.CurrentLanguage;

        // Restore saved preferences
        _selectedFamily = _settings.LastFamily;
        _selectedColorFolder = _settings.LastColorFolder;
        RbModeDark.IsChecked = _settings.LastMode == "Dark";
        RbModeLight.IsChecked = _settings.LastMode != "Dark";
        RbSizeSmall.IsChecked = _settings.LastSize == "Small";
        RbSizeRegular.IsChecked = _settings.LastSize != "Small";
        ChkShowHotspot.IsChecked = _settings.ShowHotspot;

        RbCanvasDark.IsChecked = _settings.PreviewCanvas == "Dark";
        RbCanvasLight.IsChecked = _settings.PreviewCanvas == "Light";
        RbCanvasAuto.IsChecked = _settings.PreviewCanvas is not ("Dark" or "Light");

        RefreshCatalog();
        RefreshSystemStatus();
        _isInitializing = false;

        ApplyLocalization();
        RebuildFavoritesPanel();
        RebuildFamilyButtons();
        UpdateModeControlsVisibility();
        RebuildColorSwatchesAndSelect();
        _animTimer.Start();
    }

    private void SaveCurrentSettings()
    {
        if (_isInitializing) return;
        _settings.Language = LocalizationManager.CurrentLanguage;
        _settings.LastFamily = _selectedFamily;
        _settings.LastMode = CurrentMode;
        _settings.LastSize = CurrentSize;
        _settings.LastColorFolder = _selectedColorFolder;
        _settings.ShowHotspot = ChkShowHotspot.IsChecked == true;
        _settings.PreviewCanvas = RbCanvasDark.IsChecked == true ? "Dark"
                                : RbCanvasLight.IsChecked == true ? "Light" : "Auto";
        _settings.Save();
    }

    private void ApplyLocalization()
    {
        Title = LocalizationManager.T("window_title");

        int familyCount = _allPacks.Select(p => p.Family).Distinct().Count();
        TxtTotalCatalog.Text = LocalizationManager.T("catalog_summary", familyCount, _allPacks.Count);

        TxtActiveSchemeHdr.Text = LocalizationManager.T("active_scheme_hdr");
        TxtFavoritesHdr.Text = LocalizationManager.T("favorites_hdr");
        TxtCollectionHdr.Text = LocalizationManager.T("collection_hdr");
        TxtStylesCount.Text = LocalizationManager.T("styles_count", familyCount);

        TxtThemeHdr.Text = LocalizationManager.T("theme_hdr");
        TxtSizeHdr.Text = LocalizationManager.T("size_hdr");
        RbModeLight.Content = LocalizationManager.T("mode_light");
        RbModeDark.Content = LocalizationManager.T("mode_dark");
        RbSizeRegular.Content = LocalizationManager.T("size_regular");
        RbSizeSmall.Content = LocalizationManager.T("size_small");

        TxtExtraHdr.Text = LocalizationManager.T("extra_hdr");
        ChkAltPrecision.Content = LocalizationManager.T("alt_precision");
        TxtCursorScaleLbl.Text = LocalizationManager.T("cursor_scale");
        BtnScale32.Content = LocalizationManager.T("scale_normal");
        BtnScale48.Content = LocalizationManager.T("scale_large");
        BtnScale64.Content = LocalizationManager.T("scale_xl");

        BtnRandom.Content = LocalizationManager.T("btn_random");
        BtnRandom.ToolTip = LocalizationManager.T("btn_random_tip");
        BtnDeleteCustom.Content = LocalizationManager.T("btn_delete_custom");
        BtnDeleteCustom.ToolTip = LocalizationManager.T("btn_delete_custom_tip");
        BtnResetDefault.Content = LocalizationManager.T("btn_reset");
        BtnApply.Content = LocalizationManager.T("btn_apply");

        RbTabPreview.Content = LocalizationManager.T("tab_preview");
        RbTabPlayground.Content = LocalizationManager.T("tab_playground");
        TxtCanvasBgLbl.Text = LocalizationManager.T("canvas_bg");
        RbCanvasAuto.Content = LocalizationManager.T("canvas_auto");
        RbCanvasDark.Content = LocalizationManager.T("canvas_dark");
        RbCanvasLight.Content = LocalizationManager.T("canvas_light");

        TxtPlaygroundTitle.Text = LocalizationManager.T("playground_title");
        TxtPlaygroundSub.Text = LocalizationManager.T("playground_sub");

        ChkShowHotspot.Content = LocalizationManager.T("show_hotspot");
        BtnOpenFolder.Content = LocalizationManager.T("open_folder");

        UpdateModeControlsVisibility();
        UpdateFavoriteButtonState();
    }

    private void CmbLanguage_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        if (CmbLanguage.SelectedValue is string langCode)
        {
            LocalizationManager.SetLanguage(langCode);
            ApplyLocalization();
            RebuildFamilyButtons();
            RebuildFavoritesPanel();
            RebuildColorSwatchesAndSelect();
            SaveCurrentSettings();
        }
    }

    private void RefreshCatalog()
    {
        _allPacks = CursorPackCatalog.DiscoverAllPacks(_workspaceRoot);
        int familyCount = _allPacks.Select(p => p.Family).Distinct().Count();
        TxtTotalCatalog.Text = LocalizationManager.T("catalog_summary", familyCount, _allPacks.Count);
    }

    private void RefreshSystemStatus()
    {
        TxtActiveScheme.Text = WindowsCursorApplier.GetCurrentActiveSchemeName();
        _selectedScalePx = WindowsCursorApplier.GetCursorBaseSize();
        TxtScaleValue.Text = $"{_selectedScalePx} px";
        UpdateScaleButtonHighlights();
    }

    private void UpdateScaleButtonHighlights()
    {
        var accent = _selectedPack != null
            ? new SolidColorBrush(_selectedPack.SwatchPrimary)
            : new SolidColorBrush(Color.FromRgb(0x7C, 0x5C, 0xFF));
        var normalBg = new SolidColorBrush(Color.FromRgb(0x20, 0x25, 0x33));
        var activeBg = new SolidColorBrush(Color.FromRgb(0x2C, 0x33, 0x4A));
        var normalBorder = (Brush)FindResource("BorderSubtleBrush");

        foreach (var (btn, size) in new[] { (BtnScale32, 32), (BtnScale48, 48), (BtnScale64, 64) })
        {
            bool active = _selectedScalePx == size;
            btn.Background = active ? activeBg : normalBg;
            btn.BorderBrush = active ? accent : normalBorder;
            btn.BorderThickness = new Thickness(active ? 1.5 : 1);
            btn.FontWeight = active ? FontWeights.Bold : FontWeights.Medium;
        }
    }

    private string CurrentMode => RbModeDark.IsChecked == true ? "Dark" : "Light";
    private string CurrentSize => RbSizeSmall.IsChecked == true ? "Small" : "Regular";

    private bool FamilyHasLightDark(string family) =>
        _allPacks.Any(p => p.Family == family && p.ThemeMode == "Light") &&
        _allPacks.Any(p => p.Family == family && p.ThemeMode == "Dark");

    private void RebuildFavoritesPanel()
    {
        FavoritesPanel.Children.Clear();
        var favPacks = _settings.FavoritePackIds
            .Select(id => _allPacks.FirstOrDefault(p => p.Id == id))
            .Where(p => p != null)
            .Cast<CursorPack>()
            .ToList();

        FavoritesSection.Visibility = favPacks.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        foreach (var pack in favPacks)
        {
            var dot = new Border
            {
                Width = 10,
                Height = 10,
                CornerRadius = new CornerRadius(5),
                Background = new LinearGradientBrush(pack.SwatchPrimary, pack.SwatchSecondary, 45),
                Margin = new Thickness(0, 0, 6, 0)
            };

            var txt = new TextBlock
            {
                Text = $"{pack.Family.Split(' ')[0]} · {pack.ColorDisplayName}",
                FontSize = 11,
                Foreground = (Brush)FindResource("TextPrimaryBrush"),
                VerticalAlignment = VerticalAlignment.Center
            };

            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(dot);
            sp.Children.Add(txt);

            var chip = new Button
            {
                Content = sp,
                ToolTip = pack.SchemeName,
                Margin = new Thickness(0, 0, 5, 5),
                Padding = new Thickness(8, 4, 9, 4),
                Cursor = Cursors.Hand,
                Background = new SolidColorBrush(Color.FromRgb(0x22, 0x26, 0x36)),
                BorderBrush = new SolidColorBrush(pack.SwatchPrimary),
                BorderThickness = new Thickness(1),
                Template = CreateRoundedButtonTemplate(8, HorizontalAlignment.Center)
            };
            chip.Click += (_, _) => JumpToPack(pack);
            FavoritesPanel.Children.Add(chip);
        }
    }

    private void JumpToPack(CursorPack pack)
    {
        _isInitializing = true;
        _selectedFamily = pack.Family;
        _selectedColorFolder = pack.ColorFolder;
        if (pack.ThemeMode == "Dark") RbModeDark.IsChecked = true;
        else if (pack.ThemeMode == "Light") RbModeLight.IsChecked = true;
        if (pack.SizeLabel == "Small") RbSizeSmall.IsChecked = true;
        else RbSizeRegular.IsChecked = true;
        _isInitializing = false;

        RebuildFamilyButtons();
        UpdateModeControlsVisibility();
        RebuildColorSwatchesAndSelect();
        SaveCurrentSettings();
    }

    private void UpdateFavoriteButtonState()
    {
        if (_selectedPack == null) return;
        bool isFav = _settings.FavoritePackIds.Contains(_selectedPack.Id);
        BtnFavorite.Content = isFav ? "★" : "☆";
        BtnFavorite.Foreground = isFav
            ? new SolidColorBrush(Color.FromRgb(0xFB, 0xBF, 0x24))
            : (Brush)FindResource("TextSecondaryBrush");
        BtnFavorite.ToolTip = LocalizationManager.T(isFav ? "btn_fav_rem_tip" : "btn_fav_add_tip");
    }

    private void BtnFavorite_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedPack == null) return;
        if (_settings.FavoritePackIds.Contains(_selectedPack.Id))
        {
            _settings.FavoritePackIds.Remove(_selectedPack.Id);
            ShowToast(LocalizationManager.T("toast_fav_removed", _selectedPack.SchemeName), isError: false);
        }
        else
        {
            _settings.FavoritePackIds.Add(_selectedPack.Id);
            ShowToast(LocalizationManager.T("toast_fav_added", _selectedPack.SchemeName), isError: false);
        }

        UpdateFavoriteButtonState();
        RebuildFavoritesPanel();
        SaveCurrentSettings();
    }

    private void BtnRandom_Click(object sender, RoutedEventArgs e)
    {
        if (_allPacks.Count == 0) return;
        var candidates = _allPacks.Count > 1 && _selectedPack != null
            ? _allPacks.Where(p => p.Id != _selectedPack.Id).ToList()
            : _allPacks;
        var picked = candidates[_rng.Next(candidates.Count)];
        JumpToPack(picked);
        ShowToast(LocalizationManager.T("toast_random", picked.SchemeName), isError: false);
    }

    private void RebuildFamilyButtons()
    {
        FamilySelectorGrid.Children.Clear();

        var orderedFamilies = CursorPackCatalog.FamilyOrder
            .Where(f => _allPacks.Any(p => p.Family == f))
            .Concat(_allPacks.Select(p => p.Family).Distinct().Except(CursorPackCatalog.FamilyOrder))
            .ToList();

        if (orderedFamilies.Count > 0 && !orderedFamilies.Contains(_selectedFamily))
            _selectedFamily = orderedFamilies[0];

        foreach (var family in orderedFamilies)
        {
            bool isSelected = family == _selectedFamily;
            int count = _allPacks.Count(p => p.Family == family);
            var (icon, subKey, accent) = FamilyUiMeta.TryGetValue(family, out var m)
                ? m
                : ("🖱️", "", Color.FromRgb(0x8B, 0x5C, 0xF6));
            string sub = string.IsNullOrEmpty(subKey) ? $"{count}" : LocalizationManager.T(subKey);

            var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
            titleRow.Children.Add(new TextBlock
            {
                Text = icon,
                FontSize = 13,
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            titleRow.Children.Add(new TextBlock
            {
                Text = family,
                FontSize = 12,
                FontWeight = isSelected ? FontWeights.Bold : FontWeights.SemiBold,
                Foreground = isSelected ? Brushes.White : (Brush)FindResource("TextPrimaryBrush"),
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center
            });

            var subText = new TextBlock
            {
                Text = $"{sub} · {count}",
                FontSize = 10.2,
                Foreground = isSelected ? new SolidColorBrush(accent) : (Brush)FindResource("TextSecondaryBrush"),
                Margin = new Thickness(0, 3, 0, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            };

            var stack = new StackPanel();
            stack.Children.Add(titleRow);
            stack.Children.Add(subText);

            var btn = new Button
            {
                Content = stack,
                Margin = new Thickness(3),
                Padding = new Thickness(10, 8, 8, 8),
                Cursor = Cursors.Hand,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Background = isSelected ? new SolidColorBrush(Color.FromRgb(0x24, 0x2A, 0x3D)) : new SolidColorBrush(Color.FromRgb(0x18, 0x1C, 0x28)),
                BorderBrush = isSelected ? new SolidColorBrush(accent) : (Brush)FindResource("BorderSubtleBrush"),
                BorderThickness = new Thickness(isSelected ? 1.6 : 1),
                Template = CreateRoundedButtonTemplate(10, HorizontalAlignment.Left)
            };

            btn.Click += (_, _) =>
            {
                _selectedFamily = family;
                RebuildFamilyButtons();
                UpdateModeControlsVisibility();
                RebuildColorSwatchesAndSelect();
                SaveCurrentSettings();
            };

            FamilySelectorGrid.Children.Add(btn);
        }
    }

    private void UpdateModeControlsVisibility()
    {
        bool hasLightDark = FamilyHasLightDark(_selectedFamily);
        ModePanel.Visibility = hasLightDark ? Visibility.Visible : Visibility.Collapsed;
        ModeColumn.Width = hasLightDark ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        ModeGapColumn.Width = hasLightDark ? new GridLength(10) : new GridLength(0);

        if (_selectedFamily == "Bubbly (Ref)")
        {
            CustomColorCard.Visibility = Visibility.Visible;
            TxtCustomTitle.Text = LocalizationManager.T("custom_bubbly_hdr");
            BtnGenerateCustom.Content = LocalizationManager.T("custom_bubbly_btn");
        }
        else if (_selectedFamily == "Neon Cyber")
        {
            CustomColorCard.Visibility = Visibility.Visible;
            TxtCustomTitle.Text = LocalizationManager.T("custom_neon_hdr");
            BtnGenerateCustom.Content = LocalizationManager.T("custom_neon_btn");
        }
        else if (_selectedFamily == "Bubbly Pastel")
        {
            CustomColorCard.Visibility = Visibility.Visible;
            TxtCustomTitle.Text = LocalizationManager.T("custom_pastel_hdr");
            BtnGenerateCustom.Content = LocalizationManager.T("custom_pastel_btn");
        }
        else
        {
            CustomColorCard.Visibility = Visibility.Collapsed;
        }

        TxtColorHeader.Text = _selectedFamily is "Bubbly Pastel" or "Neon Cyber"
            ? LocalizationManager.T("color_hdr_palette")
            : LocalizationManager.T("color_hdr_spinner");
    }

    private void FilterChanged(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        RebuildColorSwatchesAndSelect();
        SaveCurrentSettings();
    }

    private void RebuildColorSwatchesAndSelect()
    {
        bool hasLightDark = FamilyHasLightDark(_selectedFamily);
        var matching = _allPacks
            .Where(p => p.Family == _selectedFamily &&
                        p.SizeLabel == CurrentSize &&
                        (!hasLightDark || p.ThemeMode == CurrentMode))
            .OrderBy(p => p.ColorFolder, StringComparer.OrdinalIgnoreCase)
            .ToList();

        ColorSwatchesPanel.Children.Clear();
        TxtColorCount.Text = LocalizationManager.T("options_count", matching.Count);

        if (matching.Count == 0)
        {
            _selectedPack = null;
            CursorCardsPanel.Children.Clear();
            return;
        }

        CursorPack toSelect = matching.FirstOrDefault(p => p.ColorFolder == _selectedColorFolder) ?? matching[0];
        _selectedColorFolder = toSelect.ColorFolder;

        foreach (var pack in matching)
        {
            bool isSelected = pack.Id == toSelect.Id;
            ColorSwatchesPanel.Children.Add(CreateColorSwatchButton(pack, isSelected));
        }

        SelectPack(toSelect);
    }

    private Button CreateColorSwatchButton(CursorPack pack, bool isSelected)
    {
        var grad = new LinearGradientBrush(pack.SwatchPrimary, pack.SwatchSecondary, 45);
        var dot = new Border
        {
            Width = 13,
            Height = 13,
            CornerRadius = new CornerRadius(6.5),
            Background = grad,
            Margin = new Thickness(0, 0, 6, 0)
        };

        var label = new TextBlock
        {
            Text = pack.ColorDisplayName,
            FontSize = 11.4,
            FontWeight = isSelected ? FontWeights.SemiBold : FontWeights.Normal,
            Foreground = isSelected ? Brushes.White : (Brush)FindResource("TextSecondaryBrush"),
            VerticalAlignment = VerticalAlignment.Center
        };

        var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(dot);
        sp.Children.Add(label);

        if (pack.IsCustom)
        {
            var delBtn = new Button
            {
                Content = "×",
                ToolTip = LocalizationManager.T("btn_delete_custom_tip"),
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0xFD, 0xA4, 0xAF)),
                Background = new SolidColorBrush(Color.FromRgb(0x3B, 0x1D, 0x26)),
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(5, 0, 5, 1),
                Margin = new Thickness(7, 0, 0, 0),
                Cursor = Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center,
                Template = CreateRoundedButtonTemplate(5, HorizontalAlignment.Center)
            };
            delBtn.Click += (s, args) =>
            {
                args.Handled = true;
                ConfirmAndDeleteCustomPack(pack);
            };
            sp.Children.Add(delBtn);
        }

        var btn = new Button
        {
            Content = sp,
            Tag = pack,
            Margin = new Thickness(0, 0, 5, 5),
            Padding = new Thickness(8, 5, pack.IsCustom ? 6 : 10, 5),
            Cursor = Cursors.Hand,
            Background = isSelected ? new SolidColorBrush(Color.FromRgb(0x28, 0x2E, 0x42)) : new SolidColorBrush(Color.FromRgb(0x19, 0x1D, 0x29)),
            BorderBrush = isSelected ? new SolidColorBrush(pack.SwatchPrimary) : (Brush)FindResource("BorderSubtleBrush"),
            BorderThickness = new Thickness(isSelected ? 1.5 : 1),
            Template = CreateRoundedButtonTemplate(9, HorizontalAlignment.Center)
        };

        btn.Click += (_, _) =>
        {
            _selectedColorFolder = pack.ColorFolder;
            RebuildColorSwatchesAndSelect();
            SaveCurrentSettings();
        };
        return btn;
    }

    private static ControlTemplate CreateRoundedButtonTemplate(double radius, HorizontalAlignment contentAlign)
    {
        var template = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
        border.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.SetBinding(Border.BorderThicknessProperty, new System.Windows.Data.Binding("BorderThickness") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.SetBinding(Border.PaddingProperty, new System.Windows.Data.Binding("Padding") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });

        var cp = new FrameworkElementFactory(typeof(ContentPresenter));
        cp.SetValue(HorizontalAlignmentProperty, contentAlign);
        cp.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(cp);

        template.VisualTree = border;
        return template;
    }

    private void SelectPack(CursorPack pack)
    {
        _selectedPack = pack;

        TxtSelectedTitle.Text = pack.SchemeName;
        var accentGrad = new LinearGradientBrush(pack.SwatchPrimary, pack.SwatchSecondary, 45);
        SelectedAccentDot.Fill = accentGrad;
        BtnApply.Background = accentGrad;
        BrandBadge.Background = accentGrad;
        BtnDeleteCustom.Visibility = pack.IsCustom ? Visibility.Visible : Visibility.Collapsed;
        UpdateFavoriteButtonState();
        UpdateScaleButtonHighlights();

        ChkAltPrecision.IsEnabled = !string.IsNullOrEmpty(pack.AltPrecisionPath);
        if (!ChkAltPrecision.IsEnabled)
            ChkAltPrecision.IsChecked = false;

        LoadSelectedPackAssets();
        BuildPreviewCards();
        BuildPlaygroundWidgets();
        UpdateInspector(_inspectedRole);
    }

    private void LoadSelectedPackAssets()
    {
        _parsedCursors.Clear();
        _liveWin32Cursors.Clear();
        if (_selectedPack == null) return;

        bool useAlt = ChkAltPrecision.IsChecked == true;
        int loadedCount = 0;

        foreach (var meta in CursorPackCatalog.AllRoles)
        {
            string filePath = _selectedPack.GetFileForRole(meta.Role, useAlt);
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                continue;

            try
            {
                _parsedCursors[meta.Role] = CursorBinaryCodec.ReadCursorFile(filePath, 96);
                _liveWin32Cursors[meta.Role] = Win32CursorHelper.TryLoadCursor(filePath);
                loadedCount++;
            }
            catch { }
        }

        int aniFrames = _parsedCursors.TryGetValue(CursorRole.Busy, out var busy) ? busy.Frames.Count : 0;
        TxtSelectedSubtitle.Text = LocalizationManager.T("subtitle_pack", loadedCount, aniFrames);
    }

    private (Brush CardBg, Brush CardBorder, Brush TitleFg, Brush SubFg) GetPreviewSurfaceBrushes()
    {
        bool useLightSurface;
        if (RbCanvasLight.IsChecked == true)
            useLightSurface = true;
        else if (RbCanvasDark.IsChecked == true)
            useLightSurface = false;
        else
            useLightSurface = _selectedPack?.ThemeMode == "Dark";

        if (useLightSurface)
        {
            return (
                new SolidColorBrush(Color.FromRgb(0xEA, 0xED, 0xF3)),
                new SolidColorBrush(Color.FromRgb(0xD2, 0xD8, 0xE4)),
                new SolidColorBrush(Color.FromRgb(0x18, 0x1B, 0x24)),
                new SolidColorBrush(Color.FromRgb(0x55, 0x5E, 0x72))
            );
        }

        bool isNeon = _selectedPack?.Family == "Neon Cyber";
        return (
            new SolidColorBrush(isNeon ? Color.FromRgb(0x11, 0x13, 0x1C) : Color.FromRgb(0x1B, 0x20, 0x2D)),
            new SolidColorBrush(isNeon ? Color.FromRgb(0x23, 0x29, 0x3D) : Color.FromRgb(0x2B, 0x32, 0x45)),
            new SolidColorBrush(Color.FromRgb(0xF3, 0xF5, 0xFA)),
            new SolidColorBrush(Color.FromRgb(0x95, 0x9F, 0xB6))
        );
    }

    private void BuildPreviewCards()
    {
        CursorCardsPanel.Children.Clear();
        _cardImages.Clear();
        _cardBorders.Clear();
        if (_selectedPack == null) return;

        var (cardBg, cardBorder, titleFg, subFg) = GetPreviewSurfaceBrushes();
        InspectorPreviewBox.Background = cardBg;

        foreach (var meta in CursorPackCatalog.AllRoles)
        {
            bool isInspected = meta.Role == _inspectedRole;

            var img = new Image
            {
                Width = 68,
                Height = 68,
                Margin = new Thickness(0, 8, 0, 8),
                Stretch = Stretch.Uniform
            };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);

            if (_parsedCursors.TryGetValue(meta.Role, out var parsed) && parsed.Frames.Count > 0)
                img.Source = parsed.Frames[0].Image;

            _cardImages[meta.Role] = img;

            var nameTxt = new TextBlock
            {
                Text = LocalizationManager.RoleName(meta.Role),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = titleFg,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };

            var fileTxt = new TextBlock
            {
                Text = meta.IsAnimated ? $"{meta.FileStem}.ani" : $"{meta.FileStem}.cur",
                FontSize = 10.5,
                Foreground = subFg,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 0)
            };

            var content = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            content.Children.Add(img);
            content.Children.Add(nameTxt);
            content.Children.Add(fileTxt);

            var border = new Border
            {
                Width = 148,
                Height = 136,
                Margin = new Thickness(0, 0, 12, 12),
                Padding = new Thickness(10, 6, 10, 10),
                CornerRadius = new CornerRadius(14),
                Background = cardBg,
                BorderBrush = isInspected ? new SolidColorBrush(_selectedPack.SwatchPrimary) : cardBorder,
                BorderThickness = new Thickness(isInspected ? 2 : 1),
                Child = content
            };

            if (_liveWin32Cursors.TryGetValue(meta.Role, out var liveCur) && liveCur != null)
                border.Cursor = liveCur;

            border.MouseLeftButtonUp += (_, _) =>
            {
                _inspectedRole = meta.Role;
                UpdateCardSelectionBorders();
                UpdateInspector(meta.Role);
            };

            _cardBorders[meta.Role] = border;
            CursorCardsPanel.Children.Add(border);
        }
    }

    private void UpdateCardSelectionBorders()
    {
        if (_selectedPack == null) return;
        var (_, cardBorder, _, _) = GetPreviewSurfaceBrushes();
        var accent = new SolidColorBrush(_selectedPack.SwatchPrimary);

        foreach (var (role, border) in _cardBorders)
        {
            bool sel = role == _inspectedRole;
            border.BorderBrush = sel ? accent : cardBorder;
            border.BorderThickness = new Thickness(sel ? 2 : 1);
        }
    }

    private void BuildPlaygroundWidgets()
    {
        PlaygroundGrid.Children.Clear();
        if (_selectedPack == null) return;

        var order = new (CursorRole Role, string Badge, bool IsInput)[]
        {
            (CursorRole.Pointer,     "Arrow",       false),
            (CursorRole.Link,        "Hand",        false),
            (CursorRole.Beam,        "IBeam",       true),
            (CursorRole.Working,     "AppStarting", false),
            (CursorRole.Busy,        "Wait",        false),
            (CursorRole.Help,        "Help",        false),
            (CursorRole.Unavailable, "No",          false),
            (CursorRole.Precision,   "Crosshair",   false),
            (CursorRole.Handwriting, "NWPen",       false),
            (CursorRole.Move,        "SizeAll",     false),
            (CursorRole.Horz,        "SizeWE",      false),
            (CursorRole.Vert,        "SizeNS",      false),
            (CursorRole.Dgn1,        "SizeNWSE",    false),
            (CursorRole.Dgn2,        "SizeNESW",    false),
            (CursorRole.Alternate,   "UpArrow",     false),
            (CursorRole.Person,      "Person",      false),
            (CursorRole.Pin,         "Pin",         false),
        };

        var accentBrush = new SolidColorBrush(_selectedPack.SwatchPrimary);

        foreach (var item in order)
        {
            var card = new Border
            {
                Width = 258,
                MinHeight = 96,
                Margin = new Thickness(0, 0, 12, 12),
                Padding = new Thickness(15, 13, 15, 13),
                CornerRadius = new CornerRadius(14),
                Background = new SolidColorBrush(Color.FromRgb(0x19, 0x1E, 0x2B)),
                BorderBrush = (Brush)FindResource("BorderSubtleBrush"),
                BorderThickness = new Thickness(1)
            };

            if (_liveWin32Cursors.TryGetValue(item.Role, out var liveCur) && liveCur != null)
                card.Cursor = liveCur;

            var sp = new StackPanel();
            var topRow = new DockPanel();
            topRow.Children.Add(new TextBlock
            {
                Text = LocalizationManager.RoleName(item.Role),
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)FindResource("TextPrimaryBrush")
            });

            var badge = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x25, 0x2B, 0x3D)),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(7, 2, 7, 2),
                HorizontalAlignment = HorizontalAlignment.Right,
                Child = new TextBlock { Text = item.Badge, FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = accentBrush }
            };
            DockPanel.SetDock(badge, Dock.Right);
            topRow.Children.Add(badge);

            sp.Children.Add(topRow);
            sp.Children.Add(new TextBlock
            {
                Text = LocalizationManager.RoleDesc(item.Role),
                FontSize = 11.8,
                Foreground = (Brush)FindResource("TextSecondaryBrush"),
                Margin = new Thickness(0, 5, 0, 0),
                TextWrapping = TextWrapping.Wrap
            });

            if (item.IsInput)
            {
                var tb = new TextBox
                {
                    Text = LocalizationManager.T("playground_input"),
                    Style = (Style)FindResource("ModernTextBoxStyle"),
                    Margin = new Thickness(0, 9, 0, 0),
                    FontSize = 12
                };
                if (_liveWin32Cursors.TryGetValue(CursorRole.Beam, out var beamCur) && beamCur != null)
                    tb.Cursor = beamCur;
                sp.Children.Add(tb);
            }

            card.Child = sp;
            card.MouseEnter += (_, _) => card.BorderBrush = accentBrush;
            card.MouseLeave += (_, _) => card.BorderBrush = (Brush)FindResource("BorderSubtleBrush");

            PlaygroundGrid.Children.Add(card);
        }
    }

    private void UpdateInspector(CursorRole role)
    {
        var meta = CursorPackCatalog.AllRoles.First(r => r.Role == role);
        string ext = meta.IsAnimated ? ".ani" : ".cur";
        TxtInspectName.Text = $"{LocalizationManager.RoleName(role)} ({meta.FileStem}{ext})";

        if (!_parsedCursors.TryGetValue(role, out var parsed) || parsed.Frames.Count == 0)
        {
            ImgInspector.Source = null;
            TxtInspectType.Text = LocalizationManager.T("inspect_missing");
            TxtInspectMeta.Text = LocalizationManager.T("inspect_missing_meta");
            HotspotOverlay.Visibility = Visibility.Collapsed;
            return;
        }

        var frame = parsed.Frames[0];
        ImgInspector.Source = frame.Image;
        TxtInspectType.Text = parsed.IsAnimated
            ? LocalizationManager.T("inspect_anim", parsed.Frames.Count)
            : LocalizationManager.T("inspect_static");

        string sizesStr = string.Join(", ", parsed.AvailableSizes.Select(s => $"{s}px"));
        TxtInspectMeta.Text = LocalizationManager.T("inspect_meta", frame.HotspotX, frame.HotspotY, frame.Width, frame.Height, sizesStr);

        double px = (frame.HotspotX / (double)Math.Max(1, frame.Width)) * 54.0;
        double py = (frame.HotspotY / (double)Math.Max(1, frame.Height)) * 54.0;

        HotspotLineH.X1 = 0; HotspotLineH.X2 = 54; HotspotLineH.Y1 = py; HotspotLineH.Y2 = py;
        HotspotLineV.X1 = px; HotspotLineV.X2 = px; HotspotLineV.Y1 = 0; HotspotLineV.Y2 = 54;
        Canvas.SetLeft(HotspotDot, px - 2.5);
        Canvas.SetTop(HotspotDot, py - 2.5);
        HotspotOverlay.Visibility = ChkShowHotspot.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void AnimTimer_Tick(object? sender, EventArgs e)
    {
        _animTick++;
        foreach (var role in new[] { CursorRole.Working, CursorRole.Busy })
        {
            if (!_parsedCursors.TryGetValue(role, out var parsed) || !parsed.IsAnimated || parsed.Frames.Count <= 1)
                continue;

            int divisor = Math.Max(1, parsed.JiffyRate / 2);
            int idx = (_animTick / divisor) % parsed.Frames.Count;
            var imgSrc = parsed.Frames[idx].Image;

            if (_cardImages.TryGetValue(role, out var cardImg))
                cardImg.Source = imgSrc;

            if (_inspectedRole == role)
                ImgInspector.Source = imgSrc;
        }
    }

    private void BtnDeleteCustom_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedPack == null || !_selectedPack.IsCustom) return;
        ConfirmAndDeleteCustomPack(_selectedPack);
    }

    private void ConfirmAndDeleteCustomPack(CursorPack pack)
    {
        if (!pack.IsCustom) return;

        var res = MessageBox.Show(
            this,
            LocalizationManager.T("confirm_delete_msg", pack.SchemeName),
            LocalizationManager.T("confirm_delete_title"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (res != MessageBoxResult.Yes) return;

        try
        {
            CursorPackCatalog.DeleteCustomPack(pack);
            _settings.FavoritePackIds.Remove(pack.Id);
            if (_selectedColorFolder == pack.ColorFolder)
                _selectedColorFolder = null;

            RefreshCatalog();
            RebuildFavoritesPanel();
            RebuildFamilyButtons();
            RebuildColorSwatchesAndSelect();
            SaveCurrentSettings();
            ShowToast(LocalizationManager.T("toast_deleted", pack.SchemeName), isError: false);
        }
        catch (Exception ex)
        {
            ShowToast(LocalizationManager.T("toast_error", ex.Message), isError: true);
        }
    }

    private void BtnApply_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedPack == null) return;
        try
        {
            bool useAlt = ChkAltPrecision.IsChecked == true;
            WindowsCursorApplier.ApplyPack(_selectedPack, useAlt, _selectedScalePx);
            RefreshSystemStatus();
            ShowToast(LocalizationManager.T("toast_applied", _selectedPack.SchemeName), isError: false);
        }
        catch (Exception ex)
        {
            ShowToast(LocalizationManager.T("toast_error", ex.Message), isError: true);
        }
    }

    private void BtnResetDefault_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            WindowsCursorApplier.ResetToWindowsDefault();
            RefreshSystemStatus();
            ShowToast(LocalizationManager.T("toast_reset"), isError: false);
        }
        catch (Exception ex)
        {
            ShowToast(LocalizationManager.T("toast_error", ex.Message), isError: true);
        }
    }

    private void BtnCursorScale_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int sizePx))
        {
            try
            {
                _selectedScalePx = sizePx;
                WindowsCursorApplier.SetCursorBaseSize(sizePx);
                RefreshSystemStatus();
                ShowToast(LocalizationManager.T("toast_scale", sizePx), isError: false);
            }
            catch (Exception ex)
            {
                ShowToast(LocalizationManager.T("toast_error", ex.Message), isError: true);
            }
        }
    }

    private void CustomHexChanged(object sender, TextChangedEventArgs e)
    {
        if (_isInitializing) return;
        if (TryParseColor(TxtCustomHex1.Text, out var c1))
            SwatchCustom1.Background = new SolidColorBrush(c1);
        if (TryParseColor(TxtCustomHex2.Text, out var c2))
            SwatchCustom2.Background = new SolidColorBrush(c2);
    }

    private async void BtnGenerateCustom_Click(object sender, RoutedEventArgs e)
    {
        if (!TryParseColor(TxtCustomHex1.Text, out var c1) || !TryParseColor(TxtCustomHex2.Text, out var c2))
        {
            ShowToast(LocalizationManager.T("toast_hex_invalid"), isError: true);
            return;
        }

        string family = _selectedFamily;
        bool isDark = CurrentMode == "Dark";
        bool isSmall = CurrentSize == "Small";
        BtnGenerateCustom.IsEnabled = false;
        BtnGenerateCustom.Content = LocalizationManager.T("custom_generating");

        try
        {
            CursorPack newPack = await RunOnStaAsync(() => family switch
            {
                "Neon Cyber"    => DesignerPacksGenerator.GenerateCustomNeonPack(_workspaceRoot, isSmall, c1, c2),
                "Bubbly Pastel" => DesignerPacksGenerator.GenerateCustomPastelPack(_workspaceRoot, isSmall, c1, c2),
                _               => BubblyGenerator.GenerateCustomColorPack(_workspaceRoot, isDark, isSmall, c1, c2)
            });

            RefreshCatalog();
            RebuildFamilyButtons();
            _selectedColorFolder = newPack.ColorFolder;
            RebuildColorSwatchesAndSelect();
            SaveCurrentSettings();
            ShowToast(LocalizationManager.T("toast_generated", newPack.SchemeName), isError: false);
        }
        catch (Exception ex)
        {
            ShowToast(LocalizationManager.T("toast_error", ex.Message), isError: true);
        }
        finally
        {
            BtnGenerateCustom.IsEnabled = true;
            UpdateModeControlsVisibility();
        }
    }

    private void AltPrecisionChanged(object sender, RoutedEventArgs e)
    {
        if (_isInitializing || _selectedPack == null) return;
        LoadSelectedPackAssets();
        BuildPreviewCards();
        BuildPlaygroundWidgets();
        UpdateInspector(_inspectedRole);
    }

    private void MainTabChanged(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        bool showPreview = RbTabPreview.IsChecked == true;
        PreviewTabScroll.Visibility = showPreview ? Visibility.Visible : Visibility.Collapsed;
        PlaygroundTabScroll.Visibility = showPreview ? Visibility.Collapsed : Visibility.Visible;
    }

    private void CanvasBgChanged(object sender, RoutedEventArgs e)
    {
        if (_isInitializing || _selectedPack == null) return;
        BuildPreviewCards();
        SaveCurrentSettings();
    }

    private void HotspotToggleChanged(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        HotspotOverlay.Visibility = ChkShowHotspot.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        SaveCurrentSettings();
    }

    private void BtnOpenFolder_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedPack == null || !Directory.Exists(_selectedPack.AniDir)) return;
        Process.Start(new ProcessStartInfo("explorer.exe", _selectedPack.AniDir) { UseShellExecute = true });
    }

    private void ShowToast(string message, bool isError)
    {
        TxtToast.Text = message;
        ToastBanner.Background = isError
            ? new SolidColorBrush(Color.FromRgb(0x31, 0x18, 0x1E))
            : new SolidColorBrush(Color.FromRgb(0x16, 0x2B, 0x23));
        ToastBanner.BorderBrush = isError
            ? new SolidColorBrush(Color.FromRgb(0xE1, 0x1D, 0x48))
            : new SolidColorBrush(Color.FromRgb(0x10, 0xB9, 0x81));
        TxtToast.Foreground = isError
            ? new SolidColorBrush(Color.FromRgb(0xFD, 0xA4, 0xAF))
            : new SolidColorBrush(Color.FromRgb(0xA7, 0xF3, 0xD0));
        ToastBanner.Visibility = Visibility.Visible;
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private static Task<T> RunOnStaAsync<T>(Func<T> func)
    {
        var tcs = new TaskCompletionSource<T>();
        var thread = new Thread(() =>
        {
            try { tcs.SetResult(func()); }
            catch (Exception ex) { tcs.SetException(ex); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        return tcs.Task;
    }

    private static bool TryParseColor(string? text, out Color color)
    {
        color = Colors.MediumPurple;
        if (string.IsNullOrWhiteSpace(text)) return false;
        string hex = text.Trim().TrimStart('#');
        if (hex.Length != 6) return false;
        if (byte.TryParse(hex[..2], System.Globalization.NumberStyles.HexNumber, null, out byte r) &&
            byte.TryParse(hex[2..4], System.Globalization.NumberStyles.HexNumber, null, out byte g) &&
            byte.TryParse(hex[4..6], System.Globalization.NumberStyles.HexNumber, null, out byte b))
        {
            color = Color.FromRgb(r, g, b);
            return true;
        }
        return false;
    }
}
