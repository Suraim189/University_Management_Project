using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CampusConnect.Forms.UI;

/// <summary>
/// Central visual language for CampusConnect: colours, fonts, spacing and
/// small GDI+ helpers. Every custom-painted control reads its colours and
/// fonts from here so the whole application looks consistent.
///
/// This class belongs to the presentation layer only. It never touches
/// models, services or data files.
/// </summary>
public static class Theme
{
    // Brand and accent colours.
    public static readonly Color NavyDark = Color.FromArgb(10, 22, 43);
    public static readonly Color Navy = Color.FromArgb(15, 33, 62);
    public static readonly Color NavyLight = Color.FromArgb(28, 56, 100);
    public static readonly Color Accent = Color.FromArgb(46, 107, 230);
    public static readonly Color AccentHover = Color.FromArgb(36, 92, 207);
    public static readonly Color AccentPressed = Color.FromArgb(28, 76, 176);
    public static readonly Color AccentSoft = Color.FromArgb(232, 240, 255);
    public static readonly Color Gold = Color.FromArgb(216, 168, 84);

    // Surfaces and borders.
    public static readonly Color Canvas = Color.FromArgb(243, 246, 251);
    public static readonly Color Surface = Color.White;
    public static readonly Color SurfaceMuted = Color.FromArgb(248, 250, 253);
    public static readonly Color Border = Color.FromArgb(224, 231, 241);
    public static readonly Color BorderStrong = Color.FromArgb(198, 210, 228);

    // Text colours.
    public static readonly Color TextPrimary = Color.FromArgb(22, 35, 58);
    public static readonly Color TextSecondary = Color.FromArgb(102, 115, 139);
    public static readonly Color TextMuted = Color.FromArgb(148, 161, 184);
    public static readonly Color SidebarText = Color.FromArgb(198, 211, 231);
    public static readonly Color SidebarMuted = Color.FromArgb(143, 166, 200);

    // Status colours.
    public static readonly Color Success = Color.FromArgb(31, 157, 99);
    public static readonly Color Warning = Color.FromArgb(217, 138, 30);
    public static readonly Color Danger = Color.FromArgb(214, 69, 69);
    public static readonly Color Info = Color.FromArgb(46, 107, 230);

    // Shared fonts. They live for the whole process and are never disposed,
    // which is the usual WinForms pattern for application-wide fonts.
    public static readonly Font FontDisplay = new Font("Segoe UI Semibold", 24F);
    public static readonly Font FontBannerTitle = new Font("Segoe UI Semibold", 18F);
    public static readonly Font FontBrand = new Font("Segoe UI Semibold", 18F);
    public static readonly Font FontTitle = new Font("Segoe UI Semibold", 15F);
    public static readonly Font FontHeading = new Font("Segoe UI Semibold", 12F);
    public static readonly Font FontSubheading = new Font("Segoe UI Semibold", 10F);
    public static readonly Font FontBody = new Font("Segoe UI", 10F);
    public static readonly Font FontBodyBold = new Font("Segoe UI Semibold", 10F);
    public static readonly Font FontSmall = new Font("Segoe UI", 9F);
    public static readonly Font FontSmallBold = new Font("Segoe UI Semibold", 9F);
    public static readonly Font FontCompactBold = new Font("Segoe UI Semibold", 8.25F);
    public static readonly Font FontTiny = new Font("Segoe UI", 8.25F);
    public static readonly Font FontStat = new Font("Segoe UI Semibold", 20F);

    // Layout constants used by the shells and controls.
    public const int RadiusSmall = 8;
    public const int RadiusMedium = 12;
    public const int RadiusLarge = 18;
    public const int SidebarWidth = 256;
    public const int HeaderHeight = 78;
    public const int FooterHeight = 34;
    public const int PagePadding = 28;

    /// <summary>
    /// Builds a rounded rectangle path. The radius is clamped so a radius
    /// larger than the rectangle can never produce an invalid arc.
    /// </summary>
    public static GraphicsPath RoundedPath(Rectangle bounds, int radius)
    {
        GraphicsPath path = new GraphicsPath();

        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return path;
        }

        int safeRadius = Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2);

        if (safeRadius <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        int diameter = safeRadius * 2;

        // Four quarter-circle arcs joined by straight edges.
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();

        return path;
    }

    /// <summary>Fills a rounded rectangle with a solid colour.</summary>
    public static void FillRoundedRectangle(Graphics graphics, Rectangle bounds, int radius, Color color)
    {
        using GraphicsPath path = RoundedPath(bounds, radius);
        using SolidBrush brush = new SolidBrush(color);
        graphics.FillPath(brush, path);
    }

    /// <summary>Draws the outline of a rounded rectangle.</summary>
    public static void DrawRoundedRectangle(
        Graphics graphics,
        Rectangle bounds,
        int radius,
        Color color,
        float width)
    {
        using GraphicsPath path = RoundedPath(bounds, radius);
        using Pen pen = new Pen(color, width);
        graphics.DrawPath(pen, path);
    }

    /// <summary>Fills a rounded rectangle with a two-colour linear gradient.</summary>
    public static void FillRoundedGradient(
        Graphics graphics,
        Rectangle bounds,
        int radius,
        Color startColor,
        Color endColor,
        LinearGradientMode mode)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        using GraphicsPath path = RoundedPath(bounds, radius);
        using LinearGradientBrush brush = new LinearGradientBrush(bounds, startColor, endColor, mode);
        graphics.FillPath(brush, path);
    }

    /// <summary>
    /// Draws a soft drop shadow around a rounded rectangle. The caller leaves
    /// enough space around the rectangle so the shadow is not clipped.
    /// </summary>
    public static void DrawShadow(Graphics graphics, Rectangle bounds, int radius, int layers)
    {
        for (int layer = layers; layer >= 1; layer--)
        {
            int alpha = 5 + ((layers - layer) * 4);
            Rectangle shadowBounds = new Rectangle(
                bounds.X - layer,
                bounds.Y + (layer / 2),
                bounds.Width + (layer * 2),
                bounds.Height + layer);

            using GraphicsPath path = RoundedPath(shadowBounds, radius + layer);
            using SolidBrush brush = new SolidBrush(Color.FromArgb(alpha, 15, 33, 62));
            graphics.FillPath(brush, path);
        }
    }

    /// <summary>Returns a colour with a new alpha (transparency) value.</summary>
    public static Color WithAlpha(Color color, int alpha)
    {
        int safeAlpha = Math.Clamp(alpha, 0, 255);
        return Color.FromArgb(safeAlpha, color.R, color.G, color.B);
    }

    /// <summary>Mixes two colours; amount 0 returns first, amount 1 returns second.</summary>
    public static Color Blend(Color first, Color second, double amount)
    {
        double clamped = Math.Clamp(amount, 0.0, 1.0);
        int red = (int)Math.Round(first.R + ((second.R - first.R) * clamped));
        int green = (int)Math.Round(first.G + ((second.G - first.G) * clamped));
        int blue = (int)Math.Round(first.B + ((second.B - first.B) * clamped));
        int alpha = (int)Math.Round(first.A + ((second.A - first.A) * clamped));
        return Color.FromArgb(alpha, red, green, blue);
    }

    /// <summary>
    /// Clips a control to rounded corners. The old region is disposed after
    /// the new one is assigned so the handle does not leak on every resize.
    /// </summary>
    public static void ApplyRoundedRegion(Control control, int radius)
    {
        if (control.Width <= 0 || control.Height <= 0)
        {
            return;
        }

        using GraphicsPath path = RoundedPath(new Rectangle(0, 0, control.Width, control.Height), radius);
        Region newRegion = new Region(path);
        Region? oldRegion = control.Region;
        control.Region = newRegion;
        oldRegion?.Dispose();
    }

    /// <summary>
    /// Turns "Suraim Ahmad" into "SA" for avatar badges. Words shorter than
    /// two letters produce a single-character badge.
    /// </summary>
    public static string GetInitials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "?";
        }

        string[] words = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (words.Length == 0)
        {
            return "?";
        }

        if (words.Length == 1)
        {
            string single = words[0];
            return single.Substring(0, Math.Min(2, single.Length)).ToUpperInvariant();
        }

        string firstLetter = words[0].Substring(0, 1);
        string lastLetter = words[words.Length - 1].Substring(0, 1);
        return (firstLetter + lastLetter).ToUpperInvariant();
    }
}
