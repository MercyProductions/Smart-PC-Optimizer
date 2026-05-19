using System.Windows;
using System.Windows.Media;

namespace AegisSmartOptimizer.Controls;

public sealed class HealthScoreRing : FrameworkElement
{
    public static readonly DependencyProperty ScoreProperty =
        DependencyProperty.Register(nameof(Score), typeof(double), typeof(HealthScoreRing), new FrameworkPropertyMetadata(92d, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty CaptionProperty =
        DependencyProperty.Register(nameof(Caption), typeof(string), typeof(HealthScoreRing), new FrameworkPropertyMetadata("Healthy", FrameworkPropertyMetadataOptions.AffectsRender));

    public double Score
    {
        get => (double)GetValue(ScoreProperty);
        set => SetValue(ScoreProperty, value);
    }

    public string Caption
    {
        get => (string)GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var size = Math.Min(double.IsInfinity(availableSize.Width) ? 240 : availableSize.Width, double.IsInfinity(availableSize.Height) ? 240 : availableSize.Height);
        return new Size(size, size);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var size = Math.Min(ActualWidth, ActualHeight);
        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        var radius = Math.Max(8, size / 2 - 18);
        var score = Math.Clamp(Score, 0, 100);
        var startAngle = -90d;
        var endAngle = startAngle + 360d * score / 100d;

        var trackPen = new Pen(new SolidColorBrush(Color.FromRgb(31, 42, 56)), 12)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        drawingContext.DrawEllipse(new SolidColorBrush(Color.FromRgb(7, 12, 18)), trackPen, center, radius, radius);

        var glowPen = new Pen(new SolidColorBrush(Color.FromArgb(80, 77, 163, 255)), 18)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        drawingContext.DrawGeometry(null, glowPen, Arc(center, radius, startAngle, endAngle));

        var ringBrush = new LinearGradientBrush(
            Color.FromRgb(77, 163, 255),
            Color.FromRgb(88, 230, 255),
            32);
        var ringPen = new Pen(ringBrush, 12)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        drawingContext.DrawGeometry(null, ringPen, Arc(center, radius, startAngle, endAngle));

        var percent = new FormattedText(
            $"{score:0}%",
            System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI Variable, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
            Math.Max(28, size * 0.21),
            new SolidColorBrush(Color.FromRgb(245, 247, 250)),
            VisualTreeHelper.GetDpi(this).PixelsPerDip);
        drawingContext.DrawText(percent, new Point(center.X - percent.Width / 2, center.Y - percent.Height * 0.66));

        var caption = new FormattedText(
            Caption.ToUpperInvariant(),
            System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI Variable, Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
            Math.Max(11, size * 0.058),
            new SolidColorBrush(Color.FromRgb(200, 210, 224)),
            VisualTreeHelper.GetDpi(this).PixelsPerDip);
        drawingContext.DrawText(caption, new Point(center.X - caption.Width / 2, center.Y + percent.Height * 0.18));
    }

    private static StreamGeometry Arc(Point center, double radius, double startAngle, double endAngle)
    {
        var start = PointOnCircle(center, radius, startAngle);
        var end = PointOnCircle(center, radius, endAngle);
        var largeArc = endAngle - startAngle > 180;
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(start, false, false);
            context.ArcTo(end, new Size(radius, radius), 0, largeArc, SweepDirection.Clockwise, true, false);
        }

        geometry.Freeze();
        return geometry;
    }

    private static Point PointOnCircle(Point center, double radius, double angle)
    {
        var radians = Math.PI * angle / 180d;
        return new Point(center.X + radius * Math.Cos(radians), center.Y + radius * Math.Sin(radians));
    }
}
