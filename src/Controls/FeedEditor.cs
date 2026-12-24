// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

namespace ZeroInstall.Publish.EtoForms.Controls;

/// <summary>
/// Edits <see cref="Feed"/> instances.
/// </summary>
public class FeedEditor : NodeEditorBase<Feed>
{
    public FeedEditor()
    {
        var textBoxName = new TextBox {PlaceholderText = "the application's name (required)"};
        var textBoxUri = new UriTextBox {PlaceholderText = "HTTP URI where the feed will be uploaded (required, unless local-only)", HttpOnly = true};
        var textBoxSummary = new LocalizableTextBox(multiline: false) {PlaceholderText = "Summary (required)"};
        var textBoxHomepage = new UriTextBox {PlaceholderText = "website with information about the application"};
        var checkBoxNeedsTerminal = new CheckBox {Text = "Needs a terminal (command-line application)"};
        var comboBoxMinimumZeroInstallVersion = new ComboBox
        {
            Width = 84,
            DataStore = ["", "0.18", "0.20", "0.21", "0.24", "0.28", "0.48", "0.54", "1.0", "1.1", "1.2", "1.10", "1.12", "1.13", "1.15", "2.0", "2.1"]
        };

        Content = VerticalStack(6,
            new TableLayout
            {
                Spacing = new(8, 6),
                Rows =
                {
                    new TableRow(FieldLabel("Name:"), new TableCell(Bind(textBoxName, PropertyPointer.For(() => Target!.Name)), scaleWidth: true)),
                    new TableRow(FieldLabel("Uri:"), Bind(textBoxUri, PropertyPointer.For(() => (Uri)Target!.Uri, value => Target!.Uri = (value == null) ? null : new FeedUri(value)))),
                    new TableRow(FieldLabel(Resources.Summary + ":"), Bind(textBoxSummary, () => Target?.Summaries)),
                    new TableRow(new Label {Text = Resources.Description + ":"}, Bind(new LocalizableTextBox(), () => Target?.Descriptions)),
                    new TableRow(FieldLabel("Homepage:"), Bind(textBoxHomepage, PropertyPointer.For(() => Target!.Homepage)))
                }
            },
            Bind(checkBoxNeedsTerminal, PropertyPointer.For(() => Target!.NeedsTerminal)),
            HorizontalStack(8,
                FieldLabel("Minimum Zero Install version:"),
                Bind(comboBoxMinimumZeroInstallVersion, PropertyPointer.For(() => Target!.MinInjectorVersionString))));
    }
}
