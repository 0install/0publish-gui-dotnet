// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

using System.ComponentModel;
using ZeroInstall.Publish.EtoForms.Controls;

namespace ZeroInstall.Publish.EtoForms;

partial class NewFeedWizard
{
    private readonly WizardPage _pageInstallerAltDownload = new() {Title = "Alternative download", AllowNext = false};
    private readonly DownloadSourceControl _altDownloadSource = new();

    private void SetupInstallerAltDownload()
    {
        _pageInstallerAltDownload.Content = VerticalStack(12,
            PageLabel(Resources.InstallerExtractFailed + " " + Resources.InstallerNeedAltSource),
            _altDownloadSource);
        _altDownloadSource.Changed += () => _pageInstallerAltDownload.AllowNext = _altDownloadSource.IsComplete;
        _pageInstallerAltDownload.Commit += OnInstallerAltDownloadCommit;
    }

    private void OnInstallerAltDownloadCommit(object? sender, CancelEventArgs e)
    {
        try
        {
            Retrieve(new Archive {Href = _altDownloadSource.Url}, _altDownloadSource.LocalPath);
        }
        #region Error handling
        catch (OperationCanceledException)
        {
            e.Cancel = true;
        }
        catch (Exception ex) when (ex is ArgumentException or UriFormatException or IOException or UnauthorizedAccessException or WebException or NotSupportedException)
        {
            e.Cancel = true;
            Log.Warn("Feed Wizard: Failed to download alternate archive", ex);
            Msg.Inform(this, ex.GetMessageWithInner(), MsgSeverity.Warn);
        }
        #endregion
    }
}
