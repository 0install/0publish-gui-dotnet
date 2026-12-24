// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

namespace ZeroInstall.Publish.EtoForms.Controls;

/// <summary>
/// Edits <see cref="EntryPoint"/> instances.
/// </summary>
public sealed class EntryPointEditor : SummaryEditor<EntryPoint>
{
    public EntryPointEditor()
    {
        Stack.Items.Insert(0, Bind(new LocalizableTextBox(multiline: false) {PlaceholderText = Resources.Names}, () => Target?.Names));
    }
}
