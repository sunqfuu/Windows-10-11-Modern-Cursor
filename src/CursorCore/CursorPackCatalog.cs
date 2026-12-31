using System.IO;
using System.Windows.Media;

namespace CursorCore;

public enum CursorRole
{
    Pointer,
    Help,
    Working,
    Busy,
    Precision,
    Beam,
    Handwriting,
    Unavailable,
    Vert,
    Horz,
    Dgn1,
    Dgn2,
    Move,
    Alternate,
    Link,
    Person,
    Pin
}

public sealed record CursorRoleMeta(
    CursorRole Role,
    string FileStem,
    string RegistryKey,
    string DisplayName,
    string TurkishName,
    bool IsAnimated
);

public sealed record CursorPack(
    string Id,
    string Family,
    string ThemeMode,        // "Light", "Dark", "Pastel", "Neon"
    string SizeLabel,        // "Regular" or "Small"
    string ColorFolder,
    string ColorDisplayName,
    Color SwatchPrimary,
    Color SwatchSecondary,
    string SchemeName,
    string BaseDir,
    string AniDir,
    string? AltPrecisionPath,
    IReadOnlyDictionary<CursorRole, string> Files
)
{
    public bool IsCustom => ColorFolder.StartsWith("99_", StringComparison.OrdinalIgnoreCase);

    public string GetFileForRole(CursorRole role, bool useAltPrecision = false)
    {
        if (role == CursorRole.Precision && useAltPrecision && !string.IsNullOrEmpty(AltPrecisionPath) && File.Exists(AltPrecisionPath))
            return AltPrecisionPath;
        return Files.TryGetValue(role, out var path) ? path : string.Empty;
    }
}

public static class CursorPackCatalog
{
    public static readonly string[] FamilyOrder =
    [
        "Bubbly (Ref)",
        "Bubbly Pastel",
        "Neon Cyber",
        "Sharp Minimal",
        "Glass Frosted",
        "Modern Classic"
    ];

    public static readonly IReadOnlyList<CursorRoleMeta> AllRoles =
    [
        new(CursorRole.Pointer,     "pointer",     "Arrow",       "Normal Select",      "Normal Seçim",      false),
        new(CursorRole.Help,        "help",        "Help",        "Help Select",        "Yardım",            false),
        new(CursorRole.Working,     "working",     "AppStarting", "Working",            "Arka Planda Çalış.",true),
        new(CursorRole.Busy,        "busy",        "Wait",        "Busy",               "Meşgul",            true),
        new(CursorRole.Precision,   "precision",   "Crosshair",   "Precision Select",   "Hassas Seçim",      false),
        new(CursorRole.Beam,        "beam",        "IBeam",       "Text Select",        "Metin Seçimi",      false),
        new(CursorRole.Handwriting, "handwriting", "NWPen",       "Handwriting",        "El Yazısı",         false),
        new(CursorRole.Unavailable, "unavailable", "No",          "Unavailable",        "Kullanılamaz",      false),
        new(CursorRole.Vert,        "vert",        "SizeNS",      "Vertical Resize",    "Dikey Boyut",       false),
        new(CursorRole.Horz,        "horz",        "SizeWE",      "Horizontal Resize",  "Yatay Boyut",       false),
        new(CursorRole.Dgn1,        "dgn1",        "SizeNWSE",    "Diagonal 1",         "Çapraz 1",          false),
        new(CursorRole.Dgn2,        "dgn2",        "SizeNESW",    "Diagonal 2",         "Çapraz 2",          false),
        new(CursorRole.Move,        "move",        "SizeAll",     "Move",               "Taşı",              false),
        new(CursorRole.Alternate,   "alternate",   "UpArrow",     "Alternate Select",   "Alternatif Seçim",  false),
        new(CursorRole.Link,        "link",        "Hand",        "Link Select",        "Bağlantı Seçimi",   false),
        new(CursorRole.Person,      "person",      "Person",      "Person Select",      "Kişi Seçimi",       false),
        new(CursorRole.Pin,         "pin",         "Pin",         "Location Select",    "Konum Seçimi",      false),
    ];

    public static string FindWorkspaceRoot(string? startDir = null)
    {
        var dir = new DirectoryInfo(startDir ?? AppContext.BaseDirectory);
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Windows Modern Cursor Project")) ||
                Directory.Exists(Path.Combine(dir.FullName, "Windows Modern Cursor Project - Bubbly")) ||
                Directory.Exists(Path.Combine(dir.FullName, "ref")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        return Environment.CurrentDirectory;
    }

    public static List<CursorPack> DiscoverAllPacks(string workspaceRoot)
    {
        var packs = new List<CursorPack>();

        var roots = new (string Folder, string Family)[]
        {
            ("Windows Modern Cursor Project - Bubbly", "Bubbly (Ref)"),
            ("Windows Modern Cursor Project - Pastel", "Bubbly Pastel"),
            ("Windows Modern Cursor Project - Neon",   "Neon Cyber"),
            ("Windows Modern Cursor Project - Sharp",  "Sharp Minimal"),
            ("Windows Modern Cursor Project - Glass",  "Glass Frosted"),
            ("Windows Modern Cursor Project",          "Modern Classic"),
        };

        foreach (var (folder, family) in roots)
        {
            string full = Path.Combine(workspaceRoot, folder);
            if (Directory.Exists(full))
                ScanFamilyRoot(full, family, packs);
        }

        return packs;
    }

    public static bool DeleteCustomPack(CursorPack pack)
    {
        if (!pack.IsCustom)
            throw new InvalidOperationException("Only custom-generated cursor packs can be deleted.");

        if (string.IsNullOrWhiteSpace(pack.AniDir) || !Directory.Exists(pack.AniDir))
            return false;

        Directory.Delete(pack.AniDir, recursive: true);
        return true;
    }

    private static void ScanFamilyRoot(string familyRoot, string familyName, List<CursorPack> output)
    {
        foreach (var modeDir in Directory.GetDirectories(familyRoot))
        {
            string modeFolder = Path.GetFileName(modeDir).ToLowerInvariant();
            string? themeMode = modeFolder switch
            {
                "light"  => "Light",
                "dark"   => "Dark",
                "pastel" => "Pastel",
                "neon"   => "Neon",
                _ => null
            };
            if (themeMode == null) continue;

            foreach (var sizeDir in Directory.GetDirectories(modeDir))
            {
                string sizeFolder = Path.GetFileName(sizeDir);
                string sharedBaseDir = Path.Combine(sizeDir, "base");
                bool hasSharedBase = Directory.Exists(sharedBaseDir);

                string sizeLabel = sizeFolder.Contains("small", StringComparison.OrdinalIgnoreCase) ? "Small" : "Regular";
                string? altPrec = Path.Combine(sizeDir, "alternatives", "precision.cur");
                if (!File.Exists(altPrec)) altPrec = null;

                var colorDirs = Directory.GetDirectories(sizeDir)
                    .Where(d =>
                    {
                        var n = Path.GetFileName(d);
                        return !n.Equals("base", StringComparison.OrdinalIgnoreCase) &&
                               !n.Equals("alternatives", StringComparison.OrdinalIgnoreCase) &&
                               File.Exists(Path.Combine(d, "working.ani")) &&
                               File.Exists(Path.Combine(d, "busy.ani"));
                    })
                    .OrderBy(d => Path.GetFileName(d), StringComparer.OrdinalIgnoreCase);

                foreach (var colorDir in colorDirs)
                {
                    bool selfContained = File.Exists(Path.Combine(colorDir, "pointer.cur"));
                    if (!selfContained && !hasSharedBase)
                        continue;

                    string effectiveBaseDir = selfContained ? colorDir : sharedBaseDir;
                    string colorFolder = Path.GetFileName(colorDir);
                    var (displayName, primary, secondary) = ResolveColorMeta(colorFolder, familyName);

                    var files = new Dictionary<CursorRole, string>();
                    foreach (var meta in AllRoles)
                    {
                        string path = meta.IsAnimated
                            ? Path.Combine(colorDir, meta.FileStem + ".ani")
                            : Path.Combine(effectiveBaseDir, meta.FileStem + ".cur");
                        if (File.Exists(path))
                            files[meta.Role] = path;
                    }

                    string modePart = themeMode is "Light" or "Dark" ? $" {themeMode}" : "";
                    string schemeName = $"{familyName}{modePart} {sizeLabel} - {displayName}";
                    string id = $"{familyName}|{themeMode}|{sizeLabel}|{colorFolder}";

                    output.Add(new CursorPack(
                        Id: id,
                        Family: familyName,
                        ThemeMode: themeMode,
                        SizeLabel: sizeLabel,
                        ColorFolder: colorFolder,
                        ColorDisplayName: displayName,
                        SwatchPrimary: primary,
                        SwatchSecondary: secondary,
                        SchemeName: schemeName,
                        BaseDir: effectiveBaseDir,
                        AniDir: colorDir,
                        AltPrecisionPath: altPrec,
                        Files: files
                    ));
                }
            }
        }
    }

    public static (string DisplayName, Color Primary, Color Secondary) ResolveColorMeta(string folderName, string familyName)
    {
        string clean = folderName;
        int idx = clean.IndexOf('_');
        if (idx > 0 && int.TryParse(clean[..idx], out _))
            clean = clean[(idx + 1)..];

        string key = clean.Trim().ToLowerInvariant().Replace("_", " ");

        if (key.StartsWith("custom ") && key.Length >= 13)
        {
            var hex = key[7..].Trim();
            if (TryParseHex(hex, out var c))
                return ($"Custom #{hex.ToUpperInvariant()}", c, DarkenColor(c, 0.72));
        }

        // Family-specific exact palettes
        if (familyName == "Bubbly Pastel")
        {
            return key switch
            {
                "sakura"   => ("Sakura Pink",    Rgb(0xFF, 0xB7, 0xD5), Rgb(0x7A, 0x1F, 0x4A)),
                "matcha"   => ("Matcha Mint",    Rgb(0xA7, 0xF3, 0xD0), Rgb(0x14, 0x53, 0x2D)),
                "sky"      => ("Sky Cloud",      Rgb(0xBA, 0xE6, 0xFD), Rgb(0x0C, 0x4A, 0x6E)),
                "lavender" => ("Lavender Dream", Rgb(0xDD, 0xD6, 0xFE), Rgb(0x4C, 0x1D, 0x95)),
                "peach"    => ("Peach Cream",    Rgb(0xFE, 0xD7, 0xAA), Rgb(0x7C, 0x2D, 0x12)),
                "lemon"    => ("Lemon Butter",   Rgb(0xFE, 0xF0, 0x8A), Rgb(0x6B, 0x44, 0x0E)),
                "nordic"   => ("Nordic Frost",   Rgb(0xCB, 0xD5, 0xE1), Rgb(0x2E, 0x34, 0x40)),
                "mocha"    => ("Mocha Latte",    Rgb(0xE6, 0xD2, 0xBC), Rgb(0x44, 0x2A, 0x1E)),
                _ => (TitleCase(key), Rgb(0xF9, 0xA8, 0xD4), Rgb(0x7A, 0x1F, 0x4A))
            };
        }

        return key switch
        {
            "default"       => ("Default Blue",  Rgb(0x38, 0xBD, 0xF8), Rgb(0x00, 0x78, 0xD4)),
            "classic"       => ("Classic Ring",  Rgb(0x60, 0xA5, 0xFA), Rgb(0x25, 0x63, 0xEB)),
            "purple"        => ("Purple",        Rgb(0x96, 0x73, 0xFF), Rgb(0x5B, 0x43, 0xE6)),
            "blue"          => ("Fluent Blue",   Rgb(0x38, 0xBD, 0xF8), Rgb(0x00, 0x78, 0xD4)),
            "amber"         => ("Amber",         Rgb(0xFC, 0xD3, 0x4D), Rgb(0xEA, 0x58, 0x0C)),
            "green"         => ("Emerald",       Rgb(0x34, 0xD3, 0x99), Rgb(0x05, 0x96, 0x69)),
            "emerald"       => ("Emerald",       Rgb(0x34, 0xD3, 0x99), Rgb(0x05, 0x96, 0x69)),
            "indigo"        => ("Indigo",        Rgb(0x81, 0x8C, 0xF8), Rgb(0x43, 0x38, 0xCA)),
            "red"           => ("Coral Red",     Rgb(0xFB, 0x71, 0x85), Rgb(0xDC, 0x26, 0x26)),
            "squid"         => ("Squid Rose",    Rgb(0xF4, 0x72, 0xB6), Rgb(0xDB, 0x27, 0x77)),
            "pink"          => ("Rose Pink",     Rgb(0xF4, 0x72, 0xB6), Rgb(0xDB, 0x27, 0x77)),
            "cyan"          => ("Arctic Cyan",   Rgb(0x67, 0xE8, 0xF9), Rgb(0x02, 0x84, 0xC7)),
            "candy"         => ("Candy",         Rgb(0xF4, 0x72, 0xB6), Rgb(0x38, 0xBD, 0xF8)),
            "sunset"        => ("Sunset",        Rgb(0xFB, 0x92, 0x3C), Rgb(0xE1, 0x1D, 0x48)),
            "dark purple"   => ("Dark Purple",   Rgb(0xC0, 0x84, 0xFC), Rgb(0x6D, 0x28, 0xD9)),
            "sakura"        => ("Sakura",        Rgb(0xFF, 0xB7, 0xD5), Rgb(0xF4, 0x3F, 0x5E)),
            "mint"          => ("Matcha Mint",   Rgb(0xA7, 0xF3, 0xD0), Rgb(0x10, 0xB9, 0x81)),
            "gold"          => ("Luxury Gold",   Rgb(0xFE, 0xF0, 0x8A), Rgb(0xCA, 0x8A, 0x04)),
            "aurora"        => ("Aurora",        Rgb(0x34, 0xD3, 0x99), Rgb(0x81, 0x8C, 0xF8)),
            "cyber"         => ("Cyber Neon",    Rgb(0x00, 0xF5, 0xD4), Rgb(0xF7, 0x25, 0x85)),
            "ocean"         => ("Deep Ocean",    Rgb(0x60, 0xA5, 0xFA), Rgb(0x1D, 0x4E, 0xD8)),
            "monochrome"    => ("Silver Mono",   Rgb(0xE2, 0xE8, 0xF0), Rgb(0x64, 0x74, 0x8B)),
            // Neon Cyber
            "cyber cyan"    => ("Cyber Cyan",    Rgb(0x00, 0xF5, 0xFF), Rgb(0x00, 0xA8, 0xFF)),
            "plasma purple" => ("Plasma Purple", Rgb(0xC0, 0x6C, 0xFF), Rgb(0x7B, 0x2C, 0xFF)),
            "hyper pink"    => ("Hyper Pink",    Rgb(0xFF, 0x4D, 0xA6), Rgb(0xFF, 0x00, 0x6E)),
            "matrix green"  => ("Matrix Green",  Rgb(0x39, 0xFF, 0x88), Rgb(0x00, 0xC8, 0x53)),
            "solar orange"  => ("Solar Orange",  Rgb(0xFF, 0xAA, 0x22), Rgb(0xFF, 0x4D, 0x00)),
            "crimson blade" => ("Crimson Blade", Rgb(0xFF, 0x4D, 0x6D), Rgb(0xE1, 0x06, 0x2C)),
            "electric gold" => ("Electric Gold", Rgb(0xFF, 0xEB, 0x3B), Rgb(0xFF, 0x98, 0x00)),
            "synthwave"     => ("Synthwave",     Rgb(0xFF, 0x2A, 0x85), Rgb(0x00, 0xF5, 0xFF)),
            // Glass Frosted
            "crystal blue"  => ("Crystal Blue",  Rgb(0x7D, 0xD3, 0xFC), Rgb(0x02, 0x84, 0xC7)),
            "amethyst"      => ("Amethyst",      Rgb(0xC4, 0xB5, 0xFD), Rgb(0x7C, 0x3A, 0xED)),
            "emerald glass" => ("Emerald Glass", Rgb(0x6E, 0xE7, 0xB7), Rgb(0x05, 0x96, 0x69)),
            "ruby"          => ("Ruby",          Rgb(0xFD, 0xA4, 0xAF), Rgb(0xE1, 0x1D, 0x48)),
            "topaz"         => ("Topaz",         Rgb(0xFD, 0xE0, 0x47), Rgb(0xEA, 0x58, 0x0C)),
            "rose quartz"   => ("Rose Quartz",   Rgb(0xF9, 0xA8, 0xD4), Rgb(0xDB, 0x27, 0x77)),
            "aqua"          => ("Aqua",          Rgb(0x67, 0xE8, 0xF9), Rgb(0x0D, 0x94, 0x88)),
            "prism"         => ("Prism",         Rgb(0xF4, 0x72, 0xB6), Rgb(0x38, 0xBD, 0xF8)),
            // Sharp Minimal
            "cobalt"        => ("Cobalt",        Rgb(0x60, 0xA5, 0xFA), Rgb(0x25, 0x63, 0xEB)),
            "violet"        => ("Violet",        Rgb(0xA7, 0x8B, 0xFA), Rgb(0x6D, 0x28, 0xD9)),
            "crimson"       => ("Crimson",       Rgb(0xFB, 0x71, 0x85), Rgb(0xE1, 0x1D, 0x48)),
            "rose"          => ("Rose",          Rgb(0xF4, 0x72, 0xB6), Rgb(0xDB, 0x27, 0x77)),
            "mono"          => ("Mono",          Rgb(0xE2, 0xE8, 0xF0), Rgb(0x64, 0x74, 0x8B)),
            _ => (TitleCase(key), Rgb(0x8B, 0x5C, 0xF6), Rgb(0x4F, 0x46, 0xE5))
        };
    }

    private static Color Rgb(byte r, byte g, byte b) => Color.FromRgb(r, g, b);

    private static bool TryParseHex(string hex, out Color color)
    {
        color = Colors.MediumPurple;
        hex = hex.TrimStart('#');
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

    private static Color DarkenColor(Color c, double factor) =>
        Color.FromRgb((byte)(c.R * factor), (byte)(c.G * factor), (byte)(c.B * factor));

    private static string TitleCase(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "Custom";
        return string.Join(' ', s.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => char.ToUpperInvariant(w[0]) + (w.Length > 1 ? w[1..] : "")));
    }
}
