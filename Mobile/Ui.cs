using Microsoft.Maui.Controls.Shapes;
using System.Globalization;

namespace Dayline;

public partial class Planner
{
    static readonly CultureInfo En = CultureInfo.InvariantCulture;
    static readonly Color Accent = Color.FromArgb("#FF592C"), ActiveDay = Color.FromArgb("#23241F");
    static readonly Color Ink = Color.FromArgb("#21221D"), Grey = Color.FromArgb("#686963"),
        Paper = Color.FromArgb("#F0EEE8"), Red = Color.FromArgb("#FF602E"), White = Colors.White, Cream = Color.FromArgb("#FAF9F5");

    static Label Txt(string value, double size = 16, Color? color = null, bool bold = false) => new()
    {
        FontFamily = "sans-serif", Text = value, FontSize = size, TextColor = color ?? Ink,
        FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None,
        VerticalTextAlignment = TextAlignment.Center
    };

    static T Tap<T>(T view, Action action, string? description = null) where T : View
    {
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => action();
        view.GestureRecognizers.Add(tap);
        if (description != null) SemanticProperties.SetDescription(view, description);
        return view;
    }

    static Border Box(View child, double radius, Color? fill = null, Color? stroke = null) => new()
    {
        Content = child, StrokeShape = new RoundRectangle { CornerRadius = radius },
        BackgroundColor = fill ?? Colors.Transparent, Stroke = stroke ?? Colors.Transparent,
        StrokeThickness = stroke == null ? 0 : 1.4
    };

    static Grid Line(params (View view, double width)[] items)
    {
        var grid = new Grid();
        foreach (var (view, width) in items)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(width < 0 ? GridLength.Star :
                width == 0 ? GridLength.Auto : new GridLength(width)));
            grid.Add(view, grid.ColumnDefinitions.Count - 1);
        }
        return grid;
    }

    static Label Center(string text, double size, Color? color = null, bool bold = false)
    {
        var label = Txt(text, size, color, bold);
        label.HorizontalTextAlignment = TextAlignment.Center;
        return label;
    }

    static Button Control(string caption, Action click, bool primary = false)
    {
        var control = new Button
        {
            Text = caption, FontFamily = primary ? "sans-serif-medium" : "sans-serif",
            FontSize = 15, TextColor = primary ? White : Ink, CornerRadius = 24,
            BackgroundColor = primary ? Red : Colors.Transparent,
            Padding = new Thickness(14, 0), MinimumWidthRequest = 0,
            MinimumHeightRequest = 0, HeightRequest = 42
        };
        control.Clicked += (_, _) => click();
        return control;
    }

    static Border Pill(string title, Color fill, Color color, Action action, int height = 52)
    {
        var button = Box(Center(title, 16, color, true), height / 2, fill);
        button.HeightRequest = height;
        button.Padding = new Thickness(18, 0);
        return Tap(button, action, title);
    }

    static BoxView Divider(bool week = false) => new() { HeightRequest = 1, Color = Color.FromArgb(week ? "#D6D5CE" : "#DEDDD6") };
    static Label Head(string title, double size = 56)
    {
        var label = Txt("", size, Ink);
        label.CharacterSpacing = -0.083 * size;
        label.MaxLines = 1;
        label.FormattedText = new FormattedString { Spans =
        {
            new Span { Text = title, FontSize = size, FontFamily = "sans-serif-medium", CharacterSpacing = -0.083 * size },
            new Span { Text = ".", FontSize = size, TextColor = Accent, FontFamily = "sans-serif-medium" }
        }};
        return label;
    }
}



