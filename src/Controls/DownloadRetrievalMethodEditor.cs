// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

using System.Globalization;

namespace ZeroInstall.Publish.EtoForms.Controls;

/// <summary>
/// A common base for <see cref="DownloadRetrievalMethod"/> editors.
/// </summary>
/// <typeparam name="T">The type of <see cref="DownloadRetrievalMethod"/> to edit.</typeparam>
public abstract class DownloadRetrievalMethodEditor<T> : RetrievalMethodEditor<T>
    where T : DownloadRetrievalMethod
{
    protected DownloadRetrievalMethodEditor()
    {
        var textBoxHref = new UriTextBox {PlaceholderText = Resources.RequiredUrl, AllowRelative = true};
        textBoxHref.TextChanged += delegate { ShowUpdateHint(Resources.ManifestDigestChanged); };
        AddField(Resources.SourceUrl + ":", Bind(textBoxHref, PropertyPointer.For(() => Target!.Href)));

        var textBoxSize = new TextBox {PlaceholderText = Resources.RequiredBytes};
        AddField(Resources.FileSize + ":", Bind(textBoxSize,
            PropertyPointer.For(
                getValue: () => Target!.Size.ToString(CultureInfo.InvariantCulture),
                setValue: value => Target!.Size = string.IsNullOrEmpty(value) ? default : long.Parse(value))));
    }

    /// <summary>
    /// Creates a text box for a value that influences the manifest digest.
    /// </summary>
    /// <param name="placeholderText">A text to be displayed when the text box is empty.</param>
    protected TextBox BuildDigestTextBox(string placeholderText)
    {
        var textBox = new TextBox {PlaceholderText = placeholderText};
        textBox.TextChanged += delegate { ShowUpdateHint(Resources.ManifestDigestChanged); };
        return textBox;
    }

    /// <inheritdoc/>
    protected override void UpdateHint()
    {
        if (Target!.Size == 0) ShowUpdateHint(Resources.SizeMissing);
        else base.UpdateHint();
    }
}
