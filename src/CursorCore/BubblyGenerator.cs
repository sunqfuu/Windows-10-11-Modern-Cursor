using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CursorCore;

public sealed record SpinnerPalette(
    string FolderName,
    string DisplayName,
    Color ColorStart,
    Color ColorEnd,
    bool IsDualHueGradient = false
);

public sealed record MasterCursorSet(
    Dictionary<CursorRole, byte[]> StaticCursors,
    byte[][] WorkingFrames,
    byte[][] BusyFrames
);

public static class BubblyGenerator
{
    public const int CanvasSize = 160;

    public static readonly IReadOnlyList<SpinnerPalette> DefaultPalettes =
    [
        new("01_purple",      "Purple",      Rgb(0x96, 0x73, 0xFF), Rgb(0x5B, 0x43, 0xE6)),
        new("02_blue",        "Fluent Blue", Rgb(0x38, 0xBD, 0xF8), Rgb(0x00, 0x78, 0xD4)),
        new("03_amber",       "Amber",       Rgb(0xFC, 0xD3, 0x4D), Rgb(0xEA, 0x58, 0x0C)),
        new("04_green",       "Emerald",     Rgb(0x34, 0xD3, 0x99), Rgb(0x05, 0x96, 0x69)),
        new("05_indigo",      "Indigo",      Rgb(0x81, 0x8C, 0xF8), Rgb(0x43, 0x38, 0xCA)),
        new("06_red",         "Coral Red",   Rgb(0xFB, 0x71, 0x85), Rgb(0xDC, 0x26, 0x26)),
        new("07_squid",       "Squid Rose",  Rgb(0xF4, 0x72, 0xB6), Rgb(0xDB, 0x27, 0x77)),
        new("08_cyan",        "Arctic Cyan", Rgb(0x67, 0xE8, 0xF9), Rgb(0x02, 0x84, 0xC7)),
        new("09_candy",       "Candy",       Rgb(0xF4, 0x72, 0xB6), Rgb(0x38, 0xBD, 0xF8), IsDualHueGradient: true),
        new("10_sunset",      "Sunset",      Rgb(0xFB, 0x92, 0x3C), Rgb(0xE1, 0x1D, 0x48), IsDualHueGradient: true),
        new("11_dark purple", "Dark Purple", Rgb(0xC0, 0x84, 0xFC), Rgb(0x6D, 0x28, 0xD9)),
        new("12_sakura",      "Sakura",      Rgb(0xFF, 0xB7, 0xD5), Rgb(0xF4, 0x3F, 0x5E)),
        new("13_mint",        "Matcha Mint", Rgb(0xA7, 0xF3, 0xD0), Rgb(0x10, 0xB9, 0x81)),
        new("14_gold",        "Luxury Gold", Rgb(0xFE, 0xF0, 0x8A), Rgb(0xCA, 0x8A, 0x04)),
        new("15_aurora",      "Aurora",      Rgb(0x34, 0xD3, 0x99), Rgb(0x81, 0x8C, 0xF8), IsDualHueGradient: true),
        new("16_cyber",       "Cyber Neon",  Rgb(0x00, 0xF5, 0xD4), Rgb(0xF7, 0x25, 0x85), IsDualHueGradient: true),
        new("17_ocean",       "Deep Ocean",  Rgb(0x60, 0xA5, 0xFA), Rgb(0x1D, 0x4E, 0xD8)),
        new("18_monochrome",  "Silver Mono", Rgb(0xE2, 0xE8, 0xF0), Rgb(0x64, 0x74, 0x8B)),
    ];

    internal static readonly Dictionary<CursorRole, (double X, double Y)> RefHotspots = new()
    {
        [CursorRole.Pointer]     = (44.0, 32.0),
        [CursorRole.Help]        = (19.0, 32.0),
        [CursorRole.Working]     = (14.0, 32.0),
        [CursorRole.Busy]        = (79.0, 79.0),
        [CursorRole.Precision]   = (77.5, 74.5),
        [CursorRole.Beam]        = (77.5, 74.5),
        [CursorRole.Handwriting] = (28.0, 24.0),
        [CursorRole.Unavailable] = (77.5, 74.5),
        [CursorRole.Vert]        = (77.5, 76.0),
        [CursorRole.Horz]        = (79.5, 74.5),
        [CursorRole.Dgn1]        = (77.5, 74.5),
        [CursorRole.Dgn2]        = (77.5, 74.5),
        [CursorRole.Move]        = (79.5, 76.5),
        [CursorRole.Alternate]   = (80.0, 22.0),
        [CursorRole.Link]        = (62.0, 14.0),
        [CursorRole.Person]      = (43.0, 17.0),
        [CursorRole.Pin]         = (43.0, 17.0),
    };

    public static Color Rgb(byte r, byte g, byte b) => Color.FromRgb(r, g, b);

    /// <summary>
    /// Generates the complete Bubbly (Ref Edition) cursor pack: Light & Dark, Regular & Small, all 18 palettes, Install.inf, and Preview PNGs.
    /// </summary>
    public static MasterCursorSet GenerateAll(string workspaceRoot, Action<string>? log = null)
    {
        string outRoot = Path.Combine(workspaceRoot, "Windows Modern Cursor Project - Bubbly");
        Directory.CreateDirectory(outRoot);

        log?.Invoke("Loading master light frames...");
        var masterLight = LoadMasterLightSetOrFallback(workspaceRoot);

        foreach (bool isDark in new[] { false, true })
        {
            string modeName = isDark ? "dark" : "light";
            var modeStatic = new Dictionary<CursorRole, byte[]>();
            foreach (var (role, pixels) in masterLight.StaticCursors)
                modeStatic[role] = isDark ? ConvertToDarkVariant(pixels, role) : pixels;

            var modeWorkingBase = masterLight.WorkingFrames.Select(f => isDark ? ConvertToDarkVariant(f, CursorRole.Working) : f).ToArray();
            var modeBusyBase = masterLight.BusyFrames.Select(f => isDark ? ConvertToDarkVariant(f, CursorRole.Busy) : f).ToArray();

            foreach (bool isSmall in new[] { false, true })
            {
                string sizeFolder = isSmall ? "small size" : "regular size";
                double scale = isSmall ? 0.80 : 1.00;
                string sizeDir = Path.Combine(outRoot, modeName, sizeFolder);
                string baseDir = Path.Combine(sizeDir, "base");
                Directory.CreateDirectory(baseDir);

                log?.Invoke($"Generating Bubbly {modeName}/{sizeFolder} (15 static + {DefaultPalettes.Count} animated themes)...");

                foreach (var meta in CursorPackCatalog.AllRoles.Where(r => !r.IsAnimated))
                {
                    var hs = RefHotspots[meta.Role];
                    var curBytes = BuildMultiDpiCur(modeStatic[meta.Role], hs.X, hs.Y, scale);
                    File.WriteAllBytes(Path.Combine(baseDir, meta.FileStem + ".cur"), curBytes);
                }

                Parallel.ForEach(DefaultPalettes, palette =>
                {
                    GeneratePaletteVariant(
                        sizeDir: sizeDir,
                        familySlug: "bubbly",
                        familyTitle: "Modern Bubbly",
                        modeName: modeName,
                        sizeFolder: sizeFolder,
                        scale: scale,
                        palette: palette,
                        workingFrames: modeWorkingBase,
                        busyFrames: modeBusyBase,
                        hotspots: RefHotspots);
                });
            }
        }

        log?.Invoke("Generating Bubbly preview sheets...");
        GeneratePreviewSheet(outRoot, "Modern Bubbly Cursor", isDark: false, DefaultPalettes, Path.Combine(outRoot, "Preview - Bubbly Light.png"));
        GeneratePreviewSheet(outRoot, "Modern Bubbly Cursor", isDark: true, DefaultPalettes, Path.Combine(outRoot, "Preview - Bubbly Dark.png"));
        return masterLight;
    }

    public static CursorPack GenerateCustomColorPack(
        string workspaceRoot,
        bool isDark,
        bool isSmall,
        Color primaryColor,
        Color secondaryColor,
        string? customName = null)
    {
        string outRoot = Path.Combine(workspaceRoot, "Windows Modern Cursor Project - Bubbly");
        string modeName = isDark ? "dark" : "light";
        string sizeFolder = isSmall ? "small size" : "regular size";
        double scale = isSmall ? 0.80 : 1.00;
        string sizeDir = Path.Combine(outRoot, modeName, sizeFolder);
        string baseDir = Path.Combine(sizeDir, "base");

        if (!Directory.Exists(baseDir) || !File.Exists(Path.Combine(baseDir, "pointer.cur")))
            GenerateAll(workspaceRoot);

        string hex = $"{primaryColor.R:X2}{primaryColor.G:X2}{primaryColor.B:X2}";
        string folderName = string.IsNullOrWhiteSpace(customName)
            ? $"99_custom_{hex.ToLowerInvariant()}"
            : $"99_{SanitizeFolder(customName)}";
        string displayName = string.IsNullOrWhiteSpace(customName)
            ? $"Custom #{hex}"
            : customName.Trim();

        bool dualHue = Math.Abs(primaryColor.R - secondaryColor.R) +
                       Math.Abs(primaryColor.G - secondaryColor.G) +
                       Math.Abs(primaryColor.B - secondaryColor.B) > 140;

        var palette = new SpinnerPalette(folderName, displayName, primaryColor, secondaryColor, dualHue);

        var workingFrames = LoadReferenceOrBubblyFrames(workspaceRoot, isWorking: true)
            .Select(f => isDark ? ConvertToDarkVariant(f, CursorRole.Working) : f)
            .ToArray();
        var busyFrames = LoadReferenceOrBubblyFrames(workspaceRoot, isWorking: false)
            .Select(f => isDark ? ConvertToDarkVariant(f, CursorRole.Busy) : f)
            .ToArray();

        GeneratePaletteVariant(sizeDir, "bubbly", "Modern Bubbly", modeName, sizeFolder, scale, palette, workingFrames, busyFrames, RefHotspots);

        var allPacks = CursorPackCatalog.DiscoverAllPacks(workspaceRoot);
        return allPacks.First(p =>
            p.Family == "Bubbly (Ref)" &&
            p.ThemeMode.Equals(isDark ? "Dark" : "Light", StringComparison.OrdinalIgnoreCase) &&
            p.SizeLabel.Equals(isSmall ? "Small" : "Regular", StringComparison.OrdinalIgnoreCase) &&
            p.ColorFolder.Equals(folderName, StringComparison.OrdinalIgnoreCase));
    }

    internal static void GeneratePaletteVariant(
        string sizeDir,
        string familySlug,
        string familyTitle,
        string modeName,
        string sizeFolder,
        double scale,
        SpinnerPalette palette,
        byte[][] workingFrames,
        byte[][] busyFrames,
        Dictionary<CursorRole, (double X, double Y)> hotspots,
        bool skipRecolorIfDefaultPurple = true)
    {
        string colorDir = Path.Combine(sizeDir, palette.FolderName);
        Directory.CreateDirectory(colorDir);

        bool isOriginalPurple = skipRecolorIfDefaultPurple && palette.FolderName == "01_purple";
        var hsWorking = hotspots[CursorRole.Working];
        var hsBusy = hotspots[CursorRole.Busy];

        var workingCurFrames = new byte[workingFrames.Length][];
        for (int i = 0; i < workingFrames.Length; i++)
        {
            var pixels = isOriginalPurple ? workingFrames[i] : RecolorSpinner(workingFrames[i], palette);
            workingCurFrames[i] = BuildMultiDpiCur(pixels, hsWorking.X, hsWorking.Y, scale);
        }

        var busyCurFrames = new byte[busyFrames.Length][];
        for (int i = 0; i < busyFrames.Length; i++)
        {
            var pixels = isOriginalPurple ? busyFrames[i] : RecolorSpinner(busyFrames[i], palette);
            busyCurFrames[i] = BuildMultiDpiCur(pixels, hsBusy.X, hsBusy.Y, scale);
        }

        File.WriteAllBytes(Path.Combine(colorDir, "working.ani"), CursorBinaryCodec.EncodeAni(workingCurFrames, jiffyRate: 2));
        File.WriteAllBytes(Path.Combine(colorDir, "busy.ani"), CursorBinaryCodec.EncodeAni(busyCurFrames, jiffyRate: 2));

        string infContent = BuildInstallInf(familySlug, familyTitle, modeName, sizeFolder, palette.FolderName, palette.DisplayName, selfContained: false);
        File.WriteAllText(Path.Combine(colorDir, "Install.inf"), infContent, Encoding.UTF8);
    }

    public static MasterCursorSet LoadMasterLightSetOrFallback(string workspaceRoot)
    {
        string refDir = Path.Combine(workspaceRoot, "ref");
        if (Directory.Exists(refDir) && File.Exists(Path.Combine(refDir, "arrow.webp")))
            return LoadAndSynthesizeMasterLightSet(refDir);

        // Fallback when ref/ is not shipped (e.g. GitHub clone or Release ZIP):
        // Reconstruct master 160x160 frames from the already-generated Bubbly Light Regular pack!
        string regDir = Path.Combine(workspaceRoot, "Windows Modern Cursor Project - Bubbly", "light", "regular size");
        string baseDir = Path.Combine(regDir, "base");
        string aniDir = Path.Combine(regDir, "01_purple");

        var map = new Dictionary<CursorRole, byte[]>();
        foreach (var meta in CursorPackCatalog.AllRoles.Where(r => !r.IsAnimated))
        {
            string curPath = Path.Combine(baseDir, meta.FileStem + ".cur");
            map[meta.Role] = LoadCursorFramesAs160(curPath)[0];
        }

        var workingFrames = LoadCursorFramesAs160(Path.Combine(aniDir, "working.ani"));
        var busyFrames = LoadCursorFramesAs160(Path.Combine(aniDir, "busy.ani"));
        return new MasterCursorSet(map, workingFrames, busyFrames);
    }

    internal static byte[][] LoadReferenceOrBubblyFrames(string workspaceRoot, bool isWorking)
    {
        string webpPath = Path.Combine(workspaceRoot, "ref", isWorking ? "appstarting.webp" : "wait.webp");
        if (File.Exists(webpPath))
            return DecodeWebpFrames(webpPath);

        string aniPath = Path.Combine(workspaceRoot, "Windows Modern Cursor Project - Bubbly", "light", "regular size", "01_purple", isWorking ? "working.ani" : "busy.ani");
        return LoadCursorFramesAs160(aniPath);
    }

    private static byte[][] LoadCursorFramesAs160(string cursorFilePath)
    {
        var parsed = CursorBinaryCodec.ReadCursorFile(cursorFilePath, 96);
        var result = new byte[parsed.Frames.Count][];
        for (int i = 0; i < parsed.Frames.Count; i++)
        {
            var img = parsed.Frames[i].Image;
            if (img.Format != PixelFormats.Bgra32)
                img = new FormatConvertedBitmap(img, PixelFormats.Bgra32, null, 0);

            int w = img.PixelWidth, h = img.PixelHeight;
            var pixels = new byte[w * h * 4];
            img.CopyPixels(pixels, w * 4, 0);
            result[i] = (w == CanvasSize && h == CanvasSize)
                ? pixels
                : ResampleLanczos(pixels, w, h, CanvasSize, CanvasSize, 1.0, w / 2.0, h / 2.0, CanvasSize / 2.0, CanvasSize / 2.0);
        }
        return result;
    }

    public static MasterCursorSet LoadAndSynthesizeMasterLightSet(string refDir)
    {
        var map = new Dictionary<CursorRole, byte[]>
        {
            [CursorRole.Pointer]     = DecodeWebpFrames(Path.Combine(refDir, "arrow.webp"))[0],
            [CursorRole.Help]        = DecodeWebpFrames(Path.Combine(refDir, "help.webp"))[0],
            [CursorRole.Precision]   = DecodeWebpFrames(Path.Combine(refDir, "crosshair.webp"))[0],
            [CursorRole.Beam]        = DecodeWebpFrames(Path.Combine(refDir, "ibeam.webp"))[0],
            [CursorRole.Handwriting] = DecodeWebpFrames(Path.Combine(refDir, "nwpen.webp"))[0],
            [CursorRole.Unavailable] = DecodeWebpFrames(Path.Combine(refDir, "no.webp"))[0],
            [CursorRole.Horz]        = DecodeWebpFrames(Path.Combine(refDir, "sizewe.webp"))[0],
            [CursorRole.Dgn1]        = DecodeWebpFrames(Path.Combine(refDir, "sizenwse.webp"))[0],
            [CursorRole.Move]        = DecodeWebpFrames(Path.Combine(refDir, "sizeall.webp"))[0],
            [CursorRole.Link]        = DecodeWebpFrames(Path.Combine(refDir, "hand.webp"))[0],
        };

        map[CursorRole.Vert] = ApplyDropShadow(Rotate90CW(StripDropShadow(map[CursorRole.Horz]), 79.5, 74.5, 77.5, 76.0));
        map[CursorRole.Dgn2] = ApplyDropShadow(Rotate90CW(StripDropShadow(map[CursorRole.Dgn1]), 77.5, 74.5, 77.5, 74.5));
        map[CursorRole.Alternate] = ApplyDropShadow(RenderBubblyUpArrow());
        map[CursorRole.Pin] = ApplyDropShadow(ComposeHandWithBadge(StripDropShadow(map[CursorRole.Link]), isPin: true));
        map[CursorRole.Person] = ApplyDropShadow(ComposeHandWithBadge(StripDropShadow(map[CursorRole.Link]), isPin: false));

        var workingFrames = DecodeWebpFrames(Path.Combine(refDir, "appstarting.webp"));
        var busyFrames = DecodeWebpFrames(Path.Combine(refDir, "wait.webp"));

        return new MasterCursorSet(map, workingFrames, busyFrames);
    }

    public static byte[][] DecodeWebpFrames(string path)
    {
        using var fs = File.OpenRead(path);
        var decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frames = new byte[decoder.Frames.Count][];
        for (int i = 0; i < decoder.Frames.Count; i++)
        {
            BitmapSource src = decoder.Frames[i];
            if (src.Format != PixelFormats.Bgra32)
                src = new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0);

            int w = src.PixelWidth;
            int h = src.PixelHeight;
            var pixels = new byte[w * h * 4];
            src.CopyPixels(pixels, w * 4, 0);

            if (w != CanvasSize || h != CanvasSize)
                pixels = ResampleLanczos(pixels, w, h, CanvasSize, CanvasSize, 1.0, w / 2.0, h / 2.0, CanvasSize / 2.0, CanvasSize / 2.0);

            frames[i] = pixels;
        }
        return frames;
    }

    internal static byte[] StripDropShadow(byte[] src)
    {
        const int w = CanvasSize, h = CanvasSize;
        var core = new bool[w * h];
        for (int i = 0; i < w * h; i++)
        {
            int p = i * 4;
            byte b = src[p], g = src[p + 1], r = src[p + 2], a = src[p + 3];
            int maxC = Math.Max(r, Math.Max(g, b));
            int minC = Math.Min(r, Math.Min(g, b));
            bool isColored = (maxC - minC) > 35 && a > 40;
            bool isBright = maxC > 130 && a > 60;
            if (a >= 175 || isColored || isBright)
                core[i] = true;
        }

        var keep = new bool[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool nearCore = false;
                for (int dy = -2; dy <= 2 && !nearCore; dy++)
                {
                    int ny = y + dy;
                    if (ny < 0 || ny >= h) continue;
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int nx = x + dx;
                        if (nx < 0 || nx >= w) continue;
                        if (dx * dx + dy * dy <= 5 && core[ny * w + nx])
                        {
                            nearCore = true;
                            break;
                        }
                    }
                }
                keep[y * w + x] = nearCore;
            }
        }

        var dst = new byte[src.Length];
        for (int i = 0; i < w * h; i++)
        {
            if (!keep[i]) continue;
            int p = i * 4;
            byte b = src[p], g = src[p + 1], r = src[p + 2], a = src[p + 3];
            if (!core[i])
            {
                int maxC = Math.Max(r, Math.Max(g, b));
                if (maxC < 50 && a < 92)
                    continue;
                if (maxC < 50 && a < 175)
                {
                    double remapped = (a - 68.0) / (175.0 - 68.0);
                    a = (byte)Math.Clamp((int)Math.Round(remapped * 175.0), 0, 255);
                }
            }
            dst[p] = b;
            dst[p + 1] = g;
            dst[p + 2] = r;
            dst[p + 3] = a;
        }
        return dst;
    }

    internal static byte[] ConvertToDarkVariant(byte[] lightPixels, CursorRole role)
    {
        var clean = StripDropShadow(lightPixels);
        var darkArt = new byte[clean.Length];

        const double darkR = 23, darkG = 25, darkB = 33;
        const double lightR = 245, lightG = 247, lightB = 252;
        bool keepOriginalCoreContrast = role is CursorRole.Precision or CursorRole.Beam;

        for (int i = 0; i < clean.Length; i += 4)
        {
            byte a = clean[i + 3];
            if (a == 0) continue;

            double b = clean[i], g = clean[i + 1], r = clean[i + 2];
            double maxC = Math.Max(r, Math.Max(g, b));
            double minC = Math.Min(r, Math.Min(g, b));
            double chroma = maxC - minC;
            double sat = maxC > 1 ? chroma / maxC : 0;

            if (keepOriginalCoreContrast)
            {
                double lum = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0;
                darkArt[i] = ClampByte(Lerp(darkB, lightB, lum));
                darkArt[i + 1] = ClampByte(Lerp(darkG, lightG, lum));
                darkArt[i + 2] = ClampByte(Lerp(darkR, lightR, lum));
                darkArt[i + 3] = a;
                continue;
            }

            if (chroma > 36 && sat > 0.22)
            {
                if (sat < 0.45 && maxC > 190)
                {
                    double colorWeight = Math.Clamp((sat - 0.22) / 0.23, 0.0, 1.0);
                    darkArt[i] = ClampByte(Lerp(darkB, b, colorWeight));
                    darkArt[i + 1] = ClampByte(Lerp(darkG, g, colorWeight));
                    darkArt[i + 2] = ClampByte(Lerp(darkR, r, colorWeight));
                    darkArt[i + 3] = a;
                }
                else
                {
                    darkArt[i] = (byte)b;
                    darkArt[i + 1] = (byte)g;
                    darkArt[i + 2] = (byte)r;
                    darkArt[i + 3] = a;
                }
            }
            else
            {
                double lum = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0;
                double t = Math.Clamp((lum - 0.11) / 0.87, 0.0, 1.0);
                double inv = 1.0 - t;
                inv = inv < 0.5 ? 0.5 * Math.Pow(inv * 2.0, 1.12) : 1.0 - 0.5 * Math.Pow((1.0 - inv) * 2.0, 1.12);

                darkArt[i] = ClampByte(Lerp(darkB, lightB, inv));
                darkArt[i + 1] = ClampByte(Lerp(darkG, lightG, inv));
                darkArt[i + 2] = ClampByte(Lerp(darkR, lightR, inv));
                darkArt[i + 3] = a;
            }
        }

        return ApplyDropShadow(darkArt, offsetX: 3.5, offsetY: 5.5, sigma: 5.0, opacity: 0.30);
    }

    internal static byte[] RecolorSpinner(byte[] src, SpinnerPalette palette)
    {
        var dst = new byte[src.Length];
        Buffer.BlockCopy(src, 0, dst, 0, src.Length);

        const int w = CanvasSize, h = CanvasSize;

        double sumX = 0, sumY = 0;
        int count = 0;
        if (palette.IsDualHueGradient)
        {
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int p = (y * w + x) * 4;
                    byte a = src[p + 3];
                    if (a < 80) continue;
                    byte b = src[p], g = src[p + 1], r = src[p + 2];
                    int maxC = Math.Max(r, Math.Max(g, b));
                    int minC = Math.Min(r, Math.Min(g, b));
                    if (maxC > 75 && (maxC - minC) > 35 && (b - g) > 20)
                    {
                        sumX += x; sumY += y; count++;
                    }
                }
            }
        }

        double cx = count > 0 ? sumX / count : w / 2.0;
        double cy = count > 0 ? sumY / count : h / 2.0;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int p = (y * w + x) * 4;
                byte a = src[p + 3];
                if (a == 0) continue;

                double b = src[p], g = src[p + 1], r = src[p + 2];
                double maxC = Math.Max(r, Math.Max(g, b));
                double minC = Math.Min(r, Math.Min(g, b));
                double chroma = maxC - minC;
                if (maxC < 75 || chroma <= 22) continue;

                double sat = chroma / maxC;
                if (sat <= 0.12 || (b - g) <= 18) continue;

                double lum = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0;
                double t;
                if (palette.IsDualHueGradient)
                {
                    double dx = (x - cx) / 55.0;
                    double dy = (y - cy) / 55.0;
                    t = Math.Clamp(0.5 + 0.5 * (dx * 0.72 + dy * 0.72), 0.0, 1.0);
                }
                else
                {
                    t = Math.Clamp((0.62 - lum) / 0.28, 0.0, 1.0);
                }

                double tr = Lerp(palette.ColorStart.R, palette.ColorEnd.R, t);
                double tg = Lerp(palette.ColorStart.G, palette.ColorEnd.G, t);
                double tb = Lerp(palette.ColorStart.B, palette.ColorEnd.B, t);

                double weight = Math.Clamp((chroma - 22.0) / 85.0, 0.0, 1.0);
                if (weight < 1.0)
                {
                    double nr, ng, nb;
                    if (lum < 0.35) { nr = 23; ng = 25; nb = 33; }
                    else { nr = 255; ng = 255; nb = 255; }

                    dst[p] = ClampByte(Lerp(nb, tb, weight));
                    dst[p + 1] = ClampByte(Lerp(ng, tg, weight));
                    dst[p + 2] = ClampByte(Lerp(nr, tr, weight));
                }
                else
                {
                    dst[p] = ClampByte(tb);
                    dst[p + 1] = ClampByte(tg);
                    dst[p + 2] = ClampByte(tr);
                }
            }
        }

        return dst;
    }

    internal static byte[] Rotate90CW(byte[] src, double srcCx, double srcCy, double dstCx, double dstCy)
    {
        const int w = CanvasSize, h = CanvasSize;
        var dst = new byte[src.Length];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                double dx = x - dstCx;
                double dy = y - dstCy;
                double sx = srcCx + dy;
                double sy = srcCy - dx;
                SampleBilinear(src, w, h, sx, sy, out byte b, out byte g, out byte r, out byte a);
                int idx = (y * w + x) * 4;
                dst[idx] = b;
                dst[idx + 1] = g;
                dst[idx + 2] = r;
                dst[idx + 3] = a;
            }
        }
        return dst;
    }

    private static byte[] RenderBubblyUpArrow()
    {
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            var geom = new StreamGeometry();
            using (var ctx = geom.Open())
            {
                ctx.BeginFigure(new Point(80, 22), isFilled: true, isClosed: true);
                ctx.LineTo(new Point(118, 64), isStroked: true, isSmoothJoin: true);
                ctx.LineTo(new Point(95, 64), isStroked: true, isSmoothJoin: true);
                ctx.LineTo(new Point(95, 130), isStroked: true, isSmoothJoin: true);
                ctx.LineTo(new Point(65, 130), isStroked: true, isSmoothJoin: true);
                ctx.LineTo(new Point(65, 64), isStroked: true, isSmoothJoin: true);
                ctx.LineTo(new Point(42, 64), isStroked: true, isSmoothJoin: true);
            }
            geom.Freeze();

            var pen = new Pen(new SolidColorBrush(Color.FromRgb(0x18, 0x18, 0x20)), 12.0)
            {
                LineJoin = PenLineJoin.Round,
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            pen.Freeze();

            dc.DrawGeometry(Brushes.White, pen, geom);
        }

        return RenderVisualToBgra(dv, CanvasSize, CanvasSize);
    }

    private static byte[] ComposeHandWithBadge(byte[] cleanHand, bool isPin)
    {
        var handBmp = BitmapSource.Create(CanvasSize, CanvasSize, 96, 96, PixelFormats.Bgra32, null, cleanHand, CanvasSize * 4);
        handBmp.Freeze();

        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            RenderOptions.SetBitmapScalingMode(dv, BitmapScalingMode.HighQuality);
            dc.DrawImage(handBmp, new Rect(-8, 5, CanvasSize * 0.82, CanvasSize * 0.82));

            var outlineBrush = new SolidColorBrush(Color.FromRgb(0x18, 0x18, 0x20));
            outlineBrush.Freeze();
            var thickPen = new Pen(outlineBrush, 8.5)
            {
                LineJoin = PenLineJoin.Round,
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            thickPen.Freeze();

            if (isPin)
            {
                var pinGeom = new StreamGeometry();
                using (var ctx = pinGeom.Open())
                {
                    ctx.BeginFigure(new Point(118, 128), true, true);
                    ctx.BezierTo(new Point(100, 108), new Point(92, 95), new Point(92, 82), true, true);
                    ctx.ArcTo(new Point(144, 82), new Size(26, 26), 0, false, SweepDirection.Clockwise, true, true);
                    ctx.BezierTo(new Point(144, 95), new Point(136, 108), new Point(118, 128), true, true);
                }
                pinGeom.Freeze();
                dc.DrawGeometry(Brushes.White, thickPen, pinGeom);
                dc.DrawEllipse(outlineBrush, null, new Point(118, 82), 8.5, 8.5);
            }
            else
            {
                var bodyGeom = new StreamGeometry();
                using (var ctx = bodyGeom.Open())
                {
                    ctx.BeginFigure(new Point(94, 122), true, true);
                    ctx.BezierTo(new Point(94, 100), new Point(142, 100), new Point(142, 122), true, true);
                    ctx.LineTo(new Point(142, 127), true, true);
                    ctx.LineTo(new Point(94, 127), true, true);
                }
                bodyGeom.Freeze();
                dc.DrawGeometry(Brushes.White, thickPen, bodyGeom);
                dc.DrawEllipse(Brushes.White, thickPen, new Point(118, 79), 15.5, 15.5);
            }
        }

        return RenderVisualToBgra(dv, CanvasSize, CanvasSize);
    }

    internal static byte[] RenderVisualToBgra(DrawingVisual visual, int w, int h)
    {
        var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(visual);
        var converted = new FormatConvertedBitmap(rtb, PixelFormats.Bgra32, null, 0);
        var pixels = new byte[w * h * 4];
        converted.CopyPixels(pixels, w * 4, 0);
        return pixels;
    }

    internal static byte[] ApplyDropShadow(
        byte[] art,
        double offsetX = 4.0,
        double offsetY = 6.0,
        double sigma = 5.2,
        double opacity = 0.25,
        Color? shadowColor = null)
    {
        const int w = CanvasSize, h = CanvasSize;
        var sc = shadowColor ?? Color.FromRgb(10, 12, 18);

        var alphaMap = new double[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                double sx = x - offsetX;
                double sy = y - offsetY;
                SampleBilinear(art, w, h, sx, sy, out _, out _, out _, out byte a);
                alphaMap[y * w + x] = a / 255.0;
            }
        }

        int radius = (int)Math.Ceiling(sigma * 3.0);
        var kernel = new double[radius * 2 + 1];
        double kSum = 0;
        for (int i = -radius; i <= radius; i++)
        {
            double v = Math.Exp(-(i * i) / (2.0 * sigma * sigma));
            kernel[i + radius] = v;
            kSum += v;
        }
        for (int i = 0; i < kernel.Length; i++) kernel[i] /= kSum;

        var temp = new double[w * h];
        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                double acc = 0;
                for (int k = -radius; k <= radius; k++)
                {
                    int nx = Math.Clamp(x + k, 0, w - 1);
                    acc += alphaMap[row + nx] * kernel[k + radius];
                }
                temp[row + x] = acc;
            }
        }

        var shadow = new double[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                double acc = 0;
                for (int k = -radius; k <= radius; k++)
                {
                    int ny = Math.Clamp(y + k, 0, h - 1);
                    acc += temp[ny * w + x] * kernel[k + radius];
                }
                shadow[y * w + x] = Math.Clamp(acc * opacity, 0.0, 1.0);
            }
        }

        var result = new byte[art.Length];
        for (int i = 0; i < w * h; i++)
        {
            int p = i * 4;
            double sa = art[p + 3] / 255.0;
            double da = shadow[i];
            double outA = sa + da * (1.0 - sa);
            if (outA <= 0.0001) continue;

            double sr = art[p + 2], sg = art[p + 1], sb = art[p];
            double outR = (sr * sa + sc.R * da * (1.0 - sa)) / outA;
            double outG = (sg * sa + sc.G * da * (1.0 - sa)) / outA;
            double outB = (sb * sa + sc.B * da * (1.0 - sa)) / outA;

            result[p] = ClampByte(outB);
            result[p + 1] = ClampByte(outG);
            result[p + 2] = ClampByte(outR);
            result[p + 3] = ClampByte(outA * 255.0);
        }
        return result;
    }

    internal static byte[] BuildMultiDpiCur(byte[] master160, double srcHotX, double srcHotY, double scale)
    {
        var layers = new List<CursorImageLayer>(CursorBinaryCodec.StandardSizes.Length);
        foreach (int targetSize in CursorBinaryCodec.StandardSizes)
        {
            double dstCenter = targetSize / 2.0;
            double srcCenter = CanvasSize / 2.0;

            var pixels = ResampleLanczos(master160, CanvasSize, CanvasSize, targetSize, targetSize,
                scale, srcCenter, srcCenter, dstCenter, dstCenter);

            double factor = (targetSize / (double)CanvasSize) * scale;
            int hx = (int)Math.Round(dstCenter + (srcHotX - srcCenter) * factor);
            int hy = (int)Math.Round(dstCenter + (srcHotY - srcCenter) * factor);
            hx = Math.Clamp(hx, 0, targetSize - 1);
            hy = Math.Clamp(hy, 0, targetSize - 1);

            layers.Add(new CursorImageLayer(targetSize, targetSize, (ushort)hx, (ushort)hy, pixels));
        }
        return CursorBinaryCodec.EncodeCur(layers);
    }

    internal static byte[] ResampleLanczos(
        byte[] src, int srcW, int srcH,
        int dstW, int dstH,
        double scale,
        double srcCx, double srcCy,
        double dstCx, double dstCy)
    {
        var dst = new byte[dstW * dstH * 4];
        double factor = (dstW / (double)srcW) * scale;
        double invFactor = 1.0 / factor;
        const double a = 3.0;
        double support = a * Math.Max(1.0, invFactor);
        double filterScale = Math.Min(1.0, factor);

        var preB = new double[srcW * srcH];
        var preG = new double[srcW * srcH];
        var preR = new double[srcW * srcH];
        var preA = new double[srcW * srcH];
        for (int i = 0; i < srcW * srcH; i++)
        {
            int p = i * 4;
            double alpha = src[p + 3] / 255.0;
            preA[i] = alpha;
            preB[i] = src[p] * alpha;
            preG[i] = src[p + 1] * alpha;
            preR[i] = src[p + 2] * alpha;
        }

        var tmpB = new double[srcH * dstW];
        var tmpG = new double[srcH * dstW];
        var tmpR = new double[srcH * dstW];
        var tmpA = new double[srcH * dstW];

        for (int dx = 0; dx < dstW; dx++)
        {
            double sxCenter = srcCx + ((dx + 0.5) - dstCx) * invFactor - 0.5;
            int x0 = Math.Max(0, (int)Math.Floor(sxCenter - support));
            int x1 = Math.Min(srcW - 1, (int)Math.Ceiling(sxCenter + support));
            if (x0 > x1) continue;

            int len = x1 - x0 + 1;
            var weights = new double[len];
            double wSum = 0;
            for (int k = 0; k < len; k++)
            {
                double dist = ((x0 + k) - sxCenter) * filterScale;
                double w = Lanczos(dist, a);
                weights[k] = w;
                wSum += w;
            }
            if (Math.Abs(wSum) < 1e-9) continue;

            for (int y = 0; y < srcH; y++)
            {
                double ab = 0, ag = 0, ar = 0, aa = 0;
                int sRow = y * srcW;
                for (int k = 0; k < len; k++)
                {
                    double w = weights[k];
                    int si = sRow + x0 + k;
                    ab += preB[si] * w;
                    ag += preG[si] * w;
                    ar += preR[si] * w;
                    aa += preA[si] * w;
                }
                int di = y * dstW + dx;
                tmpB[di] = ab / wSum;
                tmpG[di] = ag / wSum;
                tmpR[di] = ar / wSum;
                tmpA[di] = aa / wSum;
            }
        }

        for (int dy = 0; dy < dstH; dy++)
        {
            double syCenter = srcCy + ((dy + 0.5) - dstCy) * invFactor - 0.5;
            int y0 = Math.Max(0, (int)Math.Floor(syCenter - support));
            int y1 = Math.Min(srcH - 1, (int)Math.Ceiling(syCenter + support));
            if (y0 > y1) continue;

            int len = y1 - y0 + 1;
            var weights = new double[len];
            double wSum = 0;
            for (int k = 0; k < len; k++)
            {
                double dist = ((y0 + k) - syCenter) * filterScale;
                double w = Lanczos(dist, a);
                weights[k] = w;
                wSum += w;
            }
            if (Math.Abs(wSum) < 1e-9) continue;

            for (int dx = 0; dx < dstW; dx++)
            {
                double ab = 0, ag = 0, ar = 0, aa = 0;
                for (int k = 0; k < len; k++)
                {
                    double w = weights[k];
                    int ti = (y0 + k) * dstW + dx;
                    ab += tmpB[ti] * w;
                    ag += tmpG[ti] * w;
                    ar += tmpR[ti] * w;
                    aa += tmpA[ti] * w;
                }
                double alpha = Math.Clamp(aa / wSum, 0.0, 1.0);
                if (alpha <= 0.002) continue;

                int dp = (dy * dstW + dx) * 4;
                dst[dp] = ClampByte((ab / wSum) / alpha);
                dst[dp + 1] = ClampByte((ag / wSum) / alpha);
                dst[dp + 2] = ClampByte((ar / wSum) / alpha);
                dst[dp + 3] = ClampByte(alpha * 255.0);
            }
        }

        return dst;
    }

    private static double Lanczos(double x, double a)
    {
        if (Math.Abs(x) < 1e-9) return 1.0;
        if (Math.Abs(x) >= a) return 0.0;
        double px = Math.PI * x;
        return (a * Math.Sin(px) * Math.Sin(px / a)) / (px * px);
    }

    internal static void SampleBilinear(byte[] src, int w, int h, double x, double y, out byte b, out byte g, out byte r, out byte a)
    {
        int x0 = (int)Math.Floor(x);
        int y0 = (int)Math.Floor(y);
        double fx = x - x0;
        double fy = y - y0;

        double accB = 0, accG = 0, accR = 0, accA = 0;
        for (int dy = 0; dy <= 1; dy++)
        {
            int sy = y0 + dy;
            double wy = dy == 0 ? (1.0 - fy) : fy;
            if (sy < 0 || sy >= h) continue;
            for (int dx = 0; dx <= 1; dx++)
            {
                int sx = x0 + dx;
                double wx = dx == 0 ? (1.0 - fx) : fx;
                if (sx < 0 || sx >= w) continue;

                double wt = wx * wy;
                int idx = (sy * w + sx) * 4;
                double alpha = src[idx + 3] / 255.0;
                accA += alpha * wt;
                accB += src[idx] * alpha * wt;
                accG += src[idx + 1] * alpha * wt;
                accR += src[idx + 2] * alpha * wt;
            }
        }

        if (accA <= 0.001)
        {
            b = g = r = a = 0;
            return;
        }
        b = ClampByte(accB / accA);
        g = ClampByte(accG / accA);
        r = ClampByte(accR / accA);
        a = ClampByte(accA * 255.0);
    }

    internal static string BuildInstallInf(
        string familySlug,
        string familyTitle,
        string modeName,
        string sizeFolder,
        string colorFolder,
        string colorDisplayName,
        bool selfContained)
    {
        string modeTitle = char.ToUpperInvariant(modeName[0]) + modeName[1..];
        string sizeTitle = sizeFolder.Contains("small") ? "Small" : "Regular";
        string dirSlug = $"W11_{familySlug}_{modeName}_{(sizeFolder.Contains("small") ? "small" : "regular")}";
        string schemeName = $"{familyTitle} {modeTitle} {sizeTitle} - {colorDisplayName}";
        string curDir = selfContained ? $@"Cursors\{dirSlug}\{colorFolder}" : $@"Cursors\{dirSlug}\base";
        string aniDir = $@"Cursors\{dirSlug}\{colorFolder}";
        string curPrefix = selfContained ? "" : @"..\base\";

        return $"""
            [Version]
            signature="$WINDOWS NT$"
            {schemeName}

            [DefaultInstall]
            CopyFiles = Scheme.Cur, Scheme.Ani
            AddReg    = Scheme.Reg, Wreg

            [DestinationDirs]
            Scheme.Cur = 10,"%CUR_DIR%"
            Scheme.Ani = 10,"%ANI_DIR%"

            [Scheme.Reg]
            HKCU,"Control Panel\Cursors\Schemes","%SCHEME_NAME%",,"%10%\%CUR_DIR%\%pointer%,%10%\%CUR_DIR%\%help%,%10%\%ANI_DIR%\%working%,%10%\%ANI_DIR%\%busy%,%10%\%CUR_DIR%\%precision%,%10%\%CUR_DIR%\%text%,%10%\%CUR_DIR%\%hand%,%10%\%CUR_DIR%\%unavailable%,%10%\%CUR_DIR%\%vert%,%10%\%CUR_DIR%\%horz%,%10%\%CUR_DIR%\%dgn1%,%10%\%CUR_DIR%\%dgn2%,%10%\%CUR_DIR%\%move%,%10%\%CUR_DIR%\%alternate%,%10%\%CUR_DIR%\%link%,%10%\%CUR_DIR%\%person%,%10%\%CUR_DIR%\%pin%"

            [Wreg]
            HKCU,"Control Panel\Cursors",,0x00020000,"%SCHEME_NAME%"
            HKCU,"Control Panel\Cursors",AppStarting,0x00020000,"%10%\%ANI_DIR%\%working%"
            HKCU,"Control Panel\Cursors",Arrow,0x00020000,"%10%\%CUR_DIR%\%pointer%"
            HKCU,"Control Panel\Cursors",Crosshair,0x00020000,"%10%\%CUR_DIR%\%precision%"
            HKCU,"Control Panel\Cursors",Hand,0x00020000,"%10%\%CUR_DIR%\%link%"
            HKCU,"Control Panel\Cursors",Help,0x00020000,"%10%\%CUR_DIR%\%help%"
            HKCU,"Control Panel\Cursors",IBeam,0x00020000,"%10%\%CUR_DIR%\%text%"
            HKCU,"Control Panel\Cursors",No,0x00020000,"%10%\%CUR_DIR%\%unavailable%"
            HKCU,"Control Panel\Cursors",NWPen,0x00020000,"%10%\%CUR_DIR%\%hand%"
            HKCU,"Control Panel\Cursors",SizeAll,0x00020000,"%10%\%CUR_DIR%\%move%"
            HKCU,"Control Panel\Cursors",SizeNESW,0x00020000,"%10%\%CUR_DIR%\%dgn2%"
            HKCU,"Control Panel\Cursors",SizeNS,0x00020000,"%10%\%CUR_DIR%\%vert%"
            HKCU,"Control Panel\Cursors",SizeNWSE,0x00020000,"%10%\%CUR_DIR%\%dgn1%"
            HKCU,"Control Panel\Cursors",SizeWE,0x00020000,"%10%\%CUR_DIR%\%horz%"
            HKCU,"Control Panel\Cursors",UpArrow,0x00020000,"%10%\%CUR_DIR%\%alternate%"
            HKCU,"Control Panel\Cursors",Wait,0x00020000,"%10%\%ANI_DIR%\%busy%"
            HKCU,"Control Panel\Cursors",Person,0x00020000,"%10%\%CUR_DIR%\%person%"
            HKCU,"Control Panel\Cursors",Pin,0x00020000,"%10%\%CUR_DIR%\%pin%"

            [Scheme.Cur]
            "{curPrefix}pointer.cur"
            "{curPrefix}help.cur"
            "{curPrefix}precision.cur"
            "{curPrefix}handwriting.cur"
            "{curPrefix}unavailable.cur"
            "{curPrefix}vert.cur"
            "{curPrefix}horz.cur"
            "{curPrefix}dgn1.cur"
            "{curPrefix}dgn2.cur"
            "{curPrefix}move.cur"
            "{curPrefix}alternate.cur"
            "{curPrefix}link.cur"
            "{curPrefix}beam.cur"
            "{curPrefix}pin.cur"
            "{curPrefix}person.cur"

            [Scheme.Ani]
            "working.ani"
            "busy.ani"

            [Strings]
            CUR_DIR     = "{curDir}"
            ANI_DIR     = "{aniDir}"
            SCHEME_NAME = "{schemeName}"
            pointer     = "pointer.cur"
            help        = "help.cur"
            working     = "working.ani"
            busy        = "busy.ani"
            precision   = "precision.cur"
            hand        = "handwriting.cur"
            text        = "beam.cur"
            unavailable = "unavailable.cur"
            vert        = "vert.cur"
            horz        = "horz.cur"
            dgn1        = "dgn1.cur"
            dgn2        = "dgn2.cur"
            move        = "move.cur"
            alternate   = "alternate.cur"
            link        = "link.cur"
            person      = "person.cur"
            pin         = "pin.cur"
            """;
    }

    public static void GeneratePreviewSheet(
        string outRoot,
        string titlePrefix,
        bool isDark,
        IReadOnlyList<SpinnerPalette> palettes,
        string outputPngPath)
    {
        int pCols = 4;
        int pRows = (int)Math.Ceiling(palettes.Count / (double)pCols);
        const int W = 1200;
        int H = 680 + pRows * 166 + 44;

        string modeName = isDark ? "dark" : "light";
        string regDir = Path.Combine(outRoot, modeName, "regular size");
        string baseDir = Path.Combine(regDir, "base");

        var bgBrush = new SolidColorBrush(isDark ? Color.FromRgb(0xE6, 0xE8, 0xEE) : Color.FromRgb(0x1C, 0x1E, 0x26));
        var cardBrush = new SolidColorBrush(isDark ? Color.FromRgb(0xF3, 0xF5, 0xF9) : Color.FromRgb(0x25, 0x28, 0x33));
        var titleBrush = new SolidColorBrush(isDark ? Color.FromRgb(0x18, 0x1A, 0x22) : Color.FromRgb(0xF4, 0xF6, 0xFC));
        var subBrush = new SolidColorBrush(isDark ? Color.FromRgb(0x55, 0x5C, 0x6E) : Color.FromRgb(0x9E, 0xA6, 0xB8));

        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            RenderOptions.SetBitmapScalingMode(dv, BitmapScalingMode.HighQuality);
            dc.DrawRectangle(bgBrush, null, new Rect(0, 0, W, H));

            DrawText(dc, $"{titlePrefix} — {(isDark ? "Dark" : "Light")}", 34, FontWeights.Bold, titleBrush, 48, 36);
            DrawText(dc, $"ALL 17 CURSORS (REGULAR SIZE · MULTI-DPI 32/48/64/96)", 14, FontWeights.SemiBold, subBrush, 48, 86);

            int cols = 6;
            double startX = 48, startY = 122, cellW = 178, cellH = 148, gap = 12;
            string firstColor = palettes[0].FolderName;
            for (int i = 0; i < CursorPackCatalog.AllRoles.Count; i++)
            {
                var meta = CursorPackCatalog.AllRoles[i];
                int col = i % cols;
                int row = i / cols;
                double cx = startX + col * (cellW + gap);
                double cy = startY + row * (cellH + gap);

                dc.DrawRoundedRectangle(cardBrush, null, new Rect(cx, cy, cellW, cellH), 16, 16);

                string file = meta.IsAnimated
                    ? Path.Combine(regDir, firstColor, meta.FileStem + ".ani")
                    : Path.Combine(baseDir, meta.FileStem + ".cur");

                if (File.Exists(file))
                {
                    var parsed = CursorBinaryCodec.ReadCursorFile(file, 96);
                    var img = parsed.Frames[Math.Min(4, parsed.Frames.Count - 1)].Image;
                    dc.DrawImage(img, new Rect(cx + (cellW - 84) / 2, cy + 16, 84, 84));
                }

                DrawCenteredText(dc, meta.FileStem, 14, FontWeights.Medium, titleBrush, cx + cellW / 2, cy + 114);
            }

            double colorSectionY = 630;
            DrawText(dc, $"SPINNER ACCENT COLORS ({palettes.Count} ANIMATED PRESETS)", 14, FontWeights.SemiBold, subBrush, 48, colorSectionY);

            double pStartY = colorSectionY + 34, pCellW = 266, pCellH = 152, pGap = 14;
            for (int i = 0; i < palettes.Count; i++)
            {
                var pal = palettes[i];
                int col = i % pCols;
                int row = i / pCols;
                double cx = startX + col * (pCellW + pGap);
                double cy = pStartY + row * (pCellH + pGap);

                dc.DrawRoundedRectangle(cardBrush, null, new Rect(cx, cy, pCellW, pCellH), 16, 16);

                string wPath = Path.Combine(regDir, pal.FolderName, "working.ani");
                string bPath = Path.Combine(regDir, pal.FolderName, "busy.ani");
                if (File.Exists(wPath))
                {
                    var wp = CursorBinaryCodec.ReadCursorFile(wPath, 96);
                    dc.DrawImage(wp.Frames[Math.Min(4, wp.Frames.Count - 1)].Image, new Rect(cx + 36, cy + 18, 86, 86));
                }
                if (File.Exists(bPath))
                {
                    var bp = CursorBinaryCodec.ReadCursorFile(bPath, 96);
                    dc.DrawImage(bp.Frames[Math.Min(4, bp.Frames.Count - 1)].Image, new Rect(cx + 144, cy + 18, 86, 86));
                }

                DrawCenteredText(dc, pal.DisplayName, 14, FontWeights.SemiBold, titleBrush, cx + pCellW / 2, cy + 116);
            }
        }

        var rtb = new RenderTargetBitmap(W, H, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(rtb));
        using var fs = File.Create(outputPngPath);
        enc.Save(fs);
    }

    internal static void DrawText(DrawingContext dc, string text, double size, FontWeight weight, Brush brush, double x, double y)
    {
        var ft = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, weight, FontStretches.Normal),
            size, brush, 1.0);
        dc.DrawText(ft, new Point(x, y));
    }

    internal static void DrawCenteredText(DrawingContext dc, string text, double size, FontWeight weight, Brush brush, double centerX, double y)
    {
        var ft = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, weight, FontStretches.Normal),
            size, brush, 1.0);
        dc.DrawText(ft, new Point(centerX - ft.Width / 2.0, y));
    }

    internal static double Lerp(double a, double b, double t) => a + (b - a) * t;
    internal static byte ClampByte(double v) => (byte)Math.Clamp((int)Math.Round(v), 0, 255);
    internal static string SanitizeFolder(string s)
    {
        var sb = new StringBuilder();
        foreach (var ch in s.ToLowerInvariant())
            if (char.IsLetterOrDigit(ch) || ch == '_' || ch == '-') sb.Append(ch);
            else if (ch == ' ') sb.Append('_');
        return sb.Length > 0 ? sb.ToString() : "custom";
    }
}
