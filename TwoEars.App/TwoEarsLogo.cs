using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace TwoEars.App;

internal sealed class TwoEarsLogo : Control
{
    private const float DesignSize = 46f;
    private static readonly Color Blue = Color.FromArgb(12, 102, 228);

    public TwoEarsLogo()
    {
        Size = new Size(46, 46);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        SetStyle(ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        DrawMark(e.Graphics, ClientRectangle);
    }

    public static Icon CreateWindowIcon(int size = 32)
    {
        using var bitmap = new Bitmap(size, size);
        using (var graphics = Graphics.FromImage(bitmap))
            DrawMark(graphics, new Rectangle(0, 0, size, size));

        var handle = bitmap.GetHicon();
        try
        {
            return (Icon)Icon.FromHandle(handle).Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    private static void DrawMark(Graphics graphics, Rectangle bounds)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return;

        var state = graphics.Save();
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TranslateTransform(bounds.Left, bounds.Top);
        graphics.ScaleTransform(bounds.Width / DesignSize, bounds.Height / DesignSize);

        using (var background = RoundedRectangle(new Rectangle(0, 0, 46, 46), 10))
        using (var fill = new SolidBrush(Blue))
            graphics.FillPath(fill, background);

        using var line = new Pen(Color.White, 2.8f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        graphics.DrawArc(line, new Rectangle(9, 6, 28, 31), 198, 144);

        using (var leftCup = RoundedRectangle(new Rectangle(7, 22, 8, 13), 3))
        using (var fill = new SolidBrush(Color.White))
            graphics.FillPath(fill, leftCup);
        using (var rightCup = RoundedRectangle(new Rectangle(31, 22, 8, 13), 3))
        using (var fill = new SolidBrush(Color.White))
            graphics.FillPath(fill, rightCup);

        graphics.Restore(state);
    }

    private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
    {
        var diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr handle);
}
