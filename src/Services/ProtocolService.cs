using Microsoft.Win32;
using System;
using System.Diagnostics;

namespace SSF2ModManager.Services
{
    public sealed class ProtocolInstallRequest
    {
        public string ArchiveUrl { get; init; } = string.Empty;
        /// <summary>GameBanana ItemType / ModelName (e.g. Mod, Sound, Tool). Not the submission category.</summary>
        public string ModType { get; init; } = string.Empty;
        public int? ModId { get; init; }
        public string RawUrl { get; init; } = string.Empty;
    }

    public static class ProtocolService
    {
        public const string Scheme = "ssf2mm";
        public const string CrusadeScheme = "cmcmm";

        /// <summary>A GameBanana 1-click argument. It is not an install for the old manager window.</summary>
        public static bool IsOneClickLaunch(string? arg) =>
            !string.IsNullOrWhiteSpace(arg)
            && (arg.Trim().StartsWith(Scheme + ":", StringComparison.OrdinalIgnoreCase)
                || arg.Trim().StartsWith(CrusadeScheme + ":", StringComparison.OrdinalIgnoreCase));

        public static bool TryParseOpenRoute(string? url, out string route)
        {
            route = string.Empty;
            if (string.IsNullOrWhiteSpace(url))
                return false;
            var trimmed = url.Trim();
            if (!trimmed.StartsWith(Scheme + ":", StringComparison.OrdinalIgnoreCase))
                return false;
            var payload = trimmed[(Scheme.Length + 1)..].TrimStart('/');
            if (!payload.StartsWith("open/", StringComparison.OrdinalIgnoreCase))
                return false;
            route = payload["open/".Length..].Trim('/').ToLowerInvariant();
            return route.Length > 0;
        }

        public static bool TryParse(string? url, out ProtocolInstallRequest request)
        {
            request = new ProtocolInstallRequest();
            if (string.IsNullOrWhiteSpace(url)) return false;

            var trimmed = url.Trim();

            // Plain Drive / MediaFire / Dropbox / archive.org / direct zip-swf paste (Download Mods search).
            if (HostUrlResolver.IsPasteDownloadUrl(trimmed))
            {
                request = new ProtocolInstallRequest
                {
                    RawUrl = trimmed,
                    ArchiveUrl = trimmed,
                    ModType = HostUrlResolver.HostName(trimmed),
                    ModId = null
                };
                return true;
            }

            var activeScheme = trimmed.StartsWith(Scheme + ":", StringComparison.OrdinalIgnoreCase)
                ? Scheme
                : trimmed.StartsWith(CrusadeScheme + ":", StringComparison.OrdinalIgnoreCase)
                    ? CrusadeScheme
                    : null;
            if (activeScheme == null) return false;

            // ssf2mm:https://...  or  cmcmm:https://...  or  ssf2mm://https//...  (GameBanana 1-click variants)
            var payload = trimmed[(activeScheme.Length + 1)..].TrimStart('/');
            payload = GameBananaUrlHelper.NormalizeSchemeTypos(payload);

            var parts = payload.Split(',');
            if (parts.Length == 0) return false;

            var archive = GameBananaUrlHelper.NormalizeSchemeTypos(parts[0].Trim());
            if (!archive.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                && !archive.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return false;

            int? modId = null;
            if (parts.Length >= 3 && int.TryParse(parts[2].Trim(), out var id))
                modId = id;

            request = new ProtocolInstallRequest
            {
                RawUrl = trimmed,
                ArchiveUrl = archive,
                ModType = parts.Length >= 2 ? parts[1].Trim() : string.Empty,
                ModId = modId
            };
            return true;
        }

        public static string GetExePath() =>
            Process.GetCurrentProcess().MainModule?.FileName ?? string.Empty;

        /// <summary>HKCU key holding the tester build that owns the ssf2mm:// handler.</summary>
        private const string OwnerKeyPath = @"Software\SSF2ModManager";
        private const string TesterOwnerValue = "TesterProtocolOwner";

        /// <summary>
        /// Points ssf2mm:// at this exe. A tester build always takes the handler and records itself as owner.
        /// A normal build leaves the handler alone while that tester exe still exists, unless <paramref name="force"/>.
        /// </summary>
        public static void Register(bool force = false)
        {
            var exePath = GetExePath();
            if (string.IsNullOrEmpty(exePath)) return;

            if (AppPaths.IsTesterBuild)
            {
                SetTesterOwner(exePath);
            }
            else if (!force && TesterOwnsHandler(exePath, out var owner))
            {
                DebugLogger.Log("[protocol] skipped register; tester build owns ssf2mm:// at " + owner);
                return;
            }

            using var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{Scheme}");
            if (key == null) return;
            key.SetValue("", "URL:SSF2 Mod Manager Protocol");
            key.SetValue("URL Protocol", "");
            using var defaultIcon = key.CreateSubKey("DefaultIcon");
            defaultIcon?.SetValue("", exePath + ",1");
            using var command = key.CreateSubKey(@"shell\open\command");
            command?.SetValue("", $"\"{exePath}\" \"%1\"");
        }

        public static void Unregister()
        {
            try { Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\{Scheme}", false); }
            catch { }
            if (AppPaths.IsTesterBuild)
                ClearTesterOwner();
        }

        /// <summary>
        /// True when a different tester build that still exists on disk owns the handler.
        /// A stale owner (exe deleted) is cleared so the normal build can take the handler back.
        /// </summary>
        public static bool TesterOwnsHandler(string exePath, out string? owner)
        {
            owner = null;
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(OwnerKeyPath);
                owner = key?.GetValue(TesterOwnerValue) as string;
            }
            catch
            {
                return false;
            }
            if (string.IsNullOrWhiteSpace(owner))
                return false;
            if (string.Equals(owner, exePath, StringComparison.OrdinalIgnoreCase))
                return false;
            if (!System.IO.File.Exists(owner))
            {
                ClearTesterOwner();
                return false;
            }
            return true;
        }

        private static void SetTesterOwner(string exePath)
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(OwnerKeyPath);
                key?.SetValue(TesterOwnerValue, exePath);
            }
            catch { }
        }

        private static void ClearTesterOwner()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(OwnerKeyPath, writable: true);
                key?.DeleteValue(TesterOwnerValue, throwOnMissingValue: false);
            }
            catch { }
        }

        public static bool IsRegistered()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{Scheme}\shell\open\command");
                if (key?.GetValue("") is not string command) return false;
                var exe = GetExePath();
                return !string.IsNullOrEmpty(exe) && command.Contains(exe, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        public static string GetRegistrationStatus()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{Scheme}\shell\open\command");
                var command = key?.GetValue("") as string;
                if (string.IsNullOrWhiteSpace(command))
                    return "Not registered";

                var exe = GetExePath();
                var ok = !string.IsNullOrEmpty(exe) && command.Contains(exe, StringComparison.OrdinalIgnoreCase);
                return ok
                    ? $"Registered (points to current executable)\n{command}"
                    : $"Registered (different executable)\n{command}";
            }
            catch (Exception ex)
            {
                return $"Registration check failed: {ex.Message}";
            }
        }

        /// <summary>
        /// Builds a test URL for manual verification. Does not perform an install.
        /// </summary>
        public static string BuildTestUrl(string archiveUrl, string modType = "Mod", int modId = 0) =>
            modId > 0
                ? $"{Scheme}:{archiveUrl},{modType},{modId}"
                : $"{Scheme}:{archiveUrl},{modType}";
    }
}
