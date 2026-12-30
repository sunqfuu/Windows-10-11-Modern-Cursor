using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CursorCore;

public sealed record PastelTheme(
    string FolderName,
    string DisplayName,
    Color FillColor,
    Color OutlineColor,
    Color SpinnerStart,
    Color SpinnerEnd
);

public sealed record NeonTheme(
    string FolderName,
    string DisplayName,
    Color NeonStart,
    Color NeonEnd,
    bool IsDualGradient = false
);

public static class DesignerPacksGenerator
{
    private const int CanvasSize = BubblyGenerator.CanvasSize;

    public static readonly IReadOnlyList<PastelTheme> PastelThemes =
    [
        new("01_sakura",   "Sakura Pink",    Rgb(0xFF, 0xE4, 0xEF), Rgb(0x7A, 0x1F, 0x4A), Rgb(0xFF, 0x8F, 0xC1), Rgb(0xE1, 0x1D, 0x74)),
        new("02_matcha",   "Matcha Mint",    Rgb(0xDC, 0xFC, 0xE7), Rgb(0x14, 0x53, 0x2D), Rgb(0x6E, 0xE7, 0xB7), Rgb(0x05, 0x96, 0x69)),
        new("03_sky",      "Sky Cloud",      Rgb(0xE0, 0xF2, 0xFE), Rgb(0x0C, 0x4A, 0x6E), Rgb(0x7D, 0xD3, 0xFC), Rgb(0x02, 0x84, 0xC7)),
        new("04_lavender", "Lavender Dream", Rgb(0xF3, 0xE8, 0xFF), Rgb(0x4C, 0x1D, 0x95), Rgb(0xC4, 0xB5, 0xFD), Rgb(0x7C, 0x3A, 0xED)),
        new("05_peach",    "Peach Cream",    Rgb(0xFF, 0xED, 0xD5), Rgb(0x7C, 0x2D, 0x12), Rgb(0xFD, 0xBA, 0x74), Rgb(0xEA, 0x58, 0x0C)),
        new("06_lemon",    "Lemon Butter",   Rgb(0xFE, 0xF9, 0xC3), Rgb(0x6B, 0x44, 0x0E), Rgb(0xFD, 0xE0, 0x47), Rgb(0xD9, 0x77, 0x06)),
        new("07_nordic",   "Nordic Frost",   Rgb(0xE5, 0xEC, 0xF6), Rgb(0x2E, 0x34, 0x40), Rgb(0x88, 0xC0, 0xD0), Rgb(0x5E, 0x81, 0xAC)),
        new("08_mocha",    "Mocha Latte",    Rgb(0xF5, 0xEB, 0xDF), Rgb(0x44, 0x2A, 0x1E), Rgb(0xD6, 0xA8, 0x7C), Rgb(0x9A, 0x5B, 0x25)),
    ];

    public static readonly IReadOnlyList<NeonTheme> NeonThemes =
    [
        new("01_cyber_cyan",    "Cyber Cyan",    Rgb(0x00, 0xF5, 0xFF), Rgb(0x00, 0xA8, 0xFF)),
        new("02_plasma_purple", "Plasma Purple", Rgb(0xC0, 0x6C, 0xFF), Rgb(0x7B, 0x2C, 0xFF)),
        new("03_hyper_pink",    "Hyper Pink",    Rgb(0xFF, 0x4D, 0xA6), Rgb(0xFF, 0x00, 0x6E)),
        new("04_matrix_green",  "Matrix Green",  Rgb(0x39, 0xFF, 0x88), Rgb(0x00, 0xC8, 0x53)),
        new("05_solar_orange",  "Solar Orange",  Rgb(0xFF, 0xAA, 0x22), Rgb(0xFF, 0x4D, 0x00)),
        new("06_crimson_blade", "Crimson Blade", Rgb(0xFF, 0x4D, 0x6D), Rgb(0xE1, 0x06, 0x2C)),
        new("07_electric_gold", "Electric Gold", Rgb(0xFF, 0xEB, 0x3B), Rgb(0xFF, 0x98, 0x00)),
        new("08_synthwave",     "Synthwave",     Rgb(0xFF, 0x2A, 0x85), Rgb(0x00, 0xF5, 0xFF), IsDualGradient: true),
    ];

    public static readonly IReadOnlyList<SpinnerPalette> GlassPalettes =
    [
        new("01_crystal_blue",  "Crystal Blue",  Rgb(0x7D, 0xD3, 0xFC), Rgb(0x02, 0x84, 0xC7)),
        new("02_amethyst",      "Amethyst",      Rgb(0xC4, 0xB5, 0xFD), Rgb(0x7C, 0x3A, 0xED)),
        new("03_emerald_glass", "Emerald Glass", Rgb(0x6E, 0xE7, 0xB7), Rgb(0x05, 0x96, 0x69)),
        new("04_ruby",          "Ruby",          Rgb(0xFD, 0xA4, 0xAF), Rgb(0xE1, 0x1D, 0x48)),
        new("05_topaz",         "Topaz",         Rgb(0xFD, 0xE0, 0x47), Rgb(0xEA, 0x58, 0x0C)),
        new("06_rose_quartz",   "Rose Quartz",   Rgb(0xF9, 0xA8, 0xD4), Rgb(0xDB, 0x27, 0x77)),
        new("07_aqua",          "Aqua",          Rgb(0x67, 0xE8, 0xF9), Rgb(0x0D, 0x94, 0x88)),
        new("08_prism",         "Prism",         Rgb(0xF4, 0x72, 0xB6), Rgb(0x38, 0xBD, 0xF8), IsDualHueGradient: true),
    ];

    public static readonly IReadOnlyList<SpinnerPalette> SharpPalettes =
    [
        new("01_cobalt",  "Cobalt",  Rgb(0x60, 0xA5, 0xFA), Rgb(0x25, 0x63, 0xEB)),
        new("02_violet",  "Violet",  Rgb(0xA7, 0x8B, 0xFA), Rgb(0x6D, 0x28, 0xD9)),
        new("03_emerald", "Emerald", Rgb(0x34, 0xD3, 0x99), Rgb(0x05, 0x96, 0x69)),
        new("04_crimson", "Crimson", Rgb(0xFB, 0x71, 0x85), Rgb(0xE1, 0x1D, 0x48)),
        new("05_amber",   "Amber",   Rgb(0xFB, 0xBF, 0x24), Rgb(0xD9, 0x77, 0x06)),
        new("06_rose",    "Rose",    Rgb(0xF4, 0x72, 0xB6), Rgb(0xDB, 0x27, 0x77)),
        new("07_cyan",    "Cyan",    Rgb(0x22, 0xD3, 0xEE), Rgb(0x02, 0x84, 0xC7)),
        new("08_mono",    "Mono",    Rgb(0xE2, 0xE8, 0xF0), Rgb(0x64, 0x74, 0x8B)),
    ];

    private static readonly Dictionary<CursorRole, (double X, double Y)> SharpHotspots = new()
    {
        [CursorRole.Pointer]     = (34.0, 20.0),
        [CursorRole.Help]        = (22.0, 22.0),
        [CursorRole.Working]     = (22.0, 22.0),
        [CursorRole.Busy]        = (80.0, 80.0),
        [CursorRole.Precision]   = (80.0, 80.0),
        [CursorRole.Beam]        = (80.0, 80.0),
        [CursorRole.Handwriting] = (26.0, 26.0),
        [CursorRole.Unavailable] = (80.0, 80.0),
        [CursorRole.Vert]        = (80.0, 80.0),
        [CursorRole.Horz]        = (80.0, 80.0),
        [CursorRole.Dgn1]        = (80.0, 80.0),
        [CursorRole.Dgn2]        = (80.0, 80.0),
        [CursorRole.Move]        = (80.0, 80.0),
        [CursorRole.Alternate]   = (80.0, 22.0),
        [CursorRole.Link]        = (64.0, 18.0),
        [CursorRole.Person]      = (44.0, 20.0),
        [CursorRole.Pin]         = (44.0, 20.0),
    };

    private static Color Rgb(byte r, byte g, byte b) => Color.FromRgb(r, g, b);

    public static void GenerateAllNewFamilies(string workspaceRoot, MasterCursorSet masterLight, Action<string>? log = null)
    {
        GeneratePastelFamily(workspaceRoot, masterLight, log);
        GenerateNeonFamily(workspaceRoot, masterLight, log);
        GenerateGlassFamily(workspaceRoot, masterLight, log);
        GenerateSharpMinimalFamily(workspaceRoot, log);
    }

    // =========================================================================
    // 1. BUBBLY PASTEL FAMILY (Full-body pastel colorways + tinted outlines!)
    // =========================================================================
    private static void GeneratePastelFamily(string workspaceRoot, MasterCursorSet masterLight, Action<string>? log)
    {
        string outRoot = Path.Combine(workspaceRoot, "Windows Modern Cursor Project - Pastel");
        Directory.CreateDirectory(outRoot);
        log?.Invoke("Generating Bubbly Pastel family (8 full-body pastel themes × Regular & Small)...");

        foreach (bool isSmall in new[] { false, true })
        {
            string sizeFolder = isSmall ? "small size" : "regular size";
            double scale = isSmall ? 0.80 : 1.00;
            string sizeDir = Path.Combine(outRoot, "pastel", sizeFolder);

            Parallel.ForEach(PastelThemes, theme =>
            {
                WritePastelThemeToDisk(sizeDir, sizeFolder, scale, theme, masterLight);
            });
        }

        GenerateSelfContainedPreviewSheet(
            outRoot, "pastel",
            "Bubbly Pastel Collection",
            "8 AESTHETIC FULL-BODY PASTEL THEMES · ALL 17 CURSORS · MULTI-DPI",
            isDarkCanvas: true,
            PastelThemes.Select(t => (t.FolderName, t.DisplayName)).ToList(),
            Path.Combine(outRoot, "Preview - Pastel.png"));
    }

    public static CursorPack GenerateCustomPastelPack(string workspaceRoot, bool isSmall, Color fillColor, Color outlineColor)
    {
        var masterLight = BubblyGenerator.LoadMasterLightSetOrFallback(workspaceRoot);
        string outRoot = Path.Combine(workspaceRoot, "Windows Modern Cursor Project - Pastel");
        string sizeFolder = isSmall ? "small size" : "regular size";
        double scale = isSmall ? 0.80 : 1.00;
        string sizeDir = Path.Combine(outRoot, "pastel", sizeFolder);

        string hex = $"{fillColor.R:X2}{fillColor.G:X2}{fillColor.B:X2}";
        string folder = $"99_custom_{hex.ToLowerInvariant()}";
        var theme = new PastelTheme(folder, $"Custom #{hex}", fillColor, outlineColor, fillColor, outlineColor);
        WritePastelThemeToDisk(sizeDir, sizeFolder, scale, theme, masterLight);

        return CursorPackCatalog.DiscoverAllPacks(workspaceRoot).First(p =>
            p.Family == "Bubbly Pastel" &&
            p.SizeLabel.Equals(isSmall ? "Small" : "Regular", StringComparison.OrdinalIgnoreCase) &&
            p.ColorFolder.Equals(folder, StringComparison.OrdinalIgnoreCase));
    }

    private static void WritePastelThemeToDisk(string sizeDir, string sizeFolder, double scale, PastelTheme theme, MasterCursorSet masterLight)
    {
        string themeDir = Path.Combine(sizeDir, theme.FolderName);
        Directory.CreateDirectory(themeDir);

        foreach (var meta in CursorPackCatalog.AllRoles.Where(r => !r.IsAnimated))
        {
            var styled = StyleToPastel(masterLight.StaticCursors[meta.Role], meta.Role, theme);
            var hs = BubblyGenerator.RefHotspots[meta.Role];
            File.WriteAllBytes(Path.Combine(themeDir, meta.FileStem + ".cur"), BubblyGenerator.BuildMultiDpiCur(styled, hs.X, hs.Y, scale));
        }

        var pal = new SpinnerPalette(theme.FolderName, theme.DisplayName, theme.SpinnerStart, theme.SpinnerEnd);
        var hsW = BubblyGenerator.RefHotspots[CursorRole.Working];
        var hsB = BubblyGenerator.RefHotspots[CursorRole.Busy];

        var wFrames = new byte[masterLight.WorkingFrames.Length][];
        for (int i = 0; i < wFrames.Length; i++)
        {
            var styled = BubblyGenerator.RecolorSpinner(StyleToPastel(masterLight.WorkingFrames[i], CursorRole.Working, theme), pal);
            wFrames[i] = BubblyGenerator.BuildMultiDpiCur(styled, hsW.X, hsW.Y, scale);
        }

        var bFrames = new byte[masterLight.BusyFrames.Length][];
        for (int i = 0; i < bFrames.Length; i++)
        {
            var styled = BubblyGenerator.RecolorSpinner(StyleToPastel(masterLight.BusyFrames[i], CursorRole.Busy, theme), pal);
            bFrames[i] = BubblyGenerator.BuildMultiDpiCur(styled, hsB.X, hsB.Y, scale);
        }

        File.WriteAllBytes(Path.Combine(themeDir, "working.ani"), CursorBinaryCodec.EncodeAni(wFrames, jiffyRate: 2));
        File.WriteAllBytes(Path.Combine(themeDir, "busy.ani"), CursorBinaryCodec.EncodeAni(bFrames, jiffyRate: 2));
        File.WriteAllText(Path.Combine(themeDir, "Install.inf"),
            BubblyGenerator.BuildInstallInf("pastel", "Bubbly Pastel", "pastel", sizeFolder, theme.FolderName, theme.DisplayName, selfContained: true),
            Encoding.UTF8);
    }

    private static byte[] StyleToPastel(byte[] lightPixels, CursorRole role, PastelTheme theme)
    {
        var clean = BubblyGenerator.StripDropShadow(lightPixels);
        var dst = new byte[clean.Length];

        for (int i = 0; i < clean.Length; i += 4)
        {
            byte a = clean[i + 3];
            if (a == 0) continue;

            double b = clean[i], g = clean[i + 1], r = clean[i + 2];
            double maxC = Math.Max(r, Math.Max(g, b));
            double minC = Math.Min(r, Math.Min(g, b));
            double chroma = maxC - minC;
            double sat = maxC > 1 ? chroma / maxC : 0;

            if (chroma > 36 && sat > 0.22)
            {
                // Preserve vibrant red / spinner pixels (spinner will be recolored cleanly right after)
                dst[i] = (byte)b;
                dst[i + 1] = (byte)g;
                dst[i + 2] = (byte)r;
                dst[i + 3] = a;
            }
            else
            {
                double lum = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0;
                double t = Math.Clamp((lum - 0.11) / 0.87, 0.0, 1.0);
                // Map dark outline (t=0) -> theme.OutlineColor, white fill (t=1) -> theme.FillColor
                dst[i] = BubblyGenerator.ClampByte(BubblyGenerator.Lerp(theme.OutlineColor.B, theme.FillColor.B, t));
                dst[i + 1] = BubblyGenerator.ClampByte(BubblyGenerator.Lerp(theme.OutlineColor.G, theme.FillColor.G, t));
                dst[i + 2] = BubblyGenerator.ClampByte(BubblyGenerator.Lerp(theme.OutlineColor.R, theme.FillColor.R, t));
                dst[i + 3] = a;
            }
        }

        var tintedShadow = Rgb((byte)(theme.OutlineColor.R / 2), (byte)(theme.OutlineColor.G / 2), (byte)(theme.OutlineColor.B / 2));
        return BubblyGenerator.ApplyDropShadow(dst, offsetX: 3.5, offsetY: 5.5, sigma: 5.0, opacity: 0.26, shadowColor: tintedShadow);
    }

    // =========================================================================
    // 2. NEON CYBER FAMILY (Deep obsidian core + vivid glowing neon outline!)
    // =========================================================================
    private static void GenerateNeonFamily(string workspaceRoot, MasterCursorSet masterLight, Action<string>? log)
    {
        string outRoot = Path.Combine(workspaceRoot, "Windows Modern Cursor Project - Neon");
        Directory.CreateDirectory(outRoot);
        log?.Invoke("Generating Neon Cyber family (8 glowing neon themes × Regular & Small)...");

        foreach (bool isSmall in new[] { false, true })
        {
            string sizeFolder = isSmall ? "small size" : "regular size";
            double scale = isSmall ? 0.80 : 1.00;
            string sizeDir = Path.Combine(outRoot, "neon", sizeFolder);

            Parallel.ForEach(NeonThemes, theme =>
            {
                WriteNeonThemeToDisk(sizeDir, sizeFolder, scale, theme, masterLight);
            });
        }

        GenerateSelfContainedPreviewSheet(
            outRoot, "neon",
            "Neon Cyber Collection",
            "8 GLOWING DARK-CORE NEON THEMES · ALL 17 CURSORS · MULTI-DPI",
            isDarkCanvas: true,
            NeonThemes.Select(t => (t.FolderName, t.DisplayName)).ToList(),
            Path.Combine(outRoot, "Preview - Neon.png"));
    }

    public static CursorPack GenerateCustomNeonPack(string workspaceRoot, bool isSmall, Color neonStart, Color neonEnd)
    {
        var masterLight = BubblyGenerator.LoadMasterLightSetOrFallback(workspaceRoot);
        string outRoot = Path.Combine(workspaceRoot, "Windows Modern Cursor Project - Neon");
        string sizeFolder = isSmall ? "small size" : "regular size";
        double scale = isSmall ? 0.80 : 1.00;
        string sizeDir = Path.Combine(outRoot, "neon", sizeFolder);

        string hex = $"{neonStart.R:X2}{neonStart.G:X2}{neonStart.B:X2}";
        string folder = $"99_custom_{hex.ToLowerInvariant()}";
        bool dual = Math.Abs(neonStart.R - neonEnd.R) + Math.Abs(neonStart.G - neonEnd.G) + Math.Abs(neonStart.B - neonEnd.B) > 120;
        var theme = new NeonTheme(folder, $"Custom #{hex}", neonStart, neonEnd, dual);
        WriteNeonThemeToDisk(sizeDir, sizeFolder, scale, theme, masterLight);

        return CursorPackCatalog.DiscoverAllPacks(workspaceRoot).First(p =>
            p.Family == "Neon Cyber" &&
            p.SizeLabel.Equals(isSmall ? "Small" : "Regular", StringComparison.OrdinalIgnoreCase) &&
            p.ColorFolder.Equals(folder, StringComparison.OrdinalIgnoreCase));
    }

    private static void WriteNeonThemeToDisk(string sizeDir, string sizeFolder, double scale, NeonTheme theme, MasterCursorSet masterLight)
    {
        string themeDir = Path.Combine(sizeDir, theme.FolderName);
        Directory.CreateDirectory(themeDir);

        foreach (var meta in CursorPackCatalog.AllRoles.Where(r => !r.IsAnimated))
        {
            var styled = StyleToNeon(masterLight.StaticCursors[meta.Role], meta.Role, theme);
            var hs = BubblyGenerator.RefHotspots[meta.Role];
            File.WriteAllBytes(Path.Combine(themeDir, meta.FileStem + ".cur"), BubblyGenerator.BuildMultiDpiCur(styled, hs.X, hs.Y, scale));
        }

        var pal = new SpinnerPalette(theme.FolderName, theme.DisplayName, theme.NeonStart, theme.NeonEnd, theme.IsDualGradient);
        var hsW = BubblyGenerator.RefHotspots[CursorRole.Working];
        var hsB = BubblyGenerator.RefHotspots[CursorRole.Busy];

        var wFrames = new byte[masterLight.WorkingFrames.Length][];
        for (int i = 0; i < wFrames.Length; i++)
        {
            var styled = StyleToNeon(BubblyGenerator.RecolorSpinner(masterLight.WorkingFrames[i], pal), CursorRole.Working, theme);
            wFrames[i] = BubblyGenerator.BuildMultiDpiCur(styled, hsW.X, hsW.Y, scale);
        }

        var bFrames = new byte[masterLight.BusyFrames.Length][];
        for (int i = 0; i < bFrames.Length; i++)
        {
            var styled = StyleToNeon(BubblyGenerator.RecolorSpinner(masterLight.BusyFrames[i], pal), CursorRole.Busy, theme);
            bFrames[i] = BubblyGenerator.BuildMultiDpiCur(styled, hsB.X, hsB.Y, scale);
        }

        File.WriteAllBytes(Path.Combine(themeDir, "working.ani"), CursorBinaryCodec.EncodeAni(wFrames, jiffyRate: 2));
        File.WriteAllBytes(Path.Combine(themeDir, "busy.ani"), CursorBinaryCodec.EncodeAni(bFrames, jiffyRate: 2));
        File.WriteAllText(Path.Combine(themeDir, "Install.inf"),
            BubblyGenerator.BuildInstallInf("neon", "Neon Cyber", "neon", sizeFolder, theme.FolderName, theme.DisplayName, selfContained: true),
            Encoding.UTF8);
    }

    private static byte[] StyleToNeon(byte[] lightPixels, CursorRole role, NeonTheme theme)
    {
        var clean = BubblyGenerator.StripDropShadow(lightPixels);
        var art = new byte[clean.Length];

        const double coreR = 13, coreG = 15, coreB = 24; // #0D0F18 deep cyber obsidian

        for (int y = 0; y < CanvasSize; y++)
        {
            for (int x = 0; x < CanvasSize; x++)
            {
                int i = (y * CanvasSize + x) * 4;
                byte a = clean[i + 3];
                if (a == 0) continue;

                double b = clean[i], g = clean[i + 1], r = clean[i + 2];
                double maxC = Math.Max(r, Math.Max(g, b));
                double minC = Math.Min(r, Math.Min(g, b));
                double chroma = maxC - minC;
                double sat = maxC > 1 ? chroma / maxC : 0;

                double gradT = theme.IsDualGradient
                    ? Math.Clamp((x * 0.65 + y * 0.35) / CanvasSize, 0.0, 1.0)
                    : Math.Clamp((x + y) / (CanvasSize * 2.0), 0.0, 1.0);

                double neonR = BubblyGenerator.Lerp(theme.NeonStart.R, theme.NeonEnd.R, gradT);
                double neonG = BubblyGenerator.Lerp(theme.NeonStart.G, theme.NeonEnd.G, gradT);
                double neonB = BubblyGenerator.Lerp(theme.NeonStart.B, theme.NeonEnd.B, gradT);

                if (chroma > 36 && sat > 0.22)
                {
                    // Colored spinner or red no-sign — keep vivid, blend white halo AA into obsidian
                    if (sat < 0.45 && maxC > 190)
                    {
                        double w = Math.Clamp((sat - 0.22) / 0.23, 0.0, 1.0);
                        art[i] = BubblyGenerator.ClampByte(BubblyGenerator.Lerp(coreB, b, w));
                        art[i + 1] = BubblyGenerator.ClampByte(BubblyGenerator.Lerp(coreG, g, w));
                        art[i + 2] = BubblyGenerator.ClampByte(BubblyGenerator.Lerp(coreR, r, w));
                        art[i + 3] = a;
                    }
                    else
                    {
                        art[i] = (byte)b;
                        art[i + 1] = (byte)g;
                        art[i + 2] = (byte)r;
                        art[i + 3] = a;
                    }
                }
                else
                {
                    double lum = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0;
                    double t = Math.Clamp((lum - 0.11) / 0.87, 0.0, 1.0);

                    // For Precision & Beam: dark core becomes glowing neon core, white halo becomes obsidian outline!
                    // For all other shapes: dark outline becomes glowing neon outline, white fill becomes obsidian core!
                    double neonAmount = 1.0 - t;
                    if (role is CursorRole.Unavailable or CursorRole.Busy)
                    {
                        // Outer white halo around red stop-sign / spinner becomes deep obsidian
                        art[i] = BubblyGenerator.ClampByte(coreB);
                        art[i + 1] = BubblyGenerator.ClampByte(coreG);
                        art[i + 2] = BubblyGenerator.ClampByte(coreR);
                        art[i + 3] = a;
                    }
                    else
                    {
                        neonAmount = neonAmount < 0.5
                            ? 0.5 * Math.Pow(neonAmount * 2.0, 1.2)
                            : 1.0 - 0.5 * Math.Pow((1.0 - neonAmount) * 2.0, 1.2);

                        art[i] = BubblyGenerator.ClampByte(BubblyGenerator.Lerp(coreB, neonB, neonAmount));
                        art[i + 1] = BubblyGenerator.ClampByte(BubblyGenerator.Lerp(coreG, neonG, neonAmount));
                        art[i + 2] = BubblyGenerator.ClampByte(BubblyGenerator.Lerp(coreR, neonR, neonAmount));
                        art[i + 3] = a;
                    }
                }
            }
        }

        // Cast vivid neon outer glow centered directly around the cursor!
        Color glowColor = role == CursorRole.Unavailable
            ? Rgb(0xFF, 0x35, 0x5E)
            : Rgb(
                (byte)((theme.NeonStart.R + theme.NeonEnd.R) / 2),
                (byte)((theme.NeonStart.G + theme.NeonEnd.G) / 2),
                (byte)((theme.NeonStart.B + theme.NeonEnd.B) / 2));

        return BubblyGenerator.ApplyDropShadow(art, offsetX: 0, offsetY: 0, sigma: 6.5, opacity: 0.55, shadowColor: glowColor);
    }

    // =========================================================================
    // 3. GLASS FROSTED FAMILY (Translucent frosted glass + specular rim!)
    // =========================================================================
    private static void GenerateGlassFamily(string workspaceRoot, MasterCursorSet masterLight, Action<string>? log)
    {
        string outRoot = Path.Combine(workspaceRoot, "Windows Modern Cursor Project - Glass");
        Directory.CreateDirectory(outRoot);
        log?.Invoke("Generating Glass Frosted family (Light & Dark translucent glass × 8 jewel spinners)...");

        foreach (bool isDark in new[] { false, true })
        {
            string modeName = isDark ? "dark" : "light";
            var modeStatic = new Dictionary<CursorRole, byte[]>();
            foreach (var (role, pixels) in masterLight.StaticCursors)
                modeStatic[role] = StyleToGlass(pixels, role, isDark);

            var modeWorking = masterLight.WorkingFrames.Select(f => StyleToGlass(f, CursorRole.Working, isDark)).ToArray();
            var modeBusy = masterLight.BusyFrames.Select(f => StyleToGlass(f, CursorRole.Busy, isDark)).ToArray();

            foreach (bool isSmall in new[] { false, true })
            {
                string sizeFolder = isSmall ? "small size" : "regular size";
                double scale = isSmall ? 0.80 : 1.00;
                string sizeDir = Path.Combine(outRoot, modeName, sizeFolder);
                string baseDir = Path.Combine(sizeDir, "base");
                Directory.CreateDirectory(baseDir);

                foreach (var meta in CursorPackCatalog.AllRoles.Where(r => !r.IsAnimated))
                {
                    var hs = BubblyGenerator.RefHotspots[meta.Role];
                    File.WriteAllBytes(Path.Combine(baseDir, meta.FileStem + ".cur"),
                        BubblyGenerator.BuildMultiDpiCur(modeStatic[meta.Role], hs.X, hs.Y, scale));
                }

                Parallel.ForEach(GlassPalettes, palette =>
                {
                    BubblyGenerator.GeneratePaletteVariant(
                        sizeDir, "glass", "Glass Frosted", modeName, sizeFolder, scale,
                        palette, modeWorking, modeBusy, BubblyGenerator.RefHotspots,
                        skipRecolorIfDefaultPurple: false);
                });
            }
        }

        BubblyGenerator.GeneratePreviewSheet(outRoot, "Glass Frosted Cursor", isDark: false, GlassPalettes, Path.Combine(outRoot, "Preview - Glass Light.png"));
        BubblyGenerator.GeneratePreviewSheet(outRoot, "Glass Frosted Cursor", isDark: true, GlassPalettes, Path.Combine(outRoot, "Preview - Glass Dark.png"));
    }

    private static byte[] StyleToGlass(byte[] lightPixels, CursorRole role, bool isDark)
    {
        var clean = BubblyGenerator.StripDropShadow(lightPixels);
        var art = new byte[clean.Length];

        for (int y = 0; y < CanvasSize; y++)
        {
            double sheen = Math.Clamp(1.0 - (y / (double)CanvasSize) * 0.45, 0.55, 1.0);
            for (int x = 0; x < CanvasSize; x++)
            {
                int i = (y * CanvasSize + x) * 4;
                byte a = clean[i + 3];
                if (a == 0) continue;

                double b = clean[i], g = clean[i + 1], r = clean[i + 2];
                double maxC = Math.Max(r, Math.Max(g, b));
                double minC = Math.Min(r, Math.Min(g, b));
                double chroma = maxC - minC;
                double sat = maxC > 1 ? chroma / maxC : 0;

                if (chroma > 36 && sat > 0.22)
                {
                    // Slightly translucent glossy jewel color
                    art[i] = (byte)b;
                    art[i + 1] = (byte)g;
                    art[i + 2] = (byte)r;
                    art[i + 3] = (byte)Math.Round(a * 0.88);
                    continue;
                }

                double lum = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0;
                double t = Math.Clamp((lum - 0.11) / 0.87, 0.0, 1.0); // 0 = outline, 1 = fill

                if (isDark)
                {
                    // Smoky obsidian glass interior (alpha ~ 0.68) + luminous frosted silver-white specular rim (alpha ~ 0.96)
                    double rimWeight = 1.0 - t;
                    double nr = BubblyGenerator.Lerp(26 * sheen, 232, rimWeight);
                    double ng = BubblyGenerator.Lerp(32 * sheen, 240, rimWeight);
                    double nb = BubblyGenerator.Lerp(46 * sheen, 255, rimWeight);
                    double alphaScale = BubblyGenerator.Lerp(0.68, 0.96, rimWeight);
                    art[i] = BubblyGenerator.ClampByte(nb);
                    art[i + 1] = BubblyGenerator.ClampByte(ng);
                    art[i + 2] = BubblyGenerator.ClampByte(nr);
                    art[i + 3] = BubblyGenerator.ClampByte(a * alphaScale);
                }
                else
                {
                    // Frosted milky ice-glass interior (alpha ~ 0.68) + crisp crystal neutral-silver border (alpha ~ 0.95)
                    // Kept low-chroma (B - G <= 10) so spinner recoloring never tints the glass arrow rim!
                    double rimWeight = 1.0 - t;
                    double nr = BubblyGenerator.Lerp(244 + 11 * sheen, 66, rimWeight);
                    double ng = BubblyGenerator.Lerp(247 + 8 * sheen, 70, rimWeight);
                    double nb = BubblyGenerator.Lerp(255, 78, rimWeight);
                    double alphaScale = BubblyGenerator.Lerp(0.68, 0.95, rimWeight);
                    art[i] = BubblyGenerator.ClampByte(nb);
                    art[i + 1] = BubblyGenerator.ClampByte(ng);
                    art[i + 2] = BubblyGenerator.ClampByte(nr);
                    art[i + 3] = BubblyGenerator.ClampByte(a * alphaScale);
                }
            }
        }

        return BubblyGenerator.ApplyDropShadow(art, offsetX: 3.0, offsetY: 5.5, sigma: 6.0, opacity: isDark ? 0.32 : 0.22);
    }

    // =========================================================================
    // 4. SHARP MINIMAL FAMILY (100% NEW VECTOR-DRAWN ARCHITECTURAL DESIGN!)
    // =========================================================================
    private static void GenerateSharpMinimalFamily(string workspaceRoot, Action<string>? log)
    {
        string outRoot = Path.Combine(workspaceRoot, "Windows Modern Cursor Project - Sharp");
        Directory.CreateDirectory(outRoot);
        log?.Invoke("Generating Sharp Minimal family (100% brand-new vector geometry × Light & Dark × 8 accents)...");

        foreach (bool isDark in new[] { false, true })
        {
            string modeName = isDark ? "dark" : "light";
            var staticCursors = RenderSharpStaticSet(isDark);

            foreach (bool isSmall in new[] { false, true })
            {
                string sizeFolder = isSmall ? "small size" : "regular size";
                double scale = isSmall ? 0.80 : 1.00;
                string sizeDir = Path.Combine(outRoot, modeName, sizeFolder);
                string baseDir = Path.Combine(sizeDir, "base");
                Directory.CreateDirectory(baseDir);

                foreach (var meta in CursorPackCatalog.AllRoles.Where(r => !r.IsAnimated))
                {
                    var hs = SharpHotspots[meta.Role];
                    File.WriteAllBytes(Path.Combine(baseDir, meta.FileStem + ".cur"),
                        BubblyGenerator.BuildMultiDpiCur(staticCursors[meta.Role], hs.X, hs.Y, scale));
                }

                // Render 24-frame smooth comet-arc spinner animations per palette (WPF DrawingVisual on STA thread)
                foreach (var palette in SharpPalettes)
                {
                    string colorDir = Path.Combine(sizeDir, palette.FolderName);
                    Directory.CreateDirectory(colorDir);

                    var workingFrames = new byte[24][];
                    var busyFrames = new byte[24][];
                    var hsW = SharpHotspots[CursorRole.Working];
                    var hsB = SharpHotspots[CursorRole.Busy];

                    for (int f = 0; f < 24; f++)
                    {
                        double angleDeg = f * 15.0;
                        var wf = RenderSharpAnimatedFrame(isDark, palette, angleDeg, withArrow: true);
                        var bf = RenderSharpAnimatedFrame(isDark, palette, angleDeg, withArrow: false);
                        workingFrames[f] = BubblyGenerator.BuildMultiDpiCur(wf, hsW.X, hsW.Y, scale);
                        busyFrames[f] = BubblyGenerator.BuildMultiDpiCur(bf, hsB.X, hsB.Y, scale);
                    }

                    File.WriteAllBytes(Path.Combine(colorDir, "working.ani"), CursorBinaryCodec.EncodeAni(workingFrames, jiffyRate: 2));
                    File.WriteAllBytes(Path.Combine(colorDir, "busy.ani"), CursorBinaryCodec.EncodeAni(busyFrames, jiffyRate: 2));
                    File.WriteAllText(Path.Combine(colorDir, "Install.inf"),
                        BubblyGenerator.BuildInstallInf("sharp", "Sharp Minimal", modeName, sizeFolder, palette.FolderName, palette.DisplayName, selfContained: false),
                        Encoding.UTF8);
                }
            }
        }

        BubblyGenerator.GeneratePreviewSheet(outRoot, "Sharp Minimal Cursor", isDark: false, SharpPalettes, Path.Combine(outRoot, "Preview - Sharp Light.png"));
        BubblyGenerator.GeneratePreviewSheet(outRoot, "Sharp Minimal Cursor", isDark: true, SharpPalettes, Path.Combine(outRoot, "Preview - Sharp Dark.png"));
    }

    private static Dictionary<CursorRole, byte[]> RenderSharpStaticSet(bool isDark)
    {
        var fill = new SolidColorBrush(isDark ? Rgb(0x14, 0x17, 0x20) : Rgb(0xFC, 0xFD, 0xFF));
        var stroke = new SolidColorBrush(isDark ? Rgb(0xF5, 0xF7, 0xFC) : Rgb(0x14, 0x17, 0x20));
        var accentRed = new SolidColorBrush(Rgb(0xEF, 0x44, 0x44));
        fill.Freeze(); stroke.Freeze(); accentRed.Freeze();

        Pen MakePen(double thickness, Brush? b = null, PenLineJoin join = PenLineJoin.Miter)
        {
            var p = new Pen(b ?? stroke, thickness) { LineJoin = join, StartLineCap = PenLineCap.Flat, EndLineCap = PenLineCap.Flat, MiterLimit = 2.5 };
            p.Freeze();
            return p;
        }

        byte[] Render(Action<DrawingContext> draw)
        {
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen()) draw(dc);
            return BubblyGenerator.ApplyDropShadow(BubblyGenerator.RenderVisualToBgra(dv, CanvasSize, CanvasSize),
                offsetX: 3.0, offsetY: 5.0, sigma: 4.5, opacity: 0.26);
        }

        // Helper for crisp architectural pointer geometry
        StreamGeometry PointerGeom(double ox, double oy, double s = 1.0)
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.BeginFigure(new Point(ox, oy), true, true);
                c.LineTo(new Point(ox + 72 * s, oy + 68 * s), true, false);
                c.LineTo(new Point(ox + 39 * s, oy + 69 * s), true, false);
                c.LineTo(new Point(ox + 53 * s, oy + 102 * s), true, false);
                c.LineTo(new Point(ox + 38 * s, oy + 109 * s), true, false);
                c.LineTo(new Point(ox + 24 * s, oy + 76 * s), true, false);
                c.LineTo(new Point(ox, oy + 98 * s), true, false);
            }
            g.Freeze();
            return g;
        }

        StreamGeometry DoubleArrowGeom(double angleDeg)
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                // Horizontal sleek double arrow centered at (80,80), length 116px
                c.BeginFigure(new Point(22, 80), true, true);
                c.LineTo(new Point(48, 56), true, false);
                c.LineTo(new Point(48, 70), true, false);
                c.LineTo(new Point(112, 70), true, false);
                c.LineTo(new Point(112, 56), true, false);
                c.LineTo(new Point(138, 80), true, false);
                c.LineTo(new Point(112, 104), true, false);
                c.LineTo(new Point(112, 90), true, false);
                c.LineTo(new Point(48, 90), true, false);
                c.LineTo(new Point(48, 104), true, false);
            }
            if (Math.Abs(angleDeg) > 0.1)
                g.Transform = new RotateTransform(angleDeg, 80, 80);
            g.Freeze();
            return g;
        }

        StreamGeometry SharpHandGeom(double ox, double oy, double s)
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                // Clean geometric pointing hand
                c.BeginFigure(new Point(ox + 64 * s, oy + 16 * s), true, true);
                c.LineTo(new Point(ox + 75 * s, oy + 16 * s), true, false);
                c.LineTo(new Point(ox + 75 * s, oy + 58 * s), true, false);
                c.LineTo(new Point(ox + 90 * s, oy + 56 * s), true, false);
                c.LineTo(new Point(ox + 92 * s, oy + 62 * s), true, false);
                c.LineTo(new Point(ox + 106 * s, oy + 62 * s), true, false);
                c.LineTo(new Point(ox + 108 * s, oy + 70 * s), true, false);
                c.LineTo(new Point(ox + 120 * s, oy + 72 * s), true, false);
                c.LineTo(new Point(ox + 120 * s, oy + 108 * s), true, false);
                c.LineTo(new Point(ox + 104 * s, oy + 132 * s), true, false);
                c.LineTo(new Point(ox + 56 * s, oy + 132 * s), true, false);
                c.LineTo(new Point(ox + 32 * s, oy + 96 * s), true, false);
                c.LineTo(new Point(ox + 32 * s, oy + 76 * s), true, false);
                c.LineTo(new Point(ox + 46 * s, oy + 76 * s), true, false);
                c.LineTo(new Point(ox + 53 * s, oy + 86 * s), true, false);
                c.LineTo(new Point(ox + 53 * s, oy + 16 * s), true, false);
            }
            g.Freeze();
            return g;
        }

        var mainPen = MakePen(7.5, stroke, PenLineJoin.Round);
        var thinPen = MakePen(5.5, stroke, PenLineJoin.Round);
        var haloPen = MakePen(14.0, isDark ? stroke : fill, PenLineJoin.Round);
        var corePen = MakePen(6.5, isDark ? fill : stroke, PenLineJoin.Round);

        var set = new Dictionary<CursorRole, byte[]>();

        set[CursorRole.Pointer] = Render(dc => dc.DrawGeometry(fill, mainPen, PointerGeom(34, 20, 1.0)));

        set[CursorRole.Help] = Render(dc =>
        {
            dc.DrawGeometry(fill, mainPen, PointerGeom(22, 22, 0.88));
            // Crisp geometric "?" badge on right
            var q = new FormattedText("?", System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                66, fill, 1.0);
            var qGeom = q.BuildGeometry(new Point(94, 42));
            dc.DrawGeometry(fill, MakePen(11.0, stroke, PenLineJoin.Round), qGeom);
            dc.DrawGeometry(fill, null, qGeom);
        });

        set[CursorRole.Precision] = Render(dc =>
        {
            // Architectural crosshair with open center + crisp dot
            void DrawCross(Pen p)
            {
                dc.DrawLine(p, new Point(80, 22), new Point(80, 62));
                dc.DrawLine(p, new Point(80, 98), new Point(80, 138));
                dc.DrawLine(p, new Point(22, 80), new Point(62, 80));
                dc.DrawLine(p, new Point(98, 80), new Point(138, 80));
            }
            DrawCross(haloPen);
            dc.DrawEllipse(isDark ? stroke : fill, null, new Point(80, 80), 9.5, 9.5);
            DrawCross(corePen);
            dc.DrawEllipse(isDark ? fill : stroke, null, new Point(80, 80), 4.5, 4.5);
        });

        set[CursorRole.Beam] = Render(dc =>
        {
            void DrawBeam(Pen p)
            {
                dc.DrawLine(p, new Point(62, 28), new Point(98, 28));
                dc.DrawLine(p, new Point(80, 28), new Point(80, 132));
                dc.DrawLine(p, new Point(62, 132), new Point(98, 132));
            }
            DrawBeam(haloPen);
            DrawBeam(corePen);
        });

        set[CursorRole.Handwriting] = Render(dc =>
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.BeginFigure(new Point(26, 26), true, true);
                c.LineTo(new Point(58, 38), true, false);
                c.LineTo(new Point(134, 114), true, false);
                c.LineTo(new Point(114, 134), true, false);
                c.LineTo(new Point(38, 58), true, false);
            }
            g.Freeze();
            dc.DrawGeometry(fill, mainPen, g);
            dc.DrawLine(thinPen, new Point(44, 64), new Point(64, 44));
        });

        set[CursorRole.Unavailable] = Render(dc =>
        {
            dc.DrawEllipse(null, MakePen(18.0, isDark ? fill : stroke, PenLineJoin.Round), new Point(80, 80), 44, 44);
            dc.DrawLine(MakePen(18.0, isDark ? fill : stroke, PenLineJoin.Round), new Point(49, 49), new Point(111, 111));
            dc.DrawEllipse(null, MakePen(11.0, accentRed, PenLineJoin.Round), new Point(80, 80), 44, 44);
            dc.DrawLine(MakePen(11.0, accentRed, PenLineJoin.Round), new Point(49, 49), new Point(111, 111));
        });

        set[CursorRole.Horz] = Render(dc => dc.DrawGeometry(fill, mainPen, DoubleArrowGeom(0)));
        set[CursorRole.Vert] = Render(dc => dc.DrawGeometry(fill, mainPen, DoubleArrowGeom(90)));
        set[CursorRole.Dgn1] = Render(dc => dc.DrawGeometry(fill, mainPen, DoubleArrowGeom(45)));
        set[CursorRole.Dgn2] = Render(dc => dc.DrawGeometry(fill, mainPen, DoubleArrowGeom(-45)));

        set[CursorRole.Move] = Render(dc =>
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                // 4-way crisp cross arrow
                c.BeginFigure(new Point(80, 18), true, true);
                c.LineTo(new Point(102, 44), true, false);
                c.LineTo(new Point(89, 44), true, false);
                c.LineTo(new Point(89, 71), true, false);
                c.LineTo(new Point(116, 71), true, false);
                c.LineTo(new Point(116, 58), true, false);
                c.LineTo(new Point(142, 80), true, false);
                c.LineTo(new Point(116, 102), true, false);
                c.LineTo(new Point(116, 89), true, false);
                c.LineTo(new Point(89, 89), true, false);
                c.LineTo(new Point(89, 116), true, false);
                c.LineTo(new Point(102, 116), true, false);
                c.LineTo(new Point(80, 142), true, false);
                c.LineTo(new Point(58, 116), true, false);
                c.LineTo(new Point(71, 116), true, false);
                c.LineTo(new Point(71, 89), true, false);
                c.LineTo(new Point(44, 89), true, false);
                c.LineTo(new Point(44, 102), true, false);
                c.LineTo(new Point(18, 80), true, false);
                c.LineTo(new Point(44, 58), true, false);
                c.LineTo(new Point(44, 71), true, false);
                c.LineTo(new Point(71, 71), true, false);
                c.LineTo(new Point(71, 44), true, false);
                c.LineTo(new Point(58, 44), true, false);
            }
            g.Freeze();
            dc.DrawGeometry(fill, mainPen, g);
        });

        set[CursorRole.Alternate] = Render(dc =>
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.BeginFigure(new Point(80, 22), true, true);
                c.LineTo(new Point(114, 60), true, false);
                c.LineTo(new Point(91, 60), true, false);
                c.LineTo(new Point(91, 134), true, false);
                c.LineTo(new Point(69, 134), true, false);
                c.LineTo(new Point(69, 60), true, false);
                c.LineTo(new Point(46, 60), true, false);
            }
            g.Freeze();
            dc.DrawGeometry(fill, mainPen, g);
        });

        set[CursorRole.Link] = Render(dc =>
        {
            dc.DrawGeometry(fill, mainPen, SharpHandGeom(0, 0, 1.0));
            dc.DrawLine(thinPen, new Point(75, 76), new Point(75, 104));
            dc.DrawLine(thinPen, new Point(92, 78), new Point(92, 104));
        });

        set[CursorRole.Pin] = Render(dc =>
        {
            dc.DrawGeometry(fill, mainPen, SharpHandGeom(-10, 6, 0.80));
            var pin = new StreamGeometry();
            using (var c = pin.Open())
            {
                c.BeginFigure(new Point(120, 130), true, true);
                c.BezierTo(new Point(104, 110), new Point(96, 98), new Point(96, 86), true, true);
                c.ArcTo(new Point(144, 86), new Size(24, 24), 0, false, SweepDirection.Clockwise, true, true);
                c.BezierTo(new Point(144, 98), new Point(136, 110), new Point(120, 130), true, true);
            }
            pin.Freeze();
            dc.DrawGeometry(fill, mainPen, pin);
            dc.DrawEllipse(stroke, null, new Point(120, 86), 7.5, 7.5);
        });

        set[CursorRole.Person] = Render(dc =>
        {
            dc.DrawGeometry(fill, mainPen, SharpHandGeom(-10, 6, 0.80));
            var body = new StreamGeometry();
            using (var c = body.Open())
            {
                c.BeginFigure(new Point(96, 124), true, true);
                c.BezierTo(new Point(96, 102), new Point(144, 102), new Point(144, 124), true, true);
                c.LineTo(new Point(144, 130), true, false);
                c.LineTo(new Point(96, 130), true, false);
            }
            body.Freeze();
            dc.DrawGeometry(fill, mainPen, body);
            dc.DrawEllipse(fill, mainPen, new Point(120, 82), 14.5, 14.5);
        });

        return set;
    }

    private static byte[] RenderSharpAnimatedFrame(bool isDark, SpinnerPalette palette, double angleDeg, bool withArrow)
    {
        var fill = new SolidColorBrush(isDark ? Rgb(0x14, 0x17, 0x20) : Rgb(0xFC, 0xFD, 0xFF));
        var stroke = new SolidColorBrush(isDark ? Rgb(0xF5, 0xF7, 0xFC) : Rgb(0x14, 0x17, 0x20));
        var trackBrush = new SolidColorBrush(isDark ? Color.FromArgb(85, 255, 255, 255) : Color.FromArgb(55, 20, 23, 32));
        var arcGrad = new LinearGradientBrush(palette.ColorStart, palette.ColorEnd, angleDeg);
        fill.Freeze(); stroke.Freeze(); trackBrush.Freeze(); arcGrad.Freeze();

        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            if (withArrow)
            {
                var g = new StreamGeometry();
                using (var c = g.Open())
                {
                    double ox = 22, oy = 22, s = 0.85;
                    c.BeginFigure(new Point(ox, oy), true, true);
                    c.LineTo(new Point(ox + 72 * s, oy + 68 * s), true, false);
                    c.LineTo(new Point(ox + 39 * s, oy + 69 * s), true, false);
                    c.LineTo(new Point(ox + 53 * s, oy + 102 * s), true, false);
                    c.LineTo(new Point(ox + 38 * s, oy + 109 * s), true, false);
                    c.LineTo(new Point(ox + 24 * s, oy + 76 * s), true, false);
                    c.LineTo(new Point(ox, oy + 98 * s), true, false);
                }
                g.Freeze();
                var p = new Pen(stroke, 7.5) { LineJoin = PenLineJoin.Round };
                p.Freeze();
                dc.DrawGeometry(fill, p, g);
            }

            double cx = withArrow ? 112 : 80;
            double cy = withArrow ? 98 : 80;
            double radius = withArrow ? 27 : 44;
            double thickness = withArrow ? 10 : 14;

            // Subtle ring track + bright outer backing
            var halo = new Pen(isDark ? fill : stroke, thickness + 6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            var trackPen = new Pen(trackBrush, thickness);
            var arcPen = new Pen(arcGrad, thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            halo.Freeze(); trackPen.Freeze(); arcPen.Freeze();

            dc.DrawEllipse(null, trackPen, new Point(cx, cy), radius, radius);

            // Animated 225-degree comet arc
            double startRad = angleDeg * Math.PI / 180.0;
            double sweepRad = 225.0 * Math.PI / 180.0;
            var p0 = new Point(cx + radius * Math.Cos(startRad), cy + radius * Math.Sin(startRad));
            var p1 = new Point(cx + radius * Math.Cos(startRad + sweepRad), cy + radius * Math.Sin(startRad + sweepRad));

            var arcGeom = new StreamGeometry();
            using (var ctx = arcGeom.Open())
            {
                ctx.BeginFigure(p0, isFilled: false, isClosed: false);
                ctx.ArcTo(p1, new Size(radius, radius), 0, isLargeArc: true, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: true);
            }
            arcGeom.Freeze();

            dc.DrawGeometry(null, halo, arcGeom);
            dc.DrawGeometry(null, arcPen, arcGeom);
        }

        return BubblyGenerator.ApplyDropShadow(BubblyGenerator.RenderVisualToBgra(dv, CanvasSize, CanvasSize),
            offsetX: 3.0, offsetY: 5.0, sigma: 4.5, opacity: 0.28);
    }

    // =========================================================================
    // SHARED SELF-CONTAINED PREVIEW SHEET (For Pastel & Neon Families!)
    // =========================================================================
    private static void GenerateSelfContainedPreviewSheet(
        string outRoot,
        string modeFolder,
        string title,
        string subtitle,
        bool isDarkCanvas,
        List<(string Folder, string Display)> themes,
        string outputPngPath)
    {
        const int W = 1200;
        const int H = 1040;
        string regDir = Path.Combine(outRoot, modeFolder, "regular size");

        var bgBrush = new SolidColorBrush(isDarkCanvas ? Rgb(0x11, 0x13, 0x1B) : Rgb(0xE6, 0xE8, 0xEE));
        var cardBrush = new SolidColorBrush(isDarkCanvas ? Rgb(0x1A, 0x1E, 0x2B) : Rgb(0xF3, 0xF5, 0xF9));
        var titleBrush = new SolidColorBrush(isDarkCanvas ? Rgb(0xF4, 0xF6, 0xFC) : Rgb(0x18, 0x1A, 0x22));
        var subBrush = new SolidColorBrush(isDarkCanvas ? Rgb(0x98, 0xA2, 0xB8) : Rgb(0x55, 0x5C, 0x6E));

        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            RenderOptions.SetBitmapScalingMode(dv, BitmapScalingMode.HighQuality);
            dc.DrawRectangle(bgBrush, null, new Rect(0, 0, W, H));

            BubblyGenerator.DrawText(dc, title, 34, FontWeights.Bold, titleBrush, 48, 36);
            BubblyGenerator.DrawText(dc, subtitle, 14, FontWeights.SemiBold, subBrush, 48, 86);

            // Show all 8 themes with 4 signature cursors each (pointer, link, working, busy)!
            int cols = 2;
            double startX = 48, startY = 128, cardW = 542, cardH = 200, gap = 20;
            for (int i = 0; i < themes.Count; i++)
            {
                var (folder, display) = themes[i];
                int col = i % cols;
                int row = i / cols;
                double cx = startX + col * (cardW + gap);
                double cy = startY + row * (cardH + gap);

                dc.DrawRoundedRectangle(cardBrush, null, new Rect(cx, cy, cardW, cardH), 18, 18);
                BubblyGenerator.DrawText(dc, display, 17, FontWeights.Bold, titleBrush, cx + 22, cy + 16);

                string dir = Path.Combine(regDir, folder);
                var sampleFiles = new[] { "pointer.cur", "link.cur", "working.ani", "busy.ani", "move.cur" };
                for (int k = 0; k < sampleFiles.Length; k++)
                {
                    string path = Path.Combine(dir, sampleFiles[k]);
                    if (!File.Exists(path)) continue;
                    var parsed = CursorBinaryCodec.ReadCursorFile(path, 96);
                    var img = parsed.Frames[Math.Min(4, parsed.Frames.Count - 1)].Image;
                    dc.DrawImage(img, new Rect(cx + 22 + k * 100, cy + 62, 86, 86));
                }
            }
        }

        var rtb = new RenderTargetBitmap(W, H, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(rtb));
        using var fs = File.Create(outputPngPath);
        enc.Save(fs);
    }
}
