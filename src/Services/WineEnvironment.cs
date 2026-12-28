using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Detects Wine / Proton at runtime and applies lightweight compatibility guards
    /// (software rendering, WinRT/Shell guards, and WGL4 fallbacks for Windows-only Segoe MDL2 icons).
    /// On native Windows, all helpers are no-ops.
    /// </summary>
    public static class WineEnvironment
    {
        private static readonly bool DetectedWine = DetectWine();
        private static bool _forceWineMode;

        /// <summary>True when running under Wine or Proton (or forced via <c>--wine-mode</c>).</summary>
        public static bool IsWine => DetectedWine || _forceWineMode;

        private static readonly System.Windows.Media.FontFamily FallbackFont =
            new("Arial, Tahoma, Sans Serif");

        // Strictly WGL4 characters guaranteed to exist in Wine's built-in fonts, Liberation Sans,
        // DejaVu Sans, and macOS/Linux system fonts so WPF's TypefaceMap never hits FailFast.
        private static readonly Dictionary<char, string> Mdl2Fallbacks = new()
        {
            ['\uE189'] = "\u266B", // Audio / music note (♫)
            ['\uE1CD'] = "\u25A0", // App / tile icon (■)
            ['\uE70D'] = "\u25BC", // ChevronDown (▼)
            ['\uE70F'] = "\u2261", // Edit (≡)
            ['\uE710'] = "+",      // Add
            ['\uE713'] = "\u263C", // Settings (☼)
            ['\uE716'] = "\u25CF", // People / Roster (●)
            ['\uE72A'] = "\u2192", // Forward / Loop off (→)
            ['\uE73E'] = "\u221A", // CheckMark (√)
            ['\uE767'] = "\u266A", // Volume (♪)
            ['\uE768'] = "\u25BA", // Play (►)
            ['\uE769'] = "||",     // Pause
            ['\uE76B'] = "\u2039", // ChevronLeft (‹)
            ['\uE76C'] = "\u203A", // ChevronRight (›)
            ['\uE771'] = "\u25C6", // Brush / Palette (◆)
            ['\uE77B'] = "\u25CF", // Contact / Character (●)
            ['\uE787'] = "\u25A0", // Calendar / Events (■)
            ['\uE790'] = "\u25C6", // Color / Palette (◆)
            ['\uE7B8'] = "\u25A0", // Package (■)
            ['\uE809'] = "\u25B2", // Map / Stage (▲)
            ['\uE82D'] = "?",      // Book / Tutorial
            ['\uE892'] = "\u00AB", // Previous («)
            ['\uE893'] = "\u00BB", // Next (»)
            ['\uE895'] = "\u2194", // Sync / Loading (↔)
            ['\uE896'] = "\u2193", // Download (↓)
            ['\uE8A5'] = "\u2261", // Document / Logs (≡)
            ['\uE8B1'] = "\u2194", // Shuffle (↔)
            ['\uE8B5'] = "\u2191", // Import / Open (↑)
            ['\uE8B7'] = "\u25A0", // Folder / Manage (■)
            ['\uE8D6'] = "\u266B", // Music (♫)
            ['\uE8E5'] = "\u2191", // OpenFile (↑)
            ['\uE8ED'] = "1",      // RepeatOne
            ['\uE8EE'] = "\u221E", // RepeatAll (∞)
            ['\uE8F1'] = "\u2261", // News / Library (≡)
            ['\uE90F'] = "\u25C6", // Repair / Tools (◆)
            ['\uE91B'] = "\u25B2", // Stage / World (▲)
            ['\uE943'] = ">_",     // Code / Console
            ['\uE98F'] = "*",      // Credits / Star
            ['\uEB9F'] = "\u25A0", // Image / Art (■)
            ['\uEC32'] = "\u263C", // Dev / Wrench (☼)
        };

        private static bool DetectWine()
        {
            try
            {
                if (NativeLibrary.TryLoad("ntdll.dll", out var handle))
                {
                    if (NativeLibrary.TryGetExport(handle, "wine_get_version", out _))
                        return true;
                }
            }
            catch
            {
                // Ignore and fall back to env var check.
            }

            return !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WINEPREFIX"));
        }

        /// <summary>Allows testing Wine fallbacks on native Windows via <c>--wine-mode</c>.</summary>
        public static void EnableForcedWineMode() => _forceWineMode = true;

        /// <summary>
        /// Forces WPF software rendering when running under Wine/Proton (or when explicitly requested)
        /// to avoid DX9 / MoltenVK blank or flickering windows. Must be called before creating windows.
        /// </summary>
        public static void ConfigureWpfRendering(bool forceSoftware = false)
        {
            if (!IsWine && !forceSoftware)
                return;

            try
            {
                RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
                DebugLogger.Log($"[wine] software render enabled wine={(IsWine ? 1 : 0)} forced={(forceSoftware ? 1 : 0)}");
            }
            catch (Exception ex)
            {
                DebugLogger.Error("ConfigureWpfRendering failed", ex);
            }
        }

        /// <summary>
        /// Returns <paramref name="mdl2Glyph"/> unchanged on native Windows, or a Wine-safe WGL4 fallback on Wine.
        /// </summary>
        public static string Icon(string mdl2Glyph)
        {
            if (!IsWine || string.IsNullOrEmpty(mdl2Glyph))
                return mdl2Glyph;
            return ReplacePrivateUseChars(mdl2Glyph);
        }

        /// <summary>
        /// Walks the logical tree of a Window or UserControl right after <c>InitializeComponent()</c>
        /// (before <c>Show()</c> / <c>MeasureOverride</c>) and replaces Windows-only icon fonts and PUA glyphs
        /// so WPF does not call <c>Environment.FailFast</c> in <c>TypefaceMap.MapUnresolvedCharacters</c>.
        /// </summary>
        public static void ApplyWineIconFallbacks(DependencyObject? root)
        {
            if (!IsWine || root == null)
                return;

            var visited = new HashSet<object>();
            Walk(root, visited);
        }

        private static void Walk(DependencyObject obj, HashSet<object> visited)
        {
            if (!visited.Add(obj))
                return;

            if (obj is TextBlock tb)
            {
                if (IsWindowsOnlyIconFont(tb.FontFamily) || ContainsPrivateUseChar(tb.Text))
                {
                    tb.FontFamily = FallbackFont;
                    if (!string.IsNullOrEmpty(tb.Text))
                        tb.Text = ReplacePrivateUseChars(tb.Text);
                }
            }
            else if (obj is System.Windows.Controls.Control ctrl)
            {
                var isIconFont = IsWindowsOnlyIconFont(ctrl.FontFamily);
                if (ctrl is ContentControl cc && cc.Content is string s && (isIconFont || ContainsPrivateUseChar(s)))
                {
                    ctrl.FontFamily = FallbackFont;
                    cc.Content = ReplacePrivateUseChars(s);
                }
                else if (isIconFont)
                {
                    ctrl.FontFamily = FallbackFont;
                }
            }

            foreach (var child in LogicalTreeHelper.GetChildren(obj))
            {
                if (child is DependencyObject dep)
                    Walk(dep, visited);
            }
        }

        private static bool IsWindowsOnlyIconFont(System.Windows.Media.FontFamily? family)
        {
            var src = family?.Source;
            if (string.IsNullOrWhiteSpace(src))
                return false;
            return src.Contains("Segoe MDL2", StringComparison.OrdinalIgnoreCase)
                || src.Contains("Segoe Fluent", StringComparison.OrdinalIgnoreCase)
                || src.Contains("Segoe UI Symbol", StringComparison.OrdinalIgnoreCase)
                || src.Contains("Segoe UI Emoji", StringComparison.OrdinalIgnoreCase);
        }

        private static bool ContainsPrivateUseChar(string? text)
        {
            if (string.IsNullOrEmpty(text))
                return false;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (c >= '\uE000' && c <= '\uF8FF')
                    return true;
            }
            return false;
        }

        public static string ReplacePrivateUseChars(string text)
        {
            if (!ContainsPrivateUseChar(text))
                return text;

            var sb = new StringBuilder(text.Length);
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (c >= '\uE000' && c <= '\uF8FF')
                {
                    if (Mdl2Fallbacks.TryGetValue(c, out var mapped))
                        sb.Append(mapped);
                    else
                        sb.Append('\u2022'); // bullet fallback (WGL4)
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }
    }
}
