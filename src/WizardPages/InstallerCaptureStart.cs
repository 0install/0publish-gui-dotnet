// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

using System.ComponentModel;
using ZeroInstall.Publish.Capture;

namespace ZeroInstall.Publish.EtoForms;

partial class NewFeedWizard
{
    private readonly WizardPage _pageInstallerCaptureStart = new() {Title = "Installer Capture"};

    private void SetupInstallerCaptureStart()
    {
        var buttonSkipCapture = new Button {Text = "&Skip >"};
        buttonSkipCapture.Click += delegate { SkipCapture(); };

        _pageInstallerCaptureStart.Content = VerticalStack(12,
            PageLabel("We will now capture a snapshot of the system's current state. After running the installer we will create another snapshot and compare to the two in order to determine what changes the installer made."),
            PageLabel("Important: For best results you should do this in a pristine VM with nothing installed except for the operating system and Zero Install."),
            Spacer,
            ButtonBar(Spacer, buttonSkipCapture));
        _pageInstallerCaptureStart.Initialize += delegate { _installerCapture.CaptureSession = null; }; // Discard previous session if the user went back
        _pageInstallerCaptureStart.Commit += OnInstallerCaptureStartCommit;
    }

    private void OnInstallerCaptureStartCommit(object? sender, CancelEventArgs e)
    {
        try
        {
            var captureSession = CaptureSession.Start(_feedBuilder);

            using (var handler = new EtoDialogTaskHandler(this))
                _installerCapture.RunInstaller(handler);

            _installerCapture.CaptureSession = captureSession;
        }
        #region Error handling
        catch (OperationCanceledException)
        {
            e.Cancel = true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            e.Cancel = true;
            Log.Warn("Feed Wizard: Failed to run and capture installer", ex);
            Msg.Inform(this, ex.GetMessageWithInner(), MsgSeverity.Warn);
        }
        #endregion
    }

    private void SkipCapture()
    {
        if (!Msg.YesNo(this, Resources.AskSkipCapture, MsgSeverity.Info)) return;

        try
        {
            using var handler = new EtoDialogTaskHandler(this);
            _installerCapture.ExtractInstallerAsArchive(_feedBuilder, handler);
        }
        #region Error handling
        catch (OperationCanceledException)
        {
            return;
        }
        catch (IOException ex)
        {
            Log.Warn("Feed Wizard: Failed to extract installer", ex);
            Msg.Inform(this, Resources.InstallerExtractFailed + Environment.NewLine + ex.GetMessageWithInner(), MsgSeverity.Warn);
            return;
        }
        catch (UnauthorizedAccessException ex)
        {
            Log.Error("Feed Wizard: Failed to extract installer", ex);
            Msg.Inform(this, ex.GetMessageWithInner(), MsgSeverity.Error);
            return;
        }
        #endregion

        NextPage(_pageArchiveExtract, skipCommit: true);
    }
}
