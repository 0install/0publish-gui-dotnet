// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

using System.ComponentModel;
using IIconContainer = ZeroInstall.Publish.EntryPoints.IIconContainer;

namespace ZeroInstall.Publish.EtoForms;

partial class NewFeedWizard
{
    private readonly WizardPage _pageIcon = new() {Title = "Icon"};
    private readonly ImageView _imageIcon = new() {Size = new(64, 64)};
    private readonly Button _buttonSaveIco = new() {Text = "Extract as &ICO file"};
    private readonly Button _buttonSavePng = new() {Text = "Extract as &PNG file"};
    private readonly UriTextBox _textBoxHrefIco = new() {PlaceholderText = "HTTP Address", HttpOnly = true};
    private readonly UriTextBox _textBoxHrefPng = new() {PlaceholderText = "HTTP Address", HttpOnly = true};

    private ExtractedIcon? _icon;

    private void SetupIcon()
    {
        _buttonSaveIco.Click += delegate { SaveIcon(_icon!.Ico, Resources.IcoFiles, ".ico"); };
        _buttonSavePng.Click += delegate { SaveIcon(_icon!.Png, Resources.PngFiles, ".png"); };

        _pageIcon.Content = VerticalStack(12,
            PageLabel("Icons need to be extracted from the application and uploaded separately as both an ICO and a PNG."),
            new TableLayout
            {
                Spacing = new(12, 0),
                Rows =
                {
                    new TableRow(
                        new TableLayout(_imageIcon, null),
                        new TableCell(VerticalStack(8,
                            HorizontalStack(6, FieldLabel("1."), _buttonSaveIco),
                            new Label {Text = "2.   Where will you upload it?"},
                            _textBoxHrefIco,
                            HorizontalStack(6, FieldLabel("3."), _buttonSavePng),
                            new Label {Text = "4.   Where will you upload it?"},
                            _textBoxHrefPng), scaleWidth: true))
                }
            });
        _pageIcon.Initialize += OnIconInitialize;
        _pageIcon.Commit += OnIconCommit;
    }

    private void OnIconInitialize(object? sender, EventArgs e)
    {
        _icon = null;
        if (_feedBuilder.MainCandidate is IIconContainer iconContainer)
        {
            try
            {
                _icon = ExtractedIcon.From(iconContainer);
            }
            #region Error handling
            catch (IOException ex)
            {
                Log.Warn("Feed Wizard: Failed to extract icon", ex);
                Msg.Inform(this, ex.GetMessageWithInner(), MsgSeverity.Warn);
            }
            #endregion
        }

        _imageIcon.Image = _icon == null ? null : new Bitmap(_icon.Png);
        _buttonSaveIco.Enabled = _buttonSavePng.Enabled = _icon != null;
    }

    private void SaveIcon(byte[] data, string filterName, string extension)
    {
        using var dialog = new SaveFileDialog {Filters = {new(filterName, extension), new(Resources.AllFiles, ".*")}};
        if (dialog.ShowDialog(this) != DialogResult.Ok) return;

        try
        {
            File.WriteAllBytes(dialog.FileName, data);
        }
        #region Error handling
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn("Feed Wizard: Failed to save icon", ex);
            Msg.Inform(this, ex.GetMessageWithInner(), MsgSeverity.Warn);
        }
        #endregion
    }

    private void OnIconCommit(object? sender, CancelEventArgs e)
    {
        _feedBuilder.Icons.Clear();
        try
        {
            if (_textBoxHrefIco.Uri != null) _feedBuilder.Icons.Add(new Model.Icon {Href = _textBoxHrefIco.Uri, MimeType = Model.Icon.MimeTypeIco});
            if (_textBoxHrefPng.Uri != null) _feedBuilder.Icons.Add(new Model.Icon {Href = _textBoxHrefPng.Uri, MimeType = Model.Icon.MimeTypePng});
        }
        #region Error handling
        catch (UriFormatException ex)
        {
            e.Cancel = true;
            Log.Warn(ex);
            Msg.Inform(this, ex.Message, MsgSeverity.Warn);
            return;
        }
        #endregion

        if (_feedBuilder.Icons.Count != 2)
        {
            if (!Msg.YesNo(this, Resources.AskSkipIcon, MsgSeverity.Info))
                e.Cancel = true;
        }
    }
}
