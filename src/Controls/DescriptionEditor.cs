// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

namespace ZeroInstall.Publish.EtoForms.Controls;

/// <summary>
/// A common base for <see cref="IDescriptionContainer"/> editors.
/// </summary>
/// <typeparam name="T">The type of <see cref="IDescriptionContainer"/> to edit.</typeparam>
public class DescriptionEditor<T> : NodeEditorBase<T>
    where T : class, IDescriptionContainer
{
    /// <summary>
    /// The controls making up the editor, from top to bottom.
    /// </summary>
    protected readonly StackLayout Stack;

    public DescriptionEditor()
    {
        Content = Stack = VerticalStack(6,
            new Label {Text = Resources.Description + ":"},
            Bind(new LocalizableTextBox(), () => Target?.Descriptions),
            new StackLayoutItem(Bind(new PropertyEditorNodeEditor<T>(), () => Target), expand: true));
    }
}
