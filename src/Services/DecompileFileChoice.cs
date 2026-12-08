using System.IO;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Convert to FLA file picked from a dialog. See Dev Wiki convert-stage-fla.
    /// </summary>
    public static class DecompileFileChoice
    {
        public static bool TryFromPath(string? path, out string fullPath, out string label)
        {
            fullPath = "";
            label = "";
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return false;
            var ext = Path.GetExtension(path);
            if (!ext.Equals(".swf", StringComparison.OrdinalIgnoreCase)
                && !ext.Equals(".ssf", StringComparison.OrdinalIgnoreCase))
                return false;
            fullPath = Path.GetFullPath(path);
            label = Path.GetFileName(fullPath);
            return label.Length > 0;
        }
    }
}
