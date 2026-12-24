// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

using System.ComponentModel;

namespace ZeroInstall.Publish.EtoForms;

partial class NewFeedWizard
{
    private readonly WizardPage _pageInstallerCaptureDiff = new() {Title = "Installer Capture"};
    private readonly TextBox _textBoxInstallationDir = new() {PlaceholderText = "Directory path; leave empty to auto-detect"};

    private void SetupInstallerCaptureDiff()
    {
        _pageInstallerCaptureDiff.Content = VerticalStack(12,
            PageLabel("Make sure the installer has finished installing the application. When you are ready, continue to capture a second snapshot."),
            Group("Where did you install the application?", WithButton(_textBoxInstallationDir, BrowseButton(SelectInstallationDir))));
        _pageInstallerCaptureDiff.Commit += OnInstallerCaptureDiffCommit;
    }

    private void SelectInstallationDir()
    {
        using var dialog = new SelectFolderDialog();
        if (_textBoxInstallationDir.Text.Length > 0) dialog.Directory = _textBoxInstallationDir.Text;
        if (dialog.ShowDialog(this) == DialogResult.Ok)
            _textBoxInstallationDir.Text = dialog.Directory;
    }

    private void OnInstallerCaptureDiffCommit(object? sender, CancelEventArgs e)
    {
        var session = _installerCapture.CaptureSession;
        if (session == null) return;

        try
        {
            session.InstallationDir = _textBoxInstallationDir.Text;
            using var handler = new EtoDialogTaskHandler(this);
            session.Diff(handler);
        }
        #region Error handling
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            e.Cancel = true;
            Log.Warn("Feed Wizard: Failed to collect desktop integration data", ex);
            Msg.Inform(this, ex.GetMessageWithInner(), MsgSeverity.Warn);
            return;
        }
        #endregion

        try
        {
            using (var handler = new EtoDialogTaskHandler(this))
                _installerCapture.ExtractInstallerAsArchive(_feedBuilder, handler);

            _pageInstallerCaptureDiff.NextPage = _pageArchiveExtract;
        }
        catch (OperationCanceledException)
        {
            e.Cancel = true;
        }
        catch (IOException ex)
        {
            Log.Warn("Feed Wizard: Failed to extract installer", ex);
            Msg.Inform(this, Resources.InstallerExtractFailed + Environment.NewLine + Resources.InstallerNeedAltSource, MsgSeverity.Info);
            _pageInstallerCaptureDiff.NextPage = _pageInstallerCollectFiles;
        }
        catch (UnauthorizedAccessException ex)
        {
            e.Cancel = true;
            Log.Error("Feed Wizard: Failed to extract installer", ex);
            Msg.Inform(this, ex.GetMessageWithInner(), MsgSeverity.Error);
        }
    }
}
