// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

using NanoByte.Common.Info;
using ZeroInstall.Store.Trust;

namespace ZeroInstall.Publish.EtoForms;

/// <summary>
/// The welcome window for the Zero Install Publishing Tools.
/// </summary>
internal class WelcomeForm : Form
{
    private readonly IOpenPgp _openPgp;

    /// <summary>
    /// Creates a new welcome form.
    /// </summary>
    /// <param name="openPgp">The OpenPGP-compatible system used to create signatures.</param>
    public WelcomeForm(IOpenPgp openPgp)
    {
        _openPgp = openPgp ?? throw new ArgumentNullException(nameof(openPgp));

        Title = "0publish-gui";
        Icon = Images.AppIcon;
        Resizable = false;
        Maximizable = false;
        Padding = 15;

        var font = SystemFonts.Default(12);

        Button BuildButton(string text, Image image, Action onClick)
        {
            var button = new Button {Text = text, Image = image, ImagePosition = ButtonImagePosition.Above, Font = font, Size = new(160, 52)};
            button.Click += delegate { onClick(); };
            return button;
        }

        Label BuildLabel(string text) => new() {Text = text, Font = font, Wrap = WrapMode.Word, Size = new(160, 85)};

        Content = VerticalStack(10,
            new Label
            {
                Text = "Zero Install uses \"feeds\", XML files on the internet, to describe applications and libraries and how to download them.",
                Font = font,
                Wrap = WrapMode.Word,
                Size = new(500, 60)
            },
            new TableLayout
            {
                Spacing = new(10, 5),
                Rows =
                {
                    new TableRow(
                        BuildButton("&New Empty Feed", Images.New, () => SwitchToMain(new FeedEditing())),
                        BuildButton("New &Feed (Wizard)", Images.NewWizard, NewWizard),
                        BuildButton("&Open Feed", Images.Open, Open)),
                    new TableRow(
                        BuildLabel("Create a blank feed to be filled manually. For advanced users."),
                        BuildLabel("Create a feed for an application step by step."),
                        BuildLabel("Open an existing feed for modification."))
                }
            },
            new Label {Text = "v" + AppInfo.CurrentLibrary.Version, TextAlignment = TextAlignment.Right});

        LoadComplete += delegate { this.CenterOnScreen(); };
    }

    private void NewWizard()
    {
        var result = NewFeedWizard.Run(_openPgp, this);
        if (result != null) SwitchToMain(new FeedEditing(result));
    }

    private void Open()
    {
        try
        {
            SwitchToMain(MainForm.OpenFeed(this));
        }
        catch (OperationCanceledException)
        {}
    }

    private void SwitchToMain(FeedEditing feedEditing)
    {
        var form = new MainForm(feedEditing, _openPgp);
        Application.Instance.MainForm = form; // Keep the application running after this window is closed
        form.Show();
        Close();
    }
}
