// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

namespace ZeroInstall.Publish.EtoForms;

partial class NewFeedWizard
{
    private readonly WizardPage _pageDone = new() {Title = "Done", IsFinishPage = true};

    /// <summary>The result returned by <see cref="Run"/>.</summary>
    private SignedFeed? _signedFeed;

    private void SetupDone()
    {
        _pageDone.Content = VerticalStack(12,
            PageLabel("The wizard is done! We will now open the feed in the editor so you can look everything over, make any changes you like and save the feed as a file afterwards."),
            PageLabel("When uploading the feed make sure you also include these files: feed.xsl, feed.css, *.gpg"));
        _pageDone.Commit += delegate
        {
            if (_feedBuilder.Commands.Count == 0)
                _feedBuilder.GenerateCommands();

            _signedFeed = _feedBuilder.Build();
        };
    }
}
