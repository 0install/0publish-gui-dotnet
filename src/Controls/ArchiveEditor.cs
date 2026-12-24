// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

namespace ZeroInstall.Publish.EtoForms.Controls;

/// <summary>
/// Edits <see cref="Archive"/> instances.
/// </summary>
public class ArchiveEditor : DownloadRetrievalMethodEditor<Archive>
{
    public ArchiveEditor()
    {
        AddField("MIME Type:", Bind(new ComboBox {DataStore = Archive.KnownMimeTypes}, PropertyPointer.For(() => Target!.MimeType)));
        AddField("Extract:", Bind(BuildDigestTextBox("the directory to extract from"), PropertyPointer.For(() => Target!.Extract)));
        AddField("Destination:", Bind(BuildDigestTextBox("the directory to extract to"), PropertyPointer.For(() => Target!.Destination)));
    }
}
