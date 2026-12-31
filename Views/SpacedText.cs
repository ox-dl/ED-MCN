using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace ED_MCN.Views;

/// <summary>TextBlock with letter spacing, which WPF lacks. Set Label instead of Text.</summary>
public sealed class SpacedText : TextBlock
{
    private const string HairSpace = "\u200A";
    private static readonly FontFamily SpaceFont = new("Segoe UI");
    private static readonly double SpaceWidth = MeasureSpace();

    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label), typeof(string), typeof(SpacedText), new PropertyMetadata(string.Empty, OnChanged));

    public static readonly DependencyProperty SpacingProperty = DependencyProperty.Register(
        nameof(Spacing), typeof(double), typeof(SpacedText), new PropertyMetadata(0.06, OnChanged));

    static SpacedText() =>
        FontSizeProperty.OverrideMetadata(typeof(SpacedText), new FrameworkPropertyMetadata(OnChanged));

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <summary>Gap between letters, relative to the font size: 0.05 is 1 px at size 20.</summary>
    public double Spacing
    {
        get => (double)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    private static void OnChanged(DependencyObject element, DependencyPropertyChangedEventArgs e) =>
        ((SpacedText)element).Rebuild();

    private void Rebuild()
    {
        Inlines.Clear();

        var letters = StringInfo.GetTextElementEnumerator(Label ?? string.Empty);
        while (letters.MoveNext())
        {
            // The size of the space sets the gap.
            if (Inlines.Count > 0 && Spacing > 0)
            {
                Inlines.Add(new Run(HairSpace) { FontFamily = SpaceFont, FontSize = FontSize * Spacing / SpaceWidth });
            }

            Inlines.Add(new Run(letters.GetTextElement()));
        }
    }

    /// <summary>Width of the space at size 1.</summary>
    private static double MeasureSpace()
    {
        const double size = 100;
        var text = new FormattedText(
            HairSpace, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(SpaceFont, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), size, Brushes.Black, 1);
        return Math.Max(0.01, text.WidthIncludingTrailingWhitespace / size);
    }
}
