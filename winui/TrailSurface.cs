using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.UI;

namespace RustyPreview;

internal sealed class TrailSurface
{
    internal Canvas Canvas { get; } = new();
    private readonly List<(Shape Shape, SolidColorBrush Ink)> slots = [];
    private string? background;

    internal TrailSurface()
    {
        Canvas.SizeChanged += (_, e) =>
            Canvas.Clip = new RectangleGeometry { Rect = new(0, 0, e.NewSize.Width, e.NewSize.Height) };
    }

    internal static Color Rgb(uint color) => Color.FromArgb(255, (byte)(color >> 16), (byte)(color >> 8), (byte)color);

    internal void Backdrop(string theme)
    {
        if (background == theme) return;
        background = theme;
        var (glow, edge) = theme switch
        {
            "Plum" => (0x552049u, 0x270D2Eu),
            "Lagoon" => (0x0E4853u, 0x031D2Cu),
            "Paper" => (0xFFFBF4u, 0xF5EFE9u),
            _ => (0x272958u, 0x090D24u)
        };
        Canvas.Background = new RadialGradientBrush
        {
            GradientStops = { new GradientStop { Color = Rgb(glow) }, new GradientStop { Color = Rgb(edge), Offset = 1 } }
        };
    }

    internal static FrameworkElement Proof(JsonElement look, JsonElement marks)
    {
        var preview = new TrailSurface();
        preview.Canvas.Width = 260;
        preview.Canvas.Height = 100;
        preview.Backdrop(look.GetProperty("theme").GetString() ?? "");
        preview.Draw(marks);
        return new Viewbox { Child = preview.Canvas, Stretch = Stretch.Uniform, MaxHeight = 150 };
    }

    internal void Draw(JsonElement marks)
    {
        int i = 0;
        foreach (var mark in marks.EnumerateArray())
        {
            double x = mark.GetProperty("x").GetDouble(), y = mark.GetProperty("y").GetDouble();
            double radius = mark.GetProperty("radius").GetDouble(), width = mark.GetProperty("width").GetDouble();
            bool line = radius == 0;
            if (i == slots.Count || line != (slots[i].Shape is Line))
            {
                Shape shape = line ? new Line { StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round } : new Ellipse();
                shape.IsHitTestVisible = false;
                var slot = (shape, new SolidColorBrush());
                if (i == slots.Count) { slots.Add(slot); Canvas.Children.Add(shape); }
                else { slots[i] = slot; Canvas.Children.RemoveAt(i); Canvas.Children.Insert(i, shape); }
            }
            var (element, ink) = slots[i++];
            element.Visibility = Visibility.Visible;
            uint color = mark.GetProperty("argb").GetUInt32();
            ink.Color = Color.FromArgb((byte)(color >> 24), (byte)(color >> 16), (byte)(color >> 8), (byte)color);
            element.StrokeThickness = width;
            element.Stroke = width > 0 ? ink : null;
            element.Fill = width > 0 ? null : ink;
            if (element is Line segment)
            {
                segment.X1 = x;
                segment.Y1 = y;
                segment.X2 = mark.GetProperty("end_x").GetDouble();
                segment.Y2 = mark.GetProperty("end_y").GetDouble();
            }
            else
            {
                element.Width = element.Height = 2 * radius + width;
                Canvas.SetLeft(element, x - radius - width / 2);
                Canvas.SetTop(element, y - radius - width / 2);
            }
        }
        for (; i < slots.Count; i++) slots[i].Shape.Visibility = Visibility.Collapsed;
    }
}
