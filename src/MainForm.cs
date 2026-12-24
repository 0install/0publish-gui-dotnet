// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

using System.Diagnostics;
using NanoByte.Common.Info;
using ZeroInstall.Publish.EtoForms.Controls;
using ZeroInstall.Store.Trust;
using MenuCommand = Eto.Forms.Command;

namespace ZeroInstall.Publish.EtoForms;

/// <summary>
/// The main GUI for the Zero Install Feed Editor.
/// </summary>
internal class MainForm : Form
{
    #region Properties
    private FeedEditing? _feedEditing;

    /// <summary>
    /// The feed currently being edited.
    /// </summary>
    private FeedEditing? FeedEditing
    {
        get => _feedEditing;
        set
        {
            _feedEditing = value;

            if (_feedEditing != null)
            {
                _feedEditing.UndoEnabledChanged += UpdateUndoButtons;
                _feedEditing.RedoEnabledChanged += UpdateUndoButtons;
                _feedEditing.TargetUpdated += _ => ResolveInternalReferences(); // Raised after SignedFeed has been updated, unlike UndoEnabledChanged

                _feedStructureEditor.Open(_feedEditing);
                UpdateUndoButtons();
                ResolveInternalReferences();
            }

            ListKeys();
        }
    }

    private void UpdateUndoButtons()
    {
        _commandUndo.Enabled = _feedEditing?.UndoEnabled ?? false;
        _commandRedo.Enabled = _feedEditing?.RedoEnabled ?? false;
    }

    private void ResolveInternalReferences()
    {
        try
        {
            _feedEditing?.SignedFeed.Feed.ResolveInternalReferences();
        }
        catch (InvalidDataException ex)
        {
            Log.Warn(ex);
        }
    }
    #endregion

    #region Constructor
    private readonly IOpenPgp _openPgp;
    private readonly FeedStructureEditor _feedStructureEditor = new();
    private readonly DropDown _dropDownKeys = new() {Width = 250};
    private readonly MenuCommand _commandUndo, _commandRedo;

    /// <summary>
    /// Creates a new feed editing form.
    /// </summary>
    /// <param name="feedEditing">The feed to open on start up.</param>
    /// <param name="openPgp">The OpenPGP-compatible system used to create signatures.</param>
    public MainForm(FeedEditing feedEditing, IOpenPgp openPgp)
    {
        _openPgp = openPgp;

        Title = "Zero Install Feed Editor";
        Icon = Images.AppIcon;
        MinimumSize = new(493, 340);

        var modifier = Application.Instance.CommonModifier;
        var commandNew = BuildCommand("&New", New, "New", Images.New, modifier | Keys.N);
        var commandNewWizard = BuildCommand("New (&Wizard)...", NewWizard, "New (Wizard)", Images.NewWizard);
        var commandOpen = BuildCommand("&Open...", Open, "Open", Images.Open, modifier | Keys.O);
        var commandSave = BuildCommand("&Save", SaveFeed, "Save", Images.Save, modifier | Keys.S);
        var commandSaveAs = BuildCommand("Save &As...", SaveFeedAs);
        _commandUndo = BuildCommand("&Undo", _feedStructureEditor.Undo, "Undo", Images.Undo, modifier | Keys.Z);
        _commandRedo = BuildCommand("&Redo", _feedStructureEditor.Redo, "Redo", Images.Redo, modifier | Keys.Y);

        Menu = new MenuBar
        {
            Items =
            {
                new SubMenuItem {Text = "&File", Items = {commandNew, commandNewWizard, commandOpen, new SeparatorMenuItem(), commandSave, commandSaveAs}},
                new SubMenuItem {Text = "&Edit", Items = {_commandUndo, _commandRedo}}
            },
            QuitItem = BuildCommand("E&xit", Close),
            AboutItem = BuildCommand("&About", () => Msg.Inform(this, AppInfo.Current.Name + " " + AppInfo.Current.Version, MsgSeverity.Info))
        };
        ToolBar = new ToolBar
        {
            Items = {commandNew, commandNewWizard, commandOpen, commandSave, new SeparatorToolItem(), _commandUndo, _commandRedo}
        };

        _dropDownKeys.SelectedValueChanged += delegate { OnKeySelected(); };
        Content = new TableLayout
        {
            Padding = 7,
            Spacing = new(0, 7),
            Rows =
            {
                HorizontalStack(6, Spacer, FieldLabel("GnuPG &key:"), _dropDownKeys),
                new TableRow(_feedStructureEditor) {ScaleHeight = true}
            }
        };

        Closing += (_, e) => e.Cancel = !Try(AskForChangeSave);

        this.SetInitialClientSize(new(681, 636));
        LoadComplete += delegate { this.CenterOnScreen(); };

        FeedEditing = feedEditing;
    }

    private static MenuCommand BuildCommand(string menuText, Action action, string? toolTip = null, Image? image = null, Keys shortcut = Keys.None)
        => new((_, _) => Try(action)) {MenuText = menuText, ToolTip = toolTip, Image = image, Shortcut = shortcut};

    /// <summary>
    /// Runs an action that may be canceled by the user.
    /// </summary>
    /// <returns><c>true</c> if the action was completed; <c>false</c> if it was canceled.</returns>
    private static bool Try(Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
    #endregion

    #region Storage
    private void New()
    {
        AskForChangeSave();
        FeedEditing = new FeedEditing();
    }

    private void NewWizard()
    {
        AskForChangeSave();

        var result = NewFeedWizard.Run(_openPgp, this);
        if (result != null) FeedEditing = new FeedEditing(result);
    }

    private void Open()
    {
        AskForChangeSave();
        FeedEditing = OpenFeed(this);
    }

    /// <summary>
    /// Asks the user to select a feed file and loads it.
    /// </summary>
    /// <exception cref="OperationCanceledException">The user canceled or the feed could not be loaded.</exception>
    internal static FeedEditing OpenFeed(Control owner)
    {
        using var dialog = new OpenFileDialog();
        dialog.AddFilters(Resources.FileDialogFilter);
        if (dialog.ShowDialog(owner) != DialogResult.Ok) throw new OperationCanceledException();

        try
        {
            return FeedEditing.Load(dialog.FileName);
        }
        #region Error handling
        catch (Exception ex) when (ex is IOException or InvalidDataException)
        {
            Msg.Inform(owner, ex.GetMessageWithInner(), MsgSeverity.Warn);
            throw new OperationCanceledException();
        }
        catch (UnauthorizedAccessException ex)
        {
            Msg.Inform(owner, ex.GetMessageWithInner(), MsgSeverity.Error);
            throw new OperationCanceledException();
        }
        #endregion
    }

    private void SaveFeed()
    {
        CommitPendingChanges();

        if (string.IsNullOrEmpty(FeedEditing?.Path)) SaveFeedAs();
        else SaveFeed(FeedEditing.Path);
    }

    private void SaveFeedAs()
    {
        CommitPendingChanges();

        using var dialog = new SaveFileDialog();
        dialog.AddFilters(Resources.FileDialogFilter);
        if (dialog.ShowDialog(this) == DialogResult.Ok)
            SaveFeed(dialog.FileName);
        else
            throw new OperationCanceledException();
    }

    /// <summary>
    /// Applies input from controls that still have the focus. Informs the user if there is invalid input.
    /// </summary>
    /// <exception cref="OperationCanceledException">There is invalid input that cannot be applied.</exception>
    private void CommitPendingChanges()
    {
        if (_feedStructureEditor.TryCommitPendingChanges()) return;

        Msg.Inform(this, Resources.InvalidInput, MsgSeverity.Warn);
        throw new OperationCanceledException();
    }

    private void SaveFeed(string path)
    {
        Debug.Assert(FeedEditing != null);

        if (!path.EndsWith(".xml.template")
         && !FeedEditing.IsValid(out string problem)
         && !Msg.YesNo(this, problem + Environment.NewLine + Resources.SaveAnyway, MsgSeverity.Warn))
            throw new OperationCanceledException();

        while (true)
        {
            try
            {
                try
                {
                    FeedEditing.Save(path);
                    break; // Exit loop if passphrase is correct
                }
                catch (WrongPassphraseException ex)
                {
                    // Continue loop if passphrase is incorrect
                    Log.Error(ex);
                }

                // Ask for passphrase to unlock secret key if we were unable to save without it
                FeedEditing.Passphrase = InputBox.Show(this, Title, string.Format(Resources.AskForPassphrase, FeedEditing.SignedFeed.SecretKey), password: true);
                if (FeedEditing.Passphrase == null) throw new OperationCanceledException();
            }
            #region Error handling
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or KeyNotFoundException)
            {
                Log.Warn("Failed to save feed", ex);
                Msg.Inform(this, ex.GetMessageWithInner(), MsgSeverity.Warn);
                throw new OperationCanceledException();
            }
            #endregion
        }
    }

    private void AskForChangeSave()
    {
        if (!_feedStructureEditor.TryCommitPendingChanges() || (FeedEditing?.UnsavedChanges ?? false))
        {
            switch (Msg.YesNoCancel(this, Resources.SaveQuestion, MsgSeverity.Warn))
            {
                case DialogResult.Yes:
                    SaveFeed();
                    break;
                case DialogResult.No:
                    break;
                default:
                    throw new OperationCanceledException();
            }
        }
    }
    #endregion

    #region Keys
    /// <summary>Suppresses <see cref="OnKeySelected"/> while <see cref="_dropDownKeys"/> is filled programmatically.</summary>
    private bool _listingKeys;

    private void ListKeys()
    {
        _listingKeys = true;
        try
        {
            _dropDownKeys.DataStore = [
                "",
                .._openPgp.ListSecretKeys(),
                NewKeyAction.Instance
            ];
            _dropDownKeys.SelectedValue = (object?)FeedEditing?.SignedFeed.SecretKey ?? "";
        }
        finally
        {
            _listingKeys = false;
        }
    }

    private void OnKeySelected()
    {
        if (_listingKeys) return;

        if (_dropDownKeys.SelectedValue == NewKeyAction.Instance) KeyGenerator.Launch(this, ListKeys);
        else if (FeedEditing != null) FeedEditing.SignedFeed.SecretKey = _dropDownKeys.SelectedValue as OpenPgpSecretKey;
    }

    private class NewKeyAction
    {
        private NewKeyAction()
        {}

        public static readonly NewKeyAction Instance = new();

        public override string ToString() => Resources.NewKey;
    }
    #endregion
}
