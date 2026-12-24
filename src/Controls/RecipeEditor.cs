// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

namespace ZeroInstall.Publish.EtoForms.Controls;

/// <summary>
/// Edits <see cref="Recipe"/> instances.
/// </summary>
public class RecipeEditor : RetrievalMethodEditor<Recipe>
{
    /// <inheritdoc/>
    protected override void UpdateHint()
    {
        if (Target!.Steps.OfType<DownloadRetrievalMethod>().Any(x => x.Size == 0)) ShowUpdateHint(Resources.SizeMissing);
        else base.UpdateHint();
    }
}
