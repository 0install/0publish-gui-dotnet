// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

using System.ComponentModel;
using ZeroInstall.Store.Trust;

namespace ZeroInstall.Publish.EtoForms;

partial class NewFeedWizard
{
    private readonly WizardPage _pageSecurity = new() {Title = "Security"};
    private readonly DropDown _dropDownKeys = new();
    private readonly UriTextBox _textBoxInterfaceUri = new() {PlaceholderText = "HTTP URI", HttpOnly = true};

    /// <summary>Used to get a list of <see cref="OpenPgpSecretKey"/>s.</summary>
    private readonly IOpenPgp _openPgp;

    private void SetupSecurity()
    {
        var buttonNewKey = new Button {Text = "New &key"};
        buttonNewKey.Click += delegate
        {
            KeyGenerator.Launch(this, onDone: () =>
            {
                _feedBuilder.SecretKey = _dropDownKeys.SelectedValue as OpenPgpSecretKey; // Retain selection
                ListKeys();
            });
        };

        _pageSecurity.Content = VerticalStack(12,
            PageLabel("Zero Install protects feeds with GnuPG signatures. Please select a private key to sign your feed:"),
            WithButton(_dropDownKeys, buttonNewKey),
            PageLabel("Where will you upload the feed? This address will be stored within the feed itself!"),
            _textBoxInterfaceUri);
        _pageSecurity.Initialize += delegate { ListKeys(); };
        _pageSecurity.Commit += OnSecurityCommit;
    }

    private void ListKeys()
    {
        _dropDownKeys.DataStore = ["", .._openPgp.ListSecretKeys()];
        _dropDownKeys.SelectedValue = (object?)_feedBuilder.SecretKey ?? "";
    }

    private void OnSecurityCommit(object? sender, CancelEventArgs e)
    {
        _feedBuilder.SecretKey = _dropDownKeys.SelectedValue as OpenPgpSecretKey;
        try
        {
            _feedBuilder.Uri = (_textBoxInterfaceUri.Uri == null) ? null : new FeedUri(_textBoxInterfaceUri.Uri);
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

        if (_feedBuilder.SecretKey == null || _feedBuilder.Uri == null)
            if (!Msg.YesNo(this, Resources.AskSkipSecurity, MsgSeverity.Info))
                e.Cancel = true;
    }
}
