// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

using System.Diagnostics;
using NanoByte.Common.Threading;
using ZeroInstall.Store.Trust;

namespace ZeroInstall.Publish.EtoForms;

/// <summary>
/// Helps the user generate new OpenPGP keys.
/// </summary>
internal static class KeyGenerator
{
    /// <summary>
    /// Launches an interactive process for generating a new key.
    /// </summary>
    /// <param name="owner">The window this is launched from.</param>
    /// <param name="onDone">Called on the UI thread once the process has finished, unless the <paramref name="owner"/> has been closed by then.</param>
    public static void Launch(Window owner, Action onDone)
    {
        Process process;
        try
        {
            process = GnuPG.GenerateKey();
        }
        #region Error handling
        catch (IOException ex)
        {
            Log.Error("Failed to generate GnuPG key", ex);
            Msg.Inform(owner, ex.GetMessageWithInner(), MsgSeverity.Error);
            return;
        }
        #endregion

        ThreadUtils.StartBackground(() =>
        {
            process.WaitForExit();
            Application.Instance.AsyncInvoke(() =>
            {
                if (owner is {IsDisposed: false, Loaded: true}) onDone();
            });
        }, name: "WaitForOpenPgp");
    }
}
