// Copyright Bastian Eicher et al.
// Licensed under the GNU Lesser Public License

using NanoByte.Common.Native;
using NanoByte.Common.Net;
using ZeroInstall.Store.Trust;

namespace ZeroInstall.Publish.EtoForms;

/// <summary>
/// Launches an Eto.Forms-based editor for Zero Install feed XMLs.
/// </summary>
public static class Program
{
    /// <summary>
    /// The main entry point for the application.
    /// </summary>
    [STAThread] // Required for WinForms
    private static void Main(string[] args)
    {
        NetUtils.ApplyProxy();
        ServicePointManager.DefaultConnectionLimit = 16;

        WindowsUtils.SetCurrentProcessAppID("ZeroInstall.Publishing");
        using var app = new Application(new Eto.WinForms.Platform().ApplyNanoByte());
        TextEditorFactory.Default = () => new WinFormsTextEditor();
        ErrorReportForm.SetupMonitoring(new Uri("https://0install.de/error-report/"), app);

        var openPgp = OpenPgp.Signing();

        if (args.Length == 0) app.Run(new WelcomeForm(openPgp));
        else
        {
            try
            {
                var files = Paths.ResolveFiles(args, "*.xml");
                if (files.Count == 1)
                {
                    string path = files.First().FullName;
                    app.Run(new MainForm(FeedEditing.Load(path), openPgp));
                }
                else app.Run(new MassSignForm(files, openPgp));
            }
            #region Error handling
            catch (Exception ex) when (ex is ArgumentException or IOException or InvalidDataException)
            {
                Msg.Inform(null, ex.GetMessageWithInner(), MsgSeverity.Warn);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException)
            {
                Msg.Inform(null, ex.GetMessageWithInner(), MsgSeverity.Error);
            }
            #endregion
        }
    }
}
