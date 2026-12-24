// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

using System.ComponentModel;

namespace ZeroInstall.Publish.EtoForms;

partial class NewFeedWizard
{
    private readonly WizardPage _pageArchiveExtract = new() {Title = "Archive"};
    private readonly ListBox _listBoxExtract = new() {Height = 150};

    private void SetupArchiveExtract()
    {
        _pageArchiveExtract.Content = VerticalStack(12,
            PageLabel("What is the top-level directory of the application in the archive? (Just leave the default if you are not sure.)"),
            new StackLayoutItem(_listBoxExtract, expand: true));
        _pageArchiveExtract.Initialize += OnArchiveExtractInitialize;
        _pageArchiveExtract.Commit += OnArchiveExtractCommit;
    }

    private void OnArchiveExtractInitialize(object? sender, EventArgs e)
    {
        var baseDirectory = new DirectoryInfo(_feedBuilder.TemporaryDirectory!);
        var directories = new List<object>();
        baseDirectory.Walk(dir => directories.Add(dir.RelativeTo(baseDirectory)));

        _listBoxExtract.DataStore = directories;
        _listBoxExtract.SelectedValue = baseDirectory.WalkThroughPrefix().RelativeTo(baseDirectory);
    }

    private void OnArchiveExtractCommit(object? sender, CancelEventArgs e)
    {
        var archive = (Archive)_feedBuilder.RetrievalMethod!;
        string extract = _listBoxExtract.SelectedValue as string ?? "";

        using (var handler = new EtoDialogTaskHandler(this))
        {
            if (Paths.IsBreakout(extract))
            {
                e.Cancel = true;
                Msg.Inform(this, Resources.ArchiveBreakoutPath, MsgSeverity.Error);
                return;
            }

            archive.Extract = extract;
            _feedBuilder.ImplementationDirectory = Paths.Combine(_feedBuilder.TemporaryDirectory!, Paths.ToNative(archive.Extract)!);

            try
            {
                // Candidate detection is handled differently when capturing an installer
                if (_installerCapture.CaptureSession == null)
                    _feedBuilder.DetectCandidates(handler);

                _feedBuilder.GenerateDigest(handler);
            }
            #region Error handling
            catch (OperationCanceledException)
            {
                e.Cancel = true;
                return;
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
            {
                e.Cancel = true;
                Log.Warn("Feed Wizard: Failed to extract archive", ex);
                Msg.Inform(this, ex.GetMessageWithInner(), MsgSeverity.Warn);
                return;
            }
            #endregion
        }

        if (_feedBuilder.ManifestDigest.PartialEquals(ManifestDigest.Empty))
        {
            Msg.Inform(this, Resources.EmptyImplementation, MsgSeverity.Warn);
            e.Cancel = true;
        }
        if (_feedBuilder.MainCandidate == null)
        {
            Msg.Inform(this, Resources.NoEntryPointsFound, MsgSeverity.Warn);
            e.Cancel = true;
        }
    }
}
