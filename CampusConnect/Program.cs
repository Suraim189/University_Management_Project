using System.IO;
using System.Windows.Forms;
using CampusConnect.DataAccess;
using CampusConnect.Forms;
using CampusConnect.Utilities;

namespace CampusConnect;

internal static class Program
{
    /// <summary>
    /// Application entry point.
    ///
    /// Phase 4 loads every CSV file before the first form opens. If a file is
    /// missing, the store creates it. If a file is broken, the error is shown
    /// on the startup form and the application still opens with the good data.
    /// Phase 5 will replace the startup form with the login form.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        string dataFolder = Path.Combine(AppContext.BaseDirectory, "Data");

        CampusDataStore store;
        string? loadError = null;

        try
        {
            store = CampusDataStore.Load(dataFolder);
        }
        catch (StorageException exception)
        {
            // The folder itself could not be created or read. Start empty and
            // show the exact error instead of crashing on launch.
            store = new CampusDataStore(dataFolder);
            loadError = exception.Message;
        }

        StartupForm form = new StartupForm();
        form.ShowDataSummary(store, loadError);

        Application.Run(form);
    }
}
