// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

using System.ComponentModel;
using ZeroInstall.Publish.EntryPoints;

namespace ZeroInstall.Publish.EtoForms;

partial class NewFeedWizard
{
    private readonly WizardPage _pageEntryPoint = new() {Title = "Entry point"};
    private readonly ListBox _listBoxEntryPoint = new() {Height = 150};

    private void SetupEntryPoint()
    {
        _pageEntryPoint.Content = VerticalStack(12,
            PageLabel("Which file starts the main application?"),
            new StackLayoutItem(_listBoxEntryPoint, expand: true));
        _pageEntryPoint.Initialize += OnEntryPointInitialize;
        _pageEntryPoint.Commit += OnEntryPointCommit;
    }

    private void OnEntryPointInitialize(object? sender, EventArgs e)
    {
        _listBoxEntryPoint.DataStore = _feedBuilder.Candidates.Cast<object>().ToList();
        _listBoxEntryPoint.SelectedValue = _feedBuilder.MainCandidate;
    }

    private void OnEntryPointCommit(object? sender, CancelEventArgs e)
    {
        _feedBuilder.MainCandidate = _listBoxEntryPoint.SelectedValue as Candidate;
        if (_feedBuilder.MainCandidate == null)
        {
            e.Cancel = true;
            return;
        }

        _installerCapture.CaptureSession?.Finish();
    }
}
