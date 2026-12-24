// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

namespace ZeroInstall.Publish.EtoForms.Controls;

/// <summary>
/// Edits <see cref="SingleFile"/> instances.
/// </summary>
public class SingleFileEditor : DownloadRetrievalMethodEditor<SingleFile>
{
    public SingleFileEditor()
    {
        AddField("Destination:", Bind(BuildDigestTextBox("the local file name to use (required)"), PropertyPointer.For(() => Target!.Destination)));
        AddField("", Bind(new CheckBox {Text = "Executable"}, PropertyPointer.For(() => Target!.Executable)));
    }
}
