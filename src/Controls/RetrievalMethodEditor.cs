// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

using NanoByte.Common.Undo;
using NanoByte.StructureEditor;
using ICommandExecutor = NanoByte.Common.Undo.ICommandExecutor;

namespace ZeroInstall.Publish.EtoForms.Controls;

/// <summary>
/// A common base for <see cref="RetrievalMethod"/> editors.
/// </summary>
/// <typeparam name="T">The type of <see cref="RetrievalMethod"/> to edit.</typeparam>
public abstract class RetrievalMethodEditor<T> : NodeEditorBase<T>, ITargetContainerInject<Implementation>
    where T : RetrievalMethod
{
    #region Properties
    private Implementation? _targetContainer;

    /// <inheritdoc/>
    public virtual Implementation? TargetContainer
    {
        get => _targetContainer;
        set
        {
            _targetContainer = value;
            _buttonAddMissing.Visible = (value != null);

            UpdateHint();
        }
    }
    #endregion

    #region Constructor
    private readonly TableLayout _fields = new() {Spacing = new(8, 6)};
    private readonly Label _labelUpdateHint = new() {TextColor = Colors.Red, Wrap = WrapMode.Word, Visible = false};
    private readonly Button _buttonAddMissing = new() {Text = Resources.AddMissing, Visible = false};

    protected RetrievalMethodEditor()
    {
        _buttonAddMissing.Click += delegate { AddMissing(); };

        Content = VerticalStack(6, _fields, _labelUpdateHint.ReflowOnResize(), HorizontalStack(0, _buttonAddMissing));
    }

    /// <summary>
    /// Adds an input control below the existing ones.
    /// </summary>
    /// <param name="label">The label to display next to the control.</param>
    /// <param name="control">The control.</param>
    protected void AddField(string label, Control control)
        => _fields.Rows.Add(new TableRow(FieldLabel(label), new TableCell(control, scaleWidth: true)));
    #endregion

    //--------------------//

    #region Add missing
    /// <summary>
    /// Displays hints explaining why calling "Update" may be required.
    /// </summary>
    protected virtual void UpdateHint()
    {
        if (TargetContainer != null && TargetContainer.ManifestDigest == default(ManifestDigest))
            ShowUpdateHint(Resources.ManifestDigestMissing);
        else _labelUpdateHint.Visible = false;
    }

    /// <summary>
    /// Displays a specific update hint if <see cref="_buttonAddMissing"/> is shown.
    /// </summary>
    /// <param name="hint">The hint to display.</param>
    protected void ShowUpdateHint(string hint)
    {
        if (TargetContainer == null) return;

        _labelUpdateHint.Text = hint + " " + Resources.PleaseClick;
        _labelUpdateHint.Visible = true;
    }

    private void AddMissing()
    {
        var commandCollector = new CommandCollector {Path = CommandExecutor?.Path}; // Represent all changes in a single undo step
        try
        {
            using var handler = new EtoDialogTaskHandler(this);
            CheckDigest(commandCollector, handler);
        }
        #region Error handling
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or WebException or NotSupportedException)
        {
            Log.Warn("Failed to check digest", ex);
            Msg.Inform(this, ex.GetMessageWithInner(), MsgSeverity.Warn);
            return;
        }
        #endregion

        finally
        {
            // The collected changes have already been applied, so make them undoable even after an error or cancellation
            var command = commandCollector.BuildComposite();
            if (command is not PreExecutedCompositeCommand {Commands.Count: 0})
            {
                if (CommandExecutor == null) command.Execute();
                else CommandExecutor.Execute(command);
            }
        }

        _labelUpdateHint.Visible = false;
    }
    #endregion

    #region Manifest digest
    /// <summary>
    /// Checks whether the <see cref="ManifestDigest"/> in <see cref="TargetContainer"/> matches the generated value.
    /// </summary>
    /// <param name="executor">Used to apply properties in an undoable fashion.</param>
    /// <param name="handler">A callback object used when the the user is to be informed about progress.</param>
    private void CheckDigest(ICommandExecutor executor, ITaskHandler handler)
    {
        if (TargetContainer == null) return;

        var digest = Target!.CalculateDigest(executor, handler);

        if (digest.PartialEquals(ManifestDigest.Empty))
            Msg.Inform(this, Resources.EmptyImplementation, MsgSeverity.Warn);

        void SetDigest()
        {
            executor.Execute(SetValueCommand.For(() => TargetContainer.ManifestDigest, digest));

            if (string.IsNullOrEmpty(TargetContainer.ID) || TargetContainer.ID.StartsWith("sha"))
                executor.Execute(SetValueCommand.For(() => TargetContainer.ID, digest.Best));
        }

        if (TargetContainer.ManifestDigest == default) SetDigest();
        else if (digest != TargetContainer.ManifestDigest)
        {
            bool warnOtherImplementations = (TargetContainer.RetrievalMethods.Count > 1);
            if (Msg.YesNo(this,
                    warnOtherImplementations ? Resources.DigestMismatch + Environment.NewLine + Resources.DigestOtherImplementations : Resources.DigestMismatch,
                    warnOtherImplementations ? MsgSeverity.Warn : MsgSeverity.Info))
                SetDigest();
        }
    }
    #endregion
}
