using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using Microsoft.Win32;

namespace FreeHeicViewer.Helpers;

/// <summary>
/// Registers .heic / .heif / .avif file associations when the app
/// is running outside an MSIX package (e.g. during development or
/// when installed via classic installer).
///
/// When installed from the Microsoft Store (MSIX), the Package.appxmanifest
/// handles file associations automatically – this class is a no-op in that case.
/// </summary>
public static class FileAssociationHelper
{
    private static readonly string[] Extensions =
    {
        ".heic", ".heif", ".heics", ".heifs", ".hif", ".avif"
    };

    private const string ProgIdPrefix = "FreeHeicViewer";
    private const string AppDescription = "Free HEIC Viewer";

    /// <summary>
    /// Idempotent: only registers once (sets a flag in HKCU).
    /// </summary>
    public static void EnsureFileAssociations()
    {
        // Skip if running inside an MSIX package
        if (IsPackaged()) return;

        // Check if we already registered
        try
        {
            using var flagKey = Registry.CurrentUser.OpenSubKey(
                @"Software\FreeHeicViewer", writable: false);
            if (flagKey?.GetValue("Registered") is string v && v == "1")
                return;
        }
        catch { /* ignore – first run */ }

        try
        {
            RegisterAll();
        }
        catch (SecurityException) { /* non-admin – can't write HKCU? rare */ }
        catch (UnauthorizedAccessException) { }
    }

    // ──────────────────────────────────────────────────────────────────
    //  Registration
    // ──────────────────────────────────────────────────────────────────

    private static void RegisterAll()
    {
        var exePath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(exePath)) return;

        foreach (var ext in Extensions)
        {
            var progId = $"{ProgIdPrefix}{ext.TrimStart('.').ToUpperInvariant()}";

            // HKCU\Software\Classes\.heic  →  FreeHeicViewerHEIC
            using var extKey = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ext}");
            extKey?.SetValue("", progId);

            // HKCU\Software\Classes\FreeHeicViewerHEIC
            using var progKey = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{progId}");
            progKey?.SetValue("", AppDescription);

            using var iconKey = progKey?.CreateSubKey("DefaultIcon");
            iconKey?.SetValue("", $"\"{exePath}\",0");

            using var shellKey = progKey?.CreateSubKey(@"shell\open\command");
            shellKey?.SetValue("", $"\"{exePath}\" \"%1\"");
        }

        // Flag so we don't re-register every launch
        using var flagKey = Registry.CurrentUser.CreateSubKey(@"Software\FreeHeicViewer");
        flagKey?.SetValue("Registered", "1");

        // Notify Windows shell of the change
        SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
    }

    // ──────────────────────────────────────────────────────────────────
    //  Default App Settings
    // ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Opens the Windows Settings page where the user can set this app
    /// as the default handler for HEIC/HEIF/AVIF files.
    ///   • Windows 11: ms-settings:defaultapps (per-extension page)
    ///   • Windows 10: ms-settings:defaultapps
    /// After clicking, the user just selects "Free HEIC Viewer" from the list.
    /// </summary>
    public static void OpenDefaultAppsSettings()
    {
        try
        {
            // First ensure we're registered so we show up in the list
            if (!IsPackaged())
            {
                try { RegisterAll(); } catch { /* best-effort */ }
            }

            // Open Windows Settings → Default Apps
            // On Win11 this lets users pick default per extension
            var psi = new ProcessStartInfo
            {
                FileName = "ms-settings:defaultapps",
                UseShellExecute = true
            };
            Process.Start(psi);
        }
        catch
        {
            // Fallback: open the classic "Open With" control panel
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "control.exe",
                    Arguments = "/name Microsoft.DefaultPrograms /page pageDefaultProgram",
                    UseShellExecute = true
                });
            }
            catch { /* nothing more we can do */ }
        }
    }

    // ──────────────────────────────────────────────────────────────────
    //  Helpers
    // ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Detect MSIX-packaged execution via the Windows API.
    /// </summary>
    private static bool IsPackaged()
    {
        try
        {
            int length = 0;
            int result = GetCurrentPackageFullName(ref length, null);
            // ERROR_INSUFFICIENT_BUFFER (122) = packaged
            // APPMODEL_ERROR_NO_PACKAGE (15700) = unpackaged
            return result != AppmodelErrorNoPackage;
        }
        catch
        {
            return false;
        }
    }

    private const int AppmodelErrorNoPackage = 15700;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = false)]
    private static extern int GetCurrentPackageFullName(
        ref int packageFullNameLength,
        [Out] char[]? packageFullName);

    [DllImport("shell32.dll", CharSet = CharSet.Auto, SetLastError = false)]
    private static extern void SHChangeNotify(
        int wEventId, int uFlags, IntPtr dwItem1, IntPtr dwItem2);
}
