using System.Windows;
using System.Windows.Media;

namespace ED_MCN.Views;

/// <summary>Draws the icon of a station type, as named by Spansh, or nothing when the type has none.</summary>
public sealed class StationIcon : FrameworkElement
{
    // Same drawings as Assets/Stations, on a 24x24 grid.
    private static readonly Geometry Coriolis = Parse(
        "M12 1L22 2L23 12L22 22L12 23L2 22L1 12L2 2ZM12 1.75L22.25 12L12 22.25L1.75 12ZM9 12h6");
    private static readonly Geometry Dodec = Parse(
        "M12 1L18.47 3.1L22.46 8.6L22.46 15.4L18.47 20.9L12 23L5.53 20.9L1.54 15.4L1.54 8.6L5.53 3.1ZM12 6L17.71 10.15L15.53 16.85L8.47 16.85L6.29 10.15ZM12 6L12 1M17.71 10.15L22.46 8.6M15.53 16.85L18.47 20.9M8.47 16.85L5.53 20.9M6.29 10.15L1.54 8.6M9.5 12h5");
    private static readonly Geometry Orbis = Parse(
        "M1 12a11 11 0 1 0 22 0a11 11 0 1 0 -22 0ZM7.25 12a4.75 4.75 0 1 0 9.5 0a4.75 4.75 0 1 0 -9.5 0ZM12 7.25L12 1M16.11 14.38L21.53 17.5M7.89 14.38L2.47 17.5M9.5 12h5");
    private static readonly Geometry Ocellus = Parse(
        "M1 12a11 11 0 1 0 22 0a11 11 0 1 0 -22 0ZM6.5 12a5.5 5.5 0 1 0 11 0a5.5 5.5 0 1 0 -11 0ZM9 12h6");
    private static readonly Geometry Asteroid = Parse(
        "M9 2.9L16.8 5L19.9 6.3L22.9 12L21.3 16.9L16.5 18.9L11 21.1L6.9 19.8L3 12.5L2.6 6.6L4.2 3.6ZM7.7 11.8a4.5 4.5 0 1 0 9 0a4.5 4.5 0 1 0 -9 0ZM10.3 11.3l3.8 1M1.2 19.6l2-.8 1.3 1.4-1 2-2.2.3ZM19 1.9l.9-.2.1.7-.9.2Z");
    private static readonly Geometry Outpost = Parse(
        "M3.75 9.25h1.5v3.5h-1.5ZM7.5 9.25h1.5v3.5h-1.5ZM11.25 9.25h1.5v3.5h-1.5ZM3 11H15M15.75 9H20.5V19.5H18.5L15.75 17ZM18 9V1M15.75 3.75H20.25M20.5 19V23");
    private static readonly Geometry Megaship = Parse(
        "M4.2 2.5H19.8L22.8 7.6L14.9 21.5H9.1L1.2 7.6ZM7.75 10.25a4.25 4.25 0 1 0 8.5 0a4.25 4.25 0 1 0 -8.5 0ZM10 10.25h4");
    private static readonly Geometry Carrier = Parse(
        "M8.7 1H15.3L22.8 16.3L18.2 23H14.3L13.25 21.25H10.75L9.7 23H5.8L1.2 16.3ZM7.25 13a4.75 4.75 0 1 0 9.5 0a4.75 4.75 0 1 0 -9.5 0ZM9.5 13h5");
    private static readonly Geometry Port = Parse(
        "M1 20.5H23M7 16V3.75H13V12.5M7 7.25h3.25M7 10.5h3.25M3.5 20.5V16H11.25V20.5M11.25 16V12.5H20.5V20.5M17 16.5h3.5");
    private static readonly Geometry SiteOrbital = Parse(
        "M23 12A11 11 0 1 1 12 1M16.6 2L19.8 4.2M21 6L22.2 8.3M7.25 12a4.75 4.75 0 1 0 9.5 0a4.75 4.75 0 1 0 -9.5 0ZM16.11 14.38L21.53 17.5M7.89 14.38L2.47 17.5M9.5 12h5");
    private static readonly Geometry SitePlanetary = Parse(
        "M1 20.5H23M3.5 20.5V16H11.25V20.5M7 16V3.75H9.5M7 7.25h3.25M7 10.5h3.25M11.75 3.75H13V5.5M13 7.75V10.25M11.25 16V12.5H15M17.25 12.5H19.25M20.5 14V16M20.5 18V20.5");
    private static readonly Geometry Settlement = Parse(
        "M1 19H23M3.25 19V11.5H12.5V19M12.5 13.25H21V19M15.75 13V8.5M19.25 13V4.5");

    private const double GridSize = 24;
    private const double StrokeThickness = 1.5;

    public static readonly DependencyProperty StationTypeProperty = DependencyProperty.Register(
        nameof(StationType), typeof(string), typeof(StationIcon),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnStationTypeChanged));

    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke), typeof(Brush), typeof(StationIcon),
        new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size), typeof(double), typeof(StationIcon),
        new FrameworkPropertyMetadata(18d,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public StationIcon() => Visibility = Visibility.Collapsed;

    public string? StationType
    {
        get => (string?)GetValue(StationTypeProperty);
        set => SetValue(StationTypeProperty, value);
    }

    public Brush Stroke
    {
        get => (Brush)GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    public double Size
    {
        get => (double)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    // Collapsed, so that its margin goes too.
    private static void OnStationTypeChanged(DependencyObject element, DependencyPropertyChangedEventArgs e) =>
        ((StationIcon)element).Visibility =
            GetIcon((string?)e.NewValue) is null ? Visibility.Collapsed : Visibility.Visible;

    protected override Size MeasureOverride(Size availableSize) => new(Size, Size);

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (GetIcon(StationType) is not { } icon) return;

        // The tooltip has to work between the lines too.
        drawingContext.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, Size, Size));

        drawingContext.PushTransform(new ScaleTransform(Size / GridSize, Size / GridSize));
        drawingContext.DrawGeometry(null, new Pen(Stroke, StrokeThickness), icon);
        drawingContext.Pop();
    }

    private static Geometry? GetIcon(string? stationType) => stationType switch
    {
        "Asteroid base" => Asteroid,
        "Coriolis Starport" => Coriolis,
        "Colonisation Ship" => Megaship,
        "Dockable Planet Station" => Settlement,
        "Dodec Starport" => Dodec,
        "Drake-Class Carrier" => Carrier,
        "Mega ship" => Megaship,
        "Ocellus Starport" => Ocellus,
        "Orbis Starport" => Orbis,
        "Outpost" => Outpost,
        "Planetary Construction Depot" => SitePlanetary,
        "Planetary Outpost" => Port,
        "Planetary Port" => Port,
        "Settlement" => Settlement,
        "Space Construction Depot" => SiteOrbital,
        "Surface Settlement" => Settlement,
        _ => null,
    };

    private static Geometry Parse(string data)
    {
        var geometry = Geometry.Parse(data);
        geometry.Freeze();
        return geometry;
    }
}
