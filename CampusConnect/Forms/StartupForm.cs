using System.Drawing;
using CampusConnect.DataAccess;

namespace CampusConnect.Forms;

/// <summary>
/// Temporary startup window for the early phases. It proves the solution
/// builds, launches and (from Phase 4) loads the .txt data files.
/// </summary>
public partial class StartupForm : Form
{
    public StartupForm()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Shows a short storage summary on the startup form.
    /// The form never touches files itself; Program passes the loaded store in.
    /// </summary>
    public void ShowDataSummary(CampusDataStore store, string? loadError)
    {
        _phaseLabel!.Text = "Phase 4 — Text file storage and startup loading are ready";

        if (loadError is not null)
        {
            _dataLabel!.ForeColor = Color.Firebrick;
            _dataLabel.Text = "Data could not be loaded: " + loadError;
            return;
        }

        _dataLabel!.Text = store.LastLoadSummary;

        if (store.Warnings.Length > 0)
        {
            _dataLabel.ForeColor = Color.DarkOrange;
        }
    }
}
