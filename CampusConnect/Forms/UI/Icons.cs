using System.Drawing;
using System.Drawing.Drawing2D;

namespace CampusConnect.Forms.UI;

/// <summary>Every icon drawn by <see cref="Icons"/>.</summary>
public enum IconKind
{
    Dashboard,
    Students,
    Faculty,
    Departments,
    Facilities,
    Reservations,
    Complaints,
    Events,
    CampusMap,
    Reports,
    Lab,
    Logout,
    Calendar,
    Clock,
    Refresh,
    Close,
    Minimize,
    Maximize,
    Restore,
    Eye,
    EyeOff,
    ArrowRight,
    AlertTriangle,
    Info,
    Check,
    Shield,
    Activity,
    Database
}

/// <summary>
/// Draws crisp vector icons with GDI+ instead of bitmap files or icon fonts.
/// Icons are designed on a 24 x 24 grid and scaled to fit the requested
/// rectangle, so the same code works at any size and no extra resources are
/// needed. Every call owns (and disposes) its own pens and brushes.
/// </summary>
public static class Icons
{
    private const float GridSize = 24F;

    /// <summary>
    /// Draws one icon inside <paramref name="bounds"/>. The stroke keeps the
    /// requested visual <paramref name="thickness"/> in pixels even after
    /// the grid is scaled.
    /// </summary>
    public static void Draw(
        Graphics graphics,
        IconKind kind,
        Rectangle bounds,
        Color color,
        float thickness = 1.8F)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        GraphicsState state = graphics.Save();
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

        float size = Math.Min(bounds.Width, bounds.Height);
        float scale = size / GridSize;
        float offsetX = bounds.X + ((bounds.Width - size) / 2F);
        float offsetY = bounds.Y + ((bounds.Height - size) / 2F);

        // Draw on a fixed 24 x 24 grid and let the transform scale it.
        graphics.TranslateTransform(offsetX, offsetY);
        graphics.ScaleTransform(scale, scale);

        // A pen width is in grid units, so divide by the scale to keep the
        // visible stroke width constant in pixels.
        using Pen pen = new Pen(color, thickness / scale);
        pen.LineJoin = LineJoin.Round;
        pen.StartCap = LineCap.Round;
        pen.EndCap = LineCap.Round;
        using SolidBrush brush = new SolidBrush(color);

        DrawShape(graphics, kind, pen, brush);
        graphics.Restore(state);
    }

    private static void DrawShape(Graphics graphics, IconKind kind, Pen pen, SolidBrush brush)
    {
        switch (kind)
        {
            case IconKind.Dashboard:
                DrawRoundedBox(graphics, pen, 3.5F, 3.5F, 7.5F, 7.5F, 1.8F);
                DrawRoundedBox(graphics, pen, 13F, 3.5F, 7.5F, 7.5F, 1.8F);
                DrawRoundedBox(graphics, pen, 3.5F, 13F, 7.5F, 7.5F, 1.8F);
                DrawRoundedBox(graphics, pen, 13F, 13F, 7.5F, 7.5F, 1.8F);
                break;

            case IconKind.Students:
                DrawGraduationCap(graphics, pen);
                break;

            case IconKind.Faculty:
                DrawPerson(graphics, pen);
                break;

            case IconKind.Departments:
                DrawBank(graphics, pen);
                break;

            case IconKind.Facilities:
                DrawKey(graphics, pen);
                break;

            case IconKind.Reservations:
                DrawCalendarBase(graphics, pen);
                DrawPolyline(graphics, pen, 8.2F, 14.8F, 10.9F, 17.4F, 15.8F, 12.4F);
                break;

            case IconKind.Events:
                DrawCalendarBase(graphics, pen);
                graphics.DrawLine(pen, 12F, 12.4F, 12F, 17.6F);
                graphics.DrawLine(pen, 9.2F, 15F, 14.8F, 15F);
                break;

            case IconKind.Complaints:
                DrawSpeechBubble(graphics, pen, brush);
                break;

            case IconKind.CampusMap:
                DrawLocationPin(graphics, pen, brush);
                break;

            case IconKind.Reports:
                DrawBarChart(graphics, pen, brush);
                break;

            case IconKind.Lab:
                DrawCode(graphics, pen);
                break;

            case IconKind.Logout:
                DrawLogout(graphics, pen);
                break;

            case IconKind.Calendar:
                DrawCalendarBase(graphics, pen);
                break;

            case IconKind.Clock:
                graphics.DrawEllipse(pen, 3.5F, 3.5F, 17F, 17F);
                DrawPolyline(graphics, pen, 12F, 7.5F, 12F, 12F, 15.8F, 14.2F);
                break;

            case IconKind.Refresh:
                DrawRefresh(graphics, pen, brush);
                break;

            case IconKind.Close:
                graphics.DrawLine(pen, 6F, 6F, 18F, 18F);
                graphics.DrawLine(pen, 18F, 6F, 6F, 18F);
                break;

            case IconKind.Minimize:
                graphics.DrawLine(pen, 5F, 17F, 19F, 17F);
                break;

            case IconKind.Maximize:
                graphics.DrawRectangle(pen, 5.5F, 5.5F, 13F, 13F);
                break;

            case IconKind.Restore:
                graphics.DrawRectangle(pen, 7.5F, 5.5F, 11F, 11F);
                graphics.DrawRectangle(pen, 5.5F, 8.5F, 11F, 10F);
                break;

            case IconKind.Eye:
                DrawEye(graphics, pen);
                break;

            case IconKind.EyeOff:
                DrawEye(graphics, pen);
                graphics.DrawLine(pen, 4F, 4F, 20F, 20F);
                break;

            case IconKind.ArrowRight:
                graphics.DrawLine(pen, 4F, 12F, 19F, 12F);
                DrawPolyline(graphics, pen, 14F, 7F, 19F, 12F, 14F, 17F);
                break;

            case IconKind.AlertTriangle:
                DrawAlertTriangle(graphics, pen, brush);
                break;

            case IconKind.Info:
                graphics.DrawEllipse(pen, 3.5F, 3.5F, 17F, 17F);
                graphics.FillEllipse(brush, 11.2F, 7.4F, 1.8F, 1.8F);
                graphics.DrawLine(pen, 12F, 11F, 12F, 16.8F);
                break;

            case IconKind.Check:
                DrawPolyline(graphics, pen, 5F, 12.5F, 10F, 17.5F, 19F, 7.5F);
                break;

            case IconKind.Shield:
                DrawShield(graphics, pen);
                break;

            case IconKind.Activity:
                DrawPolyline(graphics, pen, 3F, 13F, 7F, 13F, 9.5F, 7F, 13.5F, 18F, 16F, 13F, 21F, 13F);
                break;

            case IconKind.Database:
                DrawDatabase(graphics, pen);
                break;
        }
    }

    private static void DrawRoundedBox(
        Graphics graphics,
        Pen pen,
        float x,
        float y,
        float width,
        float height,
        float radius)
    {
        using GraphicsPath path = Theme.RoundedPath(
            new Rectangle((int)x, (int)y, (int)width, (int)height),
            (int)radius);
        graphics.DrawPath(pen, path);
    }

    private static void DrawPolyline(Graphics graphics, Pen pen, params float[] coordinates)
    {
        // Coordinates arrive as x1, y1, x2, y2, ... and are joined in order.
        PointF[] points = new PointF[coordinates.Length / 2];

        for (int i = 0; i < points.Length; i++)
        {
            points[i] = new PointF(coordinates[i * 2], coordinates[(i * 2) + 1]);
        }

        if (points.Length >= 2)
        {
            graphics.DrawLines(pen, points);
        }
    }

    private static void DrawGraduationCap(Graphics graphics, Pen pen)
    {
        // Top diamond of the cap.
        PointF[] cap =
        {
            new PointF(2.5F, 9.5F),
            new PointF(12F, 4.5F),
            new PointF(21.5F, 9.5F),
            new PointF(12F, 14.5F)
        };
        graphics.DrawPolygon(pen, cap);

        // Tassel hanging from the right corner.
        graphics.DrawLine(pen, 18.2F, 11F, 18.2F, 16.2F);

        // Lower band under the cap.
        using GraphicsPath band = new GraphicsPath();
        band.AddLine(6.8F, 12.2F, 6.8F, 16.6F);
        band.AddBezier(6.8F, 16.6F, 6.8F, 19.2F, 17.2F, 19.2F, 17.2F, 16.6F);
        band.AddLine(17.2F, 16.6F, 17.2F, 12.2F);
        graphics.DrawPath(pen, band);
    }

    private static void DrawPerson(Graphics graphics, Pen pen)
    {
        // Head.
        graphics.DrawEllipse(pen, 8.8F, 4.8F, 6.4F, 6.4F);

        // Shoulders drawn as two smooth curves.
        using GraphicsPath body = new GraphicsPath();
        body.AddBezier(4.5F, 20F, 4.5F, 15.6F, 8F, 13.6F, 12F, 13.6F);
        body.AddBezier(12F, 13.6F, 16F, 13.6F, 19.5F, 15.6F, 19.5F, 20F);
        graphics.DrawPath(pen, body);
    }

    private static void DrawBank(Graphics graphics, Pen pen)
    {
        // Roof and columns.
        DrawPolyline(graphics, pen, 3F, 9F, 12F, 4F, 21F, 9F, 3F, 9F);
        graphics.DrawLine(pen, 6.5F, 11.5F, 6.5F, 17.5F);
        graphics.DrawLine(pen, 12F, 11.5F, 12F, 17.5F);
        graphics.DrawLine(pen, 17.5F, 11.5F, 17.5F, 17.5F);
        graphics.DrawLine(pen, 4.5F, 17.8F, 19.5F, 17.8F);
        graphics.DrawLine(pen, 3.5F, 20F, 20.5F, 20F);
    }

    private static void DrawKey(Graphics graphics, Pen pen)
    {
        // Key head and shaft.
        graphics.DrawEllipse(pen, 3.5F, 8F, 8F, 8F);
        graphics.DrawLine(pen, 11.5F, 12F, 21F, 12F);
        graphics.DrawLine(pen, 17F, 12F, 17F, 15.8F);
        graphics.DrawLine(pen, 20F, 12F, 20F, 14.8F);
    }

    private static void DrawCalendarBase(Graphics graphics, Pen pen)
    {
        DrawRoundedBox(graphics, pen, 4F, 5.5F, 16F, 15F, 2.5F);
        graphics.DrawLine(pen, 4F, 10.2F, 20F, 10.2F);
        graphics.DrawLine(pen, 8F, 3F, 8F, 7.2F);
        graphics.DrawLine(pen, 16F, 3F, 16F, 7.2F);
    }

    private static void DrawSpeechBubble(Graphics graphics, Pen pen, SolidBrush brush)
    {
        using GraphicsPath bubble = new GraphicsPath();
        bubble.AddArc(4F, 4.5F, 5F, 5F, 180, 90);
        bubble.AddArc(15F, 4.5F, 5F, 5F, 270, 90);
        bubble.AddArc(15F, 11.5F, 5F, 5F, 0, 90);
        bubble.AddLine(20F, 14F, 12.5F, 16.5F);
        bubble.AddLine(12.5F, 16.5F, 8.5F, 20.5F);
        bubble.AddLine(8.5F, 20.5F, 8.5F, 16.4F);
        bubble.AddArc(4F, 11.5F, 5F, 5F, 90, 90);
        bubble.CloseFigure();
        graphics.DrawPath(pen, bubble);

        // Exclamation mark inside the bubble.
        graphics.DrawLine(pen, 12F, 8F, 12F, 11.8F);
        graphics.FillEllipse(brush, 11.2F, 13.4F, 1.6F, 1.6F);
    }

    private static void DrawLocationPin(Graphics graphics, Pen pen, SolidBrush brush)
    {
        graphics.DrawEllipse(pen, 6.5F, 3F, 11F, 11F);
        DrawPolyline(graphics, pen, 7.4F, 11.4F, 12F, 21F, 16.6F, 11.4F);
        graphics.FillEllipse(brush, 9.9F, 6.4F, 4.2F, 4.2F);
    }

    private static void DrawBarChart(Graphics graphics, Pen pen, SolidBrush brush)
    {
        // Three filled bars and a baseline.
        DrawFilledBar(graphics, brush, 5, 13, 4, 7);
        DrawFilledBar(graphics, brush, 10, 7, 4, 13);
        DrawFilledBar(graphics, brush, 15, 10, 4, 10);
        graphics.DrawLine(pen, 3.5F, 20.5F, 20.5F, 20.5F);
    }

    private static void DrawFilledBar(Graphics graphics, SolidBrush brush, int x, int y, int width, int height)
    {
        using GraphicsPath path = Theme.RoundedPath(new Rectangle(x, y, width, height), 1);
        graphics.FillPath(brush, path);
    }

    private static void DrawCode(Graphics graphics, Pen pen)
    {
        DrawPolyline(graphics, pen, 9F, 7.5F, 4.5F, 12F, 9F, 16.5F);
        DrawPolyline(graphics, pen, 15F, 7.5F, 19.5F, 12F, 15F, 16.5F);
        graphics.DrawLine(pen, 13.2F, 5.5F, 10.8F, 18.5F);
    }

    private static void DrawLogout(Graphics graphics, Pen pen)
    {
        DrawPolyline(graphics, pen, 10F, 4F, 5F, 4F, 5F, 20F, 10F, 20F);
        graphics.DrawLine(pen, 10F, 12F, 20F, 12F);
        DrawPolyline(graphics, pen, 16F, 8F, 20F, 12F, 16F, 16F);
    }

    private static void DrawRefresh(Graphics graphics, Pen pen, SolidBrush brush)
    {
        // Open circular arrow with a filled arrow head at the top-right.
        graphics.DrawArc(pen, 4F, 4F, 16F, 16F, 45F, 270F);
        PointF[] arrowHead =
        {
            new PointF(20F, 7.2F),
            new PointF(13.8F, 6.4F),
            new PointF(18.4F, 12.4F)
        };
        graphics.FillPolygon(brush, arrowHead);
    }

    private static void DrawEye(Graphics graphics, Pen pen)
    {
        using GraphicsPath eye = new GraphicsPath();
        eye.AddBezier(2.5F, 12F, 6F, 6.4F, 18F, 6.4F, 21.5F, 12F);
        eye.AddBezier(21.5F, 12F, 18F, 17.6F, 6F, 17.6F, 2.5F, 12F);
        graphics.DrawPath(pen, eye);
        graphics.DrawEllipse(pen, 9F, 9F, 6F, 6F);
    }

    private static void DrawAlertTriangle(Graphics graphics, Pen pen, SolidBrush brush)
    {
        PointF[] triangle =
        {
            new PointF(12F, 3.5F),
            new PointF(21F, 19.5F),
            new PointF(3F, 19.5F)
        };
        graphics.DrawPolygon(pen, triangle);
        graphics.DrawLine(pen, 12F, 9.5F, 12F, 14.4F);
        graphics.FillEllipse(brush, 11.2F, 16.2F, 1.6F, 1.6F);
    }

    private static void DrawShield(Graphics graphics, Pen pen)
    {
        using GraphicsPath shield = new GraphicsPath();
        shield.AddLine(12F, 3F, 20F, 6.2F);
        shield.AddLine(20F, 6.2F, 20F, 11.5F);
        shield.AddBezier(20F, 11.5F, 20F, 16.5F, 16.2F, 19.8F, 12F, 21F);
        shield.AddBezier(12F, 21F, 7.8F, 19.8F, 4F, 16.5F, 4F, 11.5F);
        shield.AddLine(4F, 11.5F, 4F, 6.2F);
        shield.CloseFigure();
        graphics.DrawPath(pen, shield);
        DrawPolyline(graphics, pen, 8.4F, 12F, 11.2F, 14.7F, 15.8F, 9.6F);
    }

    private static void DrawDatabase(Graphics graphics, Pen pen)
    {
        graphics.DrawEllipse(pen, 4F, 4F, 16F, 6F);
        graphics.DrawLine(pen, 4F, 7F, 4F, 17F);
        graphics.DrawLine(pen, 20F, 7F, 20F, 17F);
        graphics.DrawArc(pen, 4F, 9F, 16F, 6F, 0F, 180F);
        graphics.DrawArc(pen, 4F, 14F, 16F, 6F, 0F, 180F);
    }
}
