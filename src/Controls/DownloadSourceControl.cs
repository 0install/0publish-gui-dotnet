// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

namespace ZeroInstall.Publish.EtoForms.Controls;

/// <summary>
/// Lets the user specify a URL to download a file from and optionally the path of a local copy of that file.
/// </summary>
internal class DownloadSourceControl : Panel
{
    private readonly UriTextBox _textBoxUrl = new() {PlaceholderText = "HTTP/FTP URL"};
    private readonly CheckBox _checkLocalCopy = new() {Text = "I have a &local copy of this file"};
    private readonly TextBox _textBoxLocalPath = new() {PlaceholderText = "File path"};

    public DownloadSourceControl()
    {
        var buttonSelectLocalPath = new Button {Text = "...", MinimumSize = Size.Empty, Width = 30};
        buttonSelectLocalPath.Click += delegate { SelectLocalPath(); };

        var groupLocalCopy = new GroupBox
        {
            Padding = 6,
            Enabled = false,
            Content = new TableLayout(new TableRow(new TableCell(_textBoxLocalPath, scaleWidth: true), buttonSelectLocalPath)) {Spacing = new(6, 0)}
        };

        _textBoxUrl.TextChanged += delegate { Changed?.Invoke(); };
        _textBoxLocalPath.TextChanged += delegate { Changed?.Invoke(); };
        _checkLocalCopy.CheckedChanged += delegate
        {
            groupLocalCopy.Enabled = UseLocalCopy;
            Changed?.Invoke();
        };

        Content = VerticalStack(6, _textBoxUrl, _checkLocalCopy, groupLocalCopy);
    }

    /// <summary>
    /// Raised when the user changes any of the inputs.
    /// </summary>
    public event Action? Changed;

    private bool UseLocalCopy => _checkLocalCopy.Checked == true;

    /// <summary>
    /// Indicates whether the user has provided all required information.
    /// </summary>
    public bool IsComplete
        => _textBoxUrl.Text.Length > 0 && _textBoxUrl.IsValid
        && (!UseLocalCopy || _textBoxLocalPath.Text.Length > 0);

    /// <summary>
    /// The URL to download the file from.
    /// </summary>
    public Uri Url => _textBoxUrl.Uri!;

    /// <summary>
    /// The path of a local copy of the file; <c>null</c> if the file needs to be downloaded.
    /// </summary>
    public string? LocalPath => UseLocalCopy ? _textBoxLocalPath.Text : null;

    private void SelectLocalPath()
    {
        using var dialog = new OpenFileDialog();
        if (_textBoxLocalPath.Text.Length > 0) dialog.FileName = _textBoxLocalPath.Text;
        if (dialog.ShowDialog(this) == DialogResult.Ok)
            _textBoxLocalPath.Text = dialog.FileName;
    }
}
