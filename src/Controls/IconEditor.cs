// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

namespace ZeroInstall.Publish.EtoForms.Controls;

/// <summary>
/// Edits <see cref="Icon"/> instances.
/// </summary>
public class IconEditor : NodeEditorBase<Icon>
{
    private readonly ComboBox _comboBoxMimeType = new() {DataStore = Icon.KnownMimeTypes};
    private readonly UriTextBox _textBoxHref = new() {PlaceholderText = "HTTP Address (required)", HttpOnly = true};
    private readonly ImageView _imagePreview = new() {Size = new(120, 120)};
    private readonly Label _labelStatus = new() {Wrap = WrapMode.Word};

    public IconEditor()
    {
        var buttonPreview = new Button {Text = "Preview"};
        buttonPreview.Click += async delegate { await PreviewAsync(); };

        Content = VerticalStack(6,
            new TableLayout
            {
                Spacing = new(8, 6),
                Rows =
                {
                    new TableRow(FieldLabel("MIME Type:"), new TableCell(Bind(_comboBoxMimeType, PropertyPointer.For(() => Target!.MimeType)), scaleWidth: true)),
                    new TableRow(FieldLabel("Icon URL:"), Bind(_textBoxHref, PropertyPointer.For(() => Target!.Href)))
                }
            },
            HorizontalStack(0, buttonPreview),
            new TableLayout
            {
                Spacing = new(6, 0),
                Rows = {new TableRow(new TableLayout(_imagePreview, null), new TableCell(_labelStatus, scaleWidth: true))}
            });
    }

    private async Task PreviewAsync()
    {
        if (!_textBoxHref.IsValid || _textBoxHref.Uri is not {} href) return;

        _imagePreview.Image = null;
        ShowStatusMessage(SystemColors.ControlText, Resources.DownloadingPeviewImage);

        try
        {
            byte[] data = await Task.Run(() => Download(href));
            if (IsDisposed) return; // A different node was selected during the download

            var image = new Bitmap(data);

            if (DetectMimeType(data) is not {} mimeType) ShowStatusMessage(Colors.Red, Resources.ImageFormatNotSupported);
            else if (string.IsNullOrEmpty(_comboBoxMimeType.Text)) SetMimeType(mimeType);
            else if (_comboBoxMimeType.Text != mimeType) ShowStatusMessage(Colors.Red, string.Format(Resources.WrongMimeType, mimeType));
            else ShowStatusMessage(Colors.Green, "OK");

            _imagePreview.Image = image;
        }
        catch (Exception ex)
        {
            if (!IsDisposed) ShowStatusMessage(Colors.Red, ex.Message);
        }
    }

    private void SetMimeType(string value)
    {
        SetValue(PropertyPointer.For(() => Target!.MimeType), value);
        _comboBoxMimeType.Text = value;
        ShowStatusMessage(Colors.Green, "OK");
    }

    private static byte[] Download(Uri url)
    {
        using var response = WebRequest.Create(url).GetResponse();
        using var stream = response.GetResponseStream();
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    /// <summary>
    /// Determines the MIME type of an image based on its file signature.
    /// </summary>
    /// <returns>The MIME type; <c>null</c> if the image format is not supported by Zero Install.</returns>
    private static string? DetectMimeType(byte[] data)
    {
        bool StartsWith(params byte[] signature) => data.Take(signature.Length).SequenceEqual(signature);

        if (StartsWith(0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A)) return Icon.MimeTypePng;
        if (StartsWith(0x00, 0x00, 0x01, 0x00)) return Icon.MimeTypeIco;
        return null;
    }

    private void ShowStatusMessage(Color color, string message)
    {
        _labelStatus.Text = message;
        _labelStatus.TextColor = color;
    }
}
