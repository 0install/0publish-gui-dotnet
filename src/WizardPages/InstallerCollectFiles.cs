// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

using ZeroInstall.Archives.Builders;

namespace ZeroInstall.Publish.EtoForms;

partial class NewFeedWizard
{
    private readonly WizardPage _pageInstallerCollectFiles = new() {Title = "Collect files", ShowNext = false};
    private readonly TextBox _textBoxArchivePath = new() {PlaceholderText = "File path"};
    private readonly UriTextBox _textBoxUploadUrl = new() {PlaceholderText = "HTTP/FTP URL"};

    private void SetupInstallerCollectFiles()
    {
        var buttonCreateArchive = new Button {Text = "&Create archive >", Enabled = false};
        buttonCreateArchive.Click += delegate { CreateArchive(); };
        var buttonExistingArchive = new Button {Text = "Use &existing archive >"};
        buttonExistingArchive.Click += delegate { NextPage(_pageInstallerAltDownload); };

        void ToggleControls(object? sender, EventArgs e)
            => buttonCreateArchive.Enabled = _textBoxUploadUrl.Text.Length > 0 && _textBoxUploadUrl.IsValid && _textBoxArchivePath.Text.Length > 0;
        _textBoxArchivePath.TextChanged += ToggleControls;
        _textBoxUploadUrl.TextChanged += ToggleControls;

        _pageInstallerCollectFiles.Content = VerticalStack(12,
            Group("", VerticalStack(6,
                PageLabel("The wizard can create an archive containing the installation directory for you. Where do you want to place it?"),
                WithButton(_textBoxArchivePath, BrowseButton(SelectArchivePath)),
                PageLabel("Where will you upload this archive?"),
                _textBoxUploadUrl)),
            ButtonBar(Spacer, buttonCreateArchive),
            ButtonBar(Spacer, buttonExistingArchive));
    }

    private void SelectArchivePath()
    {
        using var dialog = new SaveFileDialog();
        foreach (string extension in ArchiveBuilder.SupportedMimeTypes.Select(Archive.GetFileExtension))
            dialog.Filters.Add(new FileFilter($"{extension} archive (*{extension})", extension));
        if (_textBoxArchivePath.Text.Length > 0) dialog.FileName = _textBoxArchivePath.Text;
        if (dialog.ShowDialog(this) == DialogResult.Ok)
            _textBoxArchivePath.Text = dialog.FileName;
    }

    private void CreateArchive()
    {
        try
        {
            using var handler = new EtoDialogTaskHandler(this);
            _installerCapture.CaptureSession!.CollectFiles(_textBoxArchivePath.Text, _textBoxUploadUrl.Uri!, handler);
        }
        #region Error handling
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            Log.Warn("Feed Wizard: Failed to collect files", ex);
            Msg.Inform(this, ex.GetMessageWithInner(), MsgSeverity.Warn);
            return;
        }
        #endregion

        NextPage(_pageEntryPoint);
    }
}
