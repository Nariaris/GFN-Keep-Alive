using GFNKeepAlive.UI;

namespace GFNKeepAlive;

internal static class Program
{
    private const string MutexName = "Local\\GFNKeepAlive_SingleInstance";

    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, MutexName, out bool owned);
        if (!owned)
        {
            MessageBox.Show(
                "GFN KeepAlive is already running. Check the taskbar or system tray.",
                "GFN KeepAlive",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
