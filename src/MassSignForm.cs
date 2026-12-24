// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

using ZeroInstall.Store.Trust;

namespace ZeroInstall.Publish.EtoForms;

/// <summary>
/// A dialog for signing multiple <see cref="Feed"/>s with a single <see cref="OpenPgpSecretKey"/>.
/// </summary>
internal class MassSignForm : Dialog
{
    private readonly IEnumerable<FileInfo> _files;
    private readonly DropDown _dropDownSecretKey = new();
    private readonly PasswordBox _textPassword = new();

    /// <summary>
    /// Creates a new mass signing dialog.
    /// </summary>
    /// <param name="files">The <see cref="Feed"/> files to be signed.</param>
    /// <param name="openPgp">The OpenPGP-compatible system used to create signatures.</param>
    public MassSignForm(IEnumerable<FileInfo> files, IOpenPgp openPgp)
    {
        _files = files ?? throw new ArgumentNullException(nameof(files));

        Title = "Zero Install Feed Signing";
        Icon = Images.AppIcon;
        Resizable = true;
        ShowInTaskbar = true;
        Padding = 10;

        _dropDownSecretKey.DataStore = openPgp.ListSecretKeys().Cast<object>().Prepend("").ToList();
        _dropDownSecretKey.SelectedValueChanged += delegate { DefaultButton.Enabled = SelectedKey != null; };

        Content = new TableLayout
        {
            Spacing = new(8, 6),
            Rows =
            {
                new Label {Text = "The following files will be signed:"},
                new TableRow(new ListBox {DataStore = _files.Cast<object>().ToList(), Size = new(100, 100)}) {ScaleHeight = true},
                new TableLayout
                {
                    Spacing = new(8, 6),
                    Rows =
                    {
                        new TableRow(FieldLabel("Secret &key:"), new TableCell(_dropDownSecretKey, scaleWidth: true)),
                        new TableRow(FieldLabel("&Password:"), _textPassword)
                    }
                }
            }
        };

        this.AddOKCancelButtons(onOK: delegate { Sign(); }, onCancel: delegate { Close(); });
        DefaultButton.Enabled = false;
        this.SetInitialClientSize(new(400, 280));
    }

    private OpenPgpSecretKey? SelectedKey => _dropDownSecretKey.SelectedValue as OpenPgpSecretKey;

    private void Sign()
    {
        try
        {
            SignFiles(SelectedKey, _textPassword.Text);
            Close();
        }
        #region Sanity checks
        catch (OperationCanceledException)
        {}
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            Log.Error("Failed to mass sign feeds", ex);
            Msg.Inform(this, ex.GetMessageWithInner(), MsgSeverity.Error);
        }
        #endregion
    }

    /// <summary>
    /// Signs a number of <see cref="Feed"/>s with a single <see cref="OpenPgpSecretKey"/>.
    /// </summary>
    /// <param name="secretKey">The private key to use for signing the files.</param>
    /// <param name="passphrase">The passphrase to use to unlock the key.</param>
    /// <exception cref="IOException">The feed file could not be read or written.</exception>
    /// <exception cref="UnauthorizedAccessException">Read or write access to the feed file is not permitted.</exception>
    private void SignFiles(OpenPgpSecretKey? secretKey, string passphrase)
    {
        var task = ForEachTask.Create(Resources.SigningFeeds, _files, file =>
        {
            SignedFeed signedFeed;
            try
            {
                signedFeed = SignedFeed.Load(file.FullName);
            }
            #region Error handling
            catch (Exception ex) when (ex is UnauthorizedAccessException or InvalidDataException)
            {
                // Wrap exception since only certain exception types are allowed
                throw new IOException(ex.Message, ex);
            }
            #endregion

            signedFeed.SecretKey = secretKey;
            try
            {
                signedFeed.Save(file.FullName, passphrase);
            }
            #region Error handling
            catch (Exception ex) when (ex is UnauthorizedAccessException or KeyNotFoundException or WrongPassphraseException)
            {
                // Wrap exception since only certain exception types are allowed
                throw new IOException(ex.Message, ex);
            }
            #endregion
        });
        using (var handler = new EtoDialogTaskHandler(this)) handler.RunTask(task);
        Msg.Inform(this, Resources.SignedFeeds, MsgSeverity.Info);
    }
}
