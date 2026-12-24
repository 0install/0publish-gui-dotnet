// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

namespace ZeroInstall.Publish.EtoForms;

/// <summary>
/// Provides extension methods for <see cref="FileDialog"/>s.
/// </summary>
internal static class FileDialogExtensions
{
    /// <summary>
    /// Adds filters to a file dialog.
    /// </summary>
    /// <param name="dialog">The file dialog.</param>
    /// <param name="filter">Alternating names and patterns separated by pipes, e.g., <c>XML files|*.xml|All files|*</c>.</param>
    public static void AddFilters(this FileDialog dialog, string filter)
    {
        string[] parts = filter.Split('|');
        for (int i = 0; i + 1 < parts.Length; i += 2)
        {
            string extension = parts[i + 1].TrimStart('*');
            dialog.Filters.Add(new FileFilter(parts[i], extension.Length == 0 ? ".*" : extension));
        }
    }
}
