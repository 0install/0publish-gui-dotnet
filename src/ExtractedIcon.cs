// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

using ImageFormat = System.Drawing.Imaging.ImageFormat;
using IIconContainer = ZeroInstall.Publish.EntryPoints.IIconContainer;

namespace ZeroInstall.Publish.EtoForms;

/// <summary>
/// An icon extracted from an executable file.
/// </summary>
/// <param name="ico">The icon as an ICO file.</param>
/// <param name="png">The icon as a PNG file.</param>
/// <remarks>This is the only place that uses the Windows-only <see cref="System.Drawing"/>.</remarks>
internal sealed class ExtractedIcon(byte[] ico, byte[] png)
{
    /// <summary>
    /// The icon as an ICO file.
    /// </summary>
    public byte[] Ico => ico;

    /// <summary>
    /// The icon as a PNG file.
    /// </summary>
    public byte[] Png => png;

    /// <summary>
    /// Extracts the icon from a file.
    /// </summary>
    /// <exception cref="IOException">The icon could not be extracted.</exception>
    public static ExtractedIcon From(IIconContainer iconContainer)
    {
        using var icon = iconContainer.ExtractIcon();

        using var icoStream = new MemoryStream();
        icon.Save(icoStream);

        using var bitmap = icon.ToBitmap();
        using var pngStream = new MemoryStream();
        bitmap.Save(pngStream, ImageFormat.Png);

        return new(icoStream.ToArray(), pngStream.ToArray());
    }
}
