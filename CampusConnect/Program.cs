using System.IO;
using System.Windows.Forms;
using CampusConnect.DataAccess;
using CampusConnect.Forms;
using CampusConnect.Services;
using CampusConnect.Utilities;

namespace CampusConnect;

internal static class Program
{
    /// <summary>
    /// Application entry point.
    ///
    /// Startup loads every .txt data file, creates the authentication service and
    /// opens the login form. A missing file is created automatically; a broken
    /// file is reported in the status area and the remaining files still load.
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
            // show the exact error on the login form instead of crashing.
            store = new CampusDataStore(dataFolder);
            loadError = exception.Message;
        }

        AuthenticationService authenticationService = new AuthenticationService(store);
        AuthorizationService authorizationService = new AuthorizationService();
        DashboardService dashboardService = new DashboardService(store, authorizationService);
        StudentService studentService = new StudentService(store, authorizationService);
        FacultyService facultyService = new FacultyService(store, authorizationService);
        DepartmentService departmentService = new DepartmentService(store, authorizationService);
        FacilityService facilityService = new FacilityService(store, authorizationService);
        ReservationService reservationService = new ReservationService(store, authorizationService);
        ComplaintService complaintService = new ComplaintService(store, authorizationService);
        LoginForm loginForm = new LoginForm(
            authenticationService,
            dashboardService,
            studentService,
            facultyService,
            departmentService,
            facilityService,
            reservationService,
            complaintService);
        loginForm.ShowStartupStatus(loadError, store.Warnings);

        Application.Run(loginForm);
    }
}
