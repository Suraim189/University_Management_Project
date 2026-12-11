using System.Windows.Forms;
using CampusConnect.Forms;

namespace CampusConnect;

internal static class Program
{
    /// <summary>
    /// Application entry point. Phase 1 intentionally opens a blank startup form;
    /// Phase 5 replaces this with the login form and dashboard shell.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new StartupForm());
    }
}
