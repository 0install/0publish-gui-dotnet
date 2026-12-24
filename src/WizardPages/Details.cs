// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

using System.ComponentModel;

namespace ZeroInstall.Publish.EtoForms;

partial class NewFeedWizard
{
    private const string FillInDetails = "Please fill in the missing details.";

    private readonly WizardPage _pageDetails = new() {Title = "Details"};
    private readonly PropertyEditor _propertyEditorCandidate = new() {Height = 200};
    private readonly TextBox _outputBoxDownloadUrl = new() {ReadOnly = true};

    private void SetupDetails()
    {
        _pageDetails.Content = VerticalStack(12,
            PageLabel(FillInDetails),
            new StackLayoutItem(_propertyEditorCandidate, expand: true),
            _outputBoxDownloadUrl);
        _pageDetails.Initialize += delegate { _propertyEditorCandidate.SelectedObject = _feedBuilder.MainCandidate; };
        _pageDetails.Commit += OnDetailsCommit;
    }

    private void OnDetailsCommit(object? sender, CancelEventArgs e)
    {
        _propertyEditorCandidate.CommitPendingChanges();

        if (string.IsNullOrEmpty(_feedBuilder.MainCandidate?.Name) || string.IsNullOrEmpty(_feedBuilder.MainCandidate.Summary) || _feedBuilder.MainCandidate.Version == null)
        {
            e.Cancel = true;
            Msg.Inform(this, FillInDetails, MsgSeverity.Warn);
        }
    }
}
