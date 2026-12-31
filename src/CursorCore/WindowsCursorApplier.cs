using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace CursorCore;

public static class WindowsCursorApplier
{
    private const uint SPI_SETCURSORS = 0x0057;
    private const uint SPI_GETCURSORSIZE = 0x2028;
    private const uint SPI_SETCURSORSIZE = 0x2029;
    private const uint SPIF_UPDATEINIFILE = 0x01;
    private const uint SPIF_SENDCHANGE = 0x02;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, out uint pvParam, uint fWinIni);

    private static readonly string ActiveStoreRoot = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ModernCursorStudio",
        "Installed");

    public static string GetCurrentActiveSchemeName()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", writable: false);
        var val = key?.GetValue("") as string;
        return string.IsNullOrWhiteSpace(val) ? "Windows Default" : val;
    }

    public static int GetCursorBaseSize()
    {
        // Prefer live OS cursor size via SPI_GETCURSORSIZE (0x2028), fallback to Registry
        if (SystemParametersInfo(SPI_GETCURSORSIZE, 0, out uint liveSize, 0) && liveSize >= 32 && liveSize <= 256)
            return (int)liveSize;

        using var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", writable: false);
        if (key?.GetValue("CursorBaseSize") is int sz && sz >= 32 && sz <= 256)
            return sz;
        return 32;
    }

    public static void SetCursorBaseSize(int sizePx)
    {
        sizePx = Math.Clamp(sizePx, 32, 256);

        // 1. Update HKCU\Control Panel\Cursors\CursorBaseSize
        using (var cursorsKey = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors"))
        {
            cursorsKey.SetValue("CursorBaseSize", sizePx, RegistryValueKind.DWord);
        }

        // 2. Keep Windows 10/11 Accessibility Settings slider in sync (step 1 = 32px, 2 = 48px, 3 = 64px, ...)
        int accessStep = Math.Max(1, 1 + (sizePx - 32) / 16);
        using (var accessKey = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Accessibility"))
        {
            accessKey.SetValue("CursorSize", accessStep, RegistryValueKind.DWord);
        }

        // 3. Apply live size via Win32 SPI_SETCURSORSIZE (0x2029) and reload system cursors!
        SystemParametersInfo(SPI_SETCURSORSIZE, 0, (IntPtr)sizePx, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
        RefreshSystemCursors();
    }

    /// <summary>
    /// Copies the pack's cursors to a permanent per-user folder under %LOCALAPPDATA%,
    /// writes HKCU\Control Panel\Cursors and Schemes, and immediately reloads system cursors.
    /// </summary>
    public static string ApplyPack(CursorPack pack, bool useAltPrecision = false, int? cursorBaseSize = null)
    {
        int targetSize = cursorBaseSize ?? GetCursorBaseSize();
        string safeFolder = SanitizeFolderName(pack.SchemeName);
        string destDir = Path.Combine(ActiveStoreRoot, safeFolder);
        Directory.CreateDirectory(destDir);

        var appliedPaths = new Dictionary<CursorRole, string>();
        foreach (var meta in CursorPackCatalog.AllRoles)
        {
            string src = pack.GetFileForRole(meta.Role, useAltPrecision);
            if (string.IsNullOrEmpty(src) || !File.Exists(src))
                continue;

            string ext = meta.IsAnimated ? ".ani" : ".cur";
            string dst = Path.Combine(destDir, meta.FileStem + ext);
            File.Copy(src, dst, overwrite: true);
            appliedPaths[meta.Role] = dst;
        }

        // Write HKCU\Control Panel\Cursors
        using (var cursorsKey = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors"))
        {
            cursorsKey.SetValue("", pack.SchemeName, RegistryValueKind.String);
            cursorsKey.SetValue("Scheme Source", 1, RegistryValueKind.DWord);

            foreach (var meta in CursorPackCatalog.AllRoles)
            {
                if (appliedPaths.TryGetValue(meta.Role, out var dst))
                {
                    cursorsKey.SetValue(meta.RegistryKey, dst, RegistryValueKind.ExpandString);
                }
            }
        }

        // Register in HKCU\Control Panel\Cursors\Schemes so it also appears in Windows Mouse Properties
        var schemeOrder = new[]
        {
            CursorRole.Pointer, CursorRole.Help, CursorRole.Working, CursorRole.Busy,
            CursorRole.Precision, CursorRole.Beam, CursorRole.Handwriting, CursorRole.Unavailable,
            CursorRole.Vert, CursorRole.Horz, CursorRole.Dgn1, CursorRole.Dgn2,
            CursorRole.Move, CursorRole.Alternate, CursorRole.Link, CursorRole.Person, CursorRole.Pin
        };
        string schemeCsv = string.Join(",", schemeOrder.Select(r => appliedPaths.TryGetValue(r, out var p) ? p : ""));
        using (var schemesKey = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors\Schemes"))
        {
            schemesKey.SetValue(pack.SchemeName, schemeCsv, RegistryValueKind.ExpandString);
        }

        RefreshSystemCursors();
        // Re-apply desired cursor scale via SPI_SETCURSORSIZE (0x2029) so Windows renders at the selected size (32/48/64px)
        SetCursorBaseSize(targetSize);
        return destDir;
    }

    /// <summary>
    /// Resets Windows cursors cleanly back to built-in Windows Aero Default.
    /// </summary>
    public static void ResetToWindowsDefault()
    {
        var defaultMap = new Dictionary<string, string>
        {
            ["Arrow"]       = @"%SystemRoot%\cursors\aero_arrow.cur",
            ["Help"]        = @"%SystemRoot%\cursors\aero_helpsel.cur",
            ["AppStarting"] = @"%SystemRoot%\cursors\aero_working.ani",
            ["Wait"]        = @"%SystemRoot%\cursors\aero_busy.ani",
            ["Crosshair"]   = "",
            ["IBeam"]       = "",
            ["NWPen"]       = @"%SystemRoot%\cursors\aero_pen.cur",
            ["No"]          = @"%SystemRoot%\cursors\aero_unavail.cur",
            ["SizeNS"]      = @"%SystemRoot%\cursors\aero_ns.cur",
            ["SizeWE"]      = @"%SystemRoot%\cursors\aero_ew.cur",
            ["SizeNWSE"]    = @"%SystemRoot%\cursors\aero_nwse.cur",
            ["SizeNESW"]    = @"%SystemRoot%\cursors\aero_nesw.cur",
            ["SizeAll"]     = @"%SystemRoot%\cursors\aero_move.cur",
            ["UpArrow"]     = @"%SystemRoot%\cursors\aero_up.cur",
            ["Hand"]        = @"%SystemRoot%\cursors\aero_link.cur",
            ["Person"]      = @"%SystemRoot%\cursors\aero_person.cur",
            ["Pin"]         = @"%SystemRoot%\cursors\aero_pin.cur",
        };

        using (var cursorsKey = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors"))
        {
            cursorsKey.SetValue("", "Windows Default", RegistryValueKind.String);
            cursorsKey.SetValue("Scheme Source", 2, RegistryValueKind.DWord);
            cursorsKey.SetValue("CursorBaseSize", 32, RegistryValueKind.DWord);
            foreach (var (regKey, path) in defaultMap)
            {
                cursorsKey.SetValue(regKey, path, RegistryValueKind.ExpandString);
            }
        }

        using (var accessKey = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Accessibility"))
        {
            accessKey.SetValue("CursorSize", 1, RegistryValueKind.DWord);
        }

        SystemParametersInfo(SPI_SETCURSORSIZE, 0, (IntPtr)32, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
        RefreshSystemCursors();
    }

    public static void RefreshSystemCursors()
    {
        SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
    }

    private static string SanitizeFolderName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return new string(name.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray()).Trim();
    }
}
