// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

using System.ComponentModel;
using NanoByte.Common.Net;
using ZeroInstall.Publish.EtoForms.Controls;

namespace ZeroInstall.Publish.EtoForms;

partial class NewFeedWizard
{
    private readonly WizardPage _pageDownload = new() {Title = "Download", AllowNext = false};
    private readonly DownloadSourceControl _downloadSource = new();

    private void SetupDownload()
    {
        _pageDownload.Content = VerticalStack(12,
            PageLabel("Where can the current version of the application be downloaded? (.zip, .tar.gz, .msi, .exe, .jar, ...)"),
            _downloadSource);
        _downloadSource.Changed += () => _pageDownload.AllowNext = _downloadSource.IsComplete;
        _pageDownload.Commit += OnDownloadCommit;
    }

    private void OnDownloadCommit(object? sender, CancelEventArgs e)
    {
        string fileName = _downloadSource.LocalPath ?? _downloadSource.Url.OriginalString;
        _outputBoxDownloadUrl.Text = _downloadSource.Url.OriginalString;

        try
        {
            if (fileName.EndsWithIgnoreCase(".exe"))
            {
                string question = string.Join(Environment.NewLine, Resources.AskInstallerEXE, "", Resources.YesInstallerExe, Resources.NoSingleExecutable);
                switch (Msg.YesNoCancel(this, question, MsgSeverity.Info))
                {
                    case DialogResult.Yes:
                        OnInstaller();
                        break;
                    case DialogResult.No:
                        OnSingleFile();
                        break;
                    default:
                        e.Cancel = true;
                        break;
                }
            }
            else if (fileName.EndsWithIgnoreCase(".jar"))
                OnSingleFile();
            else
            {
                try
                {
                    switch (Archive.GuessMimeType(fileName))
                    {
                        case Archive.MimeTypeMsi:
                            OnInstaller();
                            break;
                        default:
                            OnArchive();
                            break;
                    }
                }
                catch (NotSupportedException)
                {
                    OnSingleFile();
                }
            }
        }
        #region Error handling
        catch (OperationCanceledException)
        {
            e.Cancel = true;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or WebException or NotSupportedException)
        {
            e.Cancel = true;
            Log.Warn("Feed Wizard: Failed to download file", ex);
            Msg.Inform(this, ex.GetMessageWithInner(), MsgSeverity.Warn);
        }
        #endregion
    }

    private void OnSingleFile()
    {
        Retrieve(
            new SingleFile
            {
                Href = _downloadSource.Url,
                Destination = _downloadSource.LocalPath is {} localPath ? Paths.FileName(localPath) : _downloadSource.Url.GetLocalFileName()
            },
            _downloadSource.LocalPath);

        _feedBuilder.ImplementationDirectory = _feedBuilder.TemporaryDirectory!;
        using (var handler = new EtoDialogTaskHandler(this))
        {
            _feedBuilder.DetectCandidates(handler);
            _feedBuilder.GenerateDigest(handler);
        }
        if (_feedBuilder.MainCandidate == null) throw new NotSupportedException(Resources.NoEntryPointsFound);
        else _pageDownload.NextPage = _pageDetails;
    }

    private void OnArchive()
    {
        Retrieve(new Archive {Href = _downloadSource.Url}, _downloadSource.LocalPath);
        _pageDownload.NextPage = _pageArchiveExtract;
    }

    private void OnInstaller()
    {
        if (_downloadSource.LocalPath is {} localPath)
            _installerCapture.SetLocal(_downloadSource.Url, localPath);
        else
        {
            using var handler = new EtoDialogTaskHandler(this);
            _installerCapture.Download(_downloadSource.Url, handler);
        }

        _pageDownload.NextPage = _pageInstallerCaptureStart;
    }
}
