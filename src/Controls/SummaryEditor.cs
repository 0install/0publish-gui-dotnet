// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

namespace ZeroInstall.Publish.EtoForms.Controls;

/// <summary>
/// A common base for <see cref="ISummaryContainer"/> editors.
/// </summary>
/// <typeparam name="T">The type of <see cref="ISummaryContainer"/> to edit.</typeparam>
public class SummaryEditor<T> : DescriptionEditor<T>
    where T : class, ISummaryContainer
{
    public SummaryEditor()
    {
        Stack.Items.Insert(0, Bind(new LocalizableTextBox(multiline: false) {PlaceholderText = Resources.Summary}, () => Target?.Summaries));
    }
}
