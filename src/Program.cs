using System;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using System.Text;
using System.IO;

namespace Lilac
{
    internal sealed class Program
    {
        internal static uint Wake = 0;
        [STAThread]
        internal static int Main(string[] args)
        {
            try
            {
                Velopack.VelopackApp.Build()
                    .SetAutoApplyOnStartup(false)
                    .OnBeforeUninstallFastCallback(_ => Startup.OnUninstall())
                    .Run();
                Wake = Desk.RegisterWindowMessage("Lilac.GPT.Window.Show.v1.2.95008");
                bool mine;
                using (var mutex = new Mutex(true, @"Local\Lilac.WhiteDragon.F85F48C", out mine))
                {
                    if (!mine)
                    {
                        if (Wake != 0)
                            Desk.PostMessage(new IntPtr(0xffff), Wake, IntPtr.Zero, IntPtr.Zero);
                        return 0;
                    }
                    var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
                    var window = new Companion(Prefs.Load(), false);
                    app.MainWindow = window;
                    return app.Run(window);
                }
            }
            catch (Exception e)
            {
                string err = String.IsNullOrEmpty(e.Message) ? "请重新打开程序。" : e.GetBaseException().Message;
                try
                {
                    File.WriteAllText(Desk.Local("last-error.txt"), e.ToString(), Encoding.UTF8);
                }
                catch { }
                MessageBox.Show("打开桌宠时遇到了问题。\n" + err, "GPT小姐", MessageBoxButton.OK, MessageBoxImage.Warning);
                return 1;
            }
        }
    }
}
