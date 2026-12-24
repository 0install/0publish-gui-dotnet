// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

namespace ZeroInstall.Publish.EtoForms;

/// <summary>
/// Provides access to embedded images.
/// </summary>
internal static class Images
{
    public static readonly Eto.Drawing.Icon AppIcon = Eto.Drawing.Icon.FromResource("icon.ico", typeof(Images));

    public static readonly Bitmap
        New = Load("NewButton.png"),
        NewWizard = Load("NewWizardButton.png"),
        Open = Load("OpenButton.png"),
        Save = Load("SaveButton.png"),
        Undo = Load("UndoButton.png"),
        Redo = Load("RedoButton.png");

    private static Bitmap Load(string name) => Bitmap.FromResource(name, typeof(Images));
}
