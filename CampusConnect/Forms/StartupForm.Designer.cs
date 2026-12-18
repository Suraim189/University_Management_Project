#nullable enable

using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace CampusConnect.Forms;

partial class StartupForm
{
    private IContainer? components = null;
    private Label? _titleLabel;
    private Label? _subtitleLabel;
    private Label? _phaseLabel;
    private Label? _dataLabel;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components is not null)
        {
            components.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        _titleLabel = new Label();
        _subtitleLabel = new Label();
        _phaseLabel = new Label();
        _dataLabel = new Label();
        SuspendLayout();

        _titleLabel.AutoSize = true;
        _titleLabel.Font = new Font("Segoe UI Semibold", 24F, FontStyle.Bold);
        _titleLabel.Location = new Point(48, 84);
        _titleLabel.Name = "_titleLabel";
        _titleLabel.Size = new Size(253, 45);
        _titleLabel.TabIndex = 0;
        _titleLabel.Text = "CampusConnect";

        _subtitleLabel.AutoSize = true;
        _subtitleLabel.Font = new Font("Segoe UI", 11F);
        _subtitleLabel.ForeColor = Color.FromArgb(80, 80, 80);
        _subtitleLabel.Location = new Point(52, 136);
        _subtitleLabel.Name = "_subtitleLabel";
        _subtitleLabel.Size = new Size(351, 20);
        _subtitleLabel.TabIndex = 1;
        _subtitleLabel.Text = "Smart Campus Management && Navigation System";

        _phaseLabel.AutoSize = true;
        _phaseLabel.Font = new Font("Segoe UI", 9F);
        _phaseLabel.ForeColor = Color.FromArgb(120, 120, 120);
        _phaseLabel.Location = new Point(52, 180);
        _phaseLabel.Name = "_phaseLabel";
        _phaseLabel.Size = new Size(199, 15);
        _phaseLabel.TabIndex = 2;
        _phaseLabel.Text = "Phase 1 — solution skeleton is running";

        _dataLabel.AutoSize = false;
        _dataLabel.Font = new Font("Segoe UI", 9F);
        _dataLabel.ForeColor = Color.FromArgb(60, 60, 60);
        _dataLabel.Location = new Point(52, 210);
        _dataLabel.Name = "_dataLabel";
        _dataLabel.Size = new Size(616, 40);
        _dataLabel.TabIndex = 3;
        _dataLabel.Text = "Loading data files...";

        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.White;
        ClientSize = new Size(720, 420);
        Controls.Add(_dataLabel);
        Controls.Add(_phaseLabel);
        Controls.Add(_subtitleLabel);
        Controls.Add(_titleLabel);
        Name = "StartupForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "CampusConnect";
        ResumeLayout(false);
        PerformLayout();
    }
}
