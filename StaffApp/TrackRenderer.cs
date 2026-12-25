using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Sportmaster.Staff;

namespace StaffApp
{
    /// <summary>
    /// Рисует «дистанцию стажа»: каждый работник — дорожка стадиона,
    /// метка с числом лет стоит на отметке своего стажа, клетчатая линия — граница из запроса.
    /// </summary>
    public static class TrackRenderer
    {
        private const double Gutter = 236;     // колонка с именами слева
        private const double LaneHeight = 46;
        private const double Top = 30;         // место под шкалу лет
        private const double StartPad = 22;    // отступ от стартовой линии
        private const double RightPad = 30;
        private const double Marker = 30;

        private static readonly Brush Ink = Frozen("#172026");
        private static readonly Brush Muted = Frozen("#66727C");
        private static readonly Brush Soft = Frozen("#9AA4AC");
        private static readonly Brush TartanBrush = Frozen("#B34A32");
        private static readonly Brush LaneLine = Frozen("#E9C9BF");
        private static readonly Brush Infield = Frozen("#24734F");
        private static readonly Brush Line = Frozen("#DCE1E5");
        private static readonly FontFamily Display = new FontFamily("Bahnschrift SemiBold Condensed, Bahnschrift, Segoe UI");
        private static readonly FontFamily Data = new FontFamily("Bahnschrift, Segoe UI");

        public static void Render(Canvas canvas, IList<Worker> workers, int threshold, double width, bool animate)
        {
            canvas.Children.Clear();
            if (workers.Count == 0 || width < 400) { canvas.Height = 0; return; }

            // Дальше всех — сверху: так видно, кто пересёк границу
            List<Worker> lanes = workers.OrderByDescending(w => w.Experience).ThenBy(w => w.FullName).ToList();

            int maxExp = lanes[0].Experience;
            int range = Math.Max(Math.Max(maxExp, threshold) + 1, 5);
            double x0 = Gutter + StartPad;
            double trackWidth = width - x0 - RightPad;
            double scale = trackWidth / range;
            double trackHeight = lanes.Count * LaneHeight;

            canvas.Width = width;
            canvas.Height = Top + trackHeight + 8;

            // Покрытие дорожки
            Add(canvas, new Rectangle { Width = width - Gutter - 8, Height = trackHeight, Fill = TartanBrush, RadiusX = 4, RadiusY = 4 }, Gutter, Top);

            // Шкала лет и тонкие отметки поперёк дорожек
            int step = range <= 12 ? 1 : range <= 30 ? 5 : 10;
            for (int y = 0; y <= range; y += step)
            {
                double x = x0 + y * scale;
                var label = Text(y.ToString(), Data, 11.5, Soft);
                label.Width = 40;
                label.TextAlignment = TextAlignment.Center;
                Add(canvas, label, x - 20, Top - 22);
                if (y > 0)
                    Add(canvas, new Rectangle { Width = 1, Height = trackHeight, Fill = LaneLine, Opacity = 0.35 }, x, Top);
            }
            var unit = Text("лет", Data, 11.5, Soft);
            Add(canvas, unit, Gutter - 4 - 24, Top - 22);

            // Стартовая линия
            Add(canvas, new Rectangle { Width = 3, Height = trackHeight, Fill = Brushes.White }, x0 - 1.5, Top);

            // Граница стажа — клетчатая финишная линия (под метками, чтобы их не закрывать)
            var finish = new Rectangle { Width = 10, Height = trackHeight + 10, Fill = Checker() };
            Add(canvas, finish, x0 + threshold * scale - 5, Top - 5);

            for (int i = 0; i < lanes.Count; i++)
            {
                Worker w = lanes[i];
                double laneTop = Top + i * LaneHeight;
                bool crossed = w.HasExperienceOver(threshold);

                // Разделительные линии дорожек
                if (i > 0)
                    Add(canvas, new Rectangle { Width = width - Gutter - 8, Height = 1.5, Fill = LaneLine }, Gutter, laneTop - 0.75);

                // Номер дорожки и имя
                var laneNo = new Border
                {
                    Width = 24, Height = 24, CornerRadius = new CornerRadius(4),
                    BorderBrush = crossed ? Infield : Line, BorderThickness = new Thickness(1.5),
                    Background = crossed ? Infield : Brushes.White,
                    Child = new TextBlock
                    {
                        Text = (i + 1).ToString(), FontFamily = Data, FontSize = 12, FontWeight = FontWeights.SemiBold,
                        Foreground = crossed ? Brushes.White : Muted,
                        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
                    }
                };
                Add(canvas, laneNo, 24, laneTop + (LaneHeight - 24) / 2);

                var name = new TextBlock { Width = Gutter - 70, TextTrimming = TextTrimming.CharacterEllipsis };
                name.Inlines.Add(new System.Windows.Documents.Run(w.Surname) { FontFamily = Display, FontSize = 17, Foreground = Ink });
                name.Inlines.Add(new System.Windows.Documents.Run("  " + w.Initials) { FontSize = 12, Foreground = Muted });
                Add(canvas, name, 60, laneTop + 4);
                var pos = Text(w.Position, null, 11.5, Muted);
                pos.Width = Gutter - 70;
                pos.TextTrimming = TextTrimming.CharacterEllipsis;
                Add(canvas, pos, 60, laneTop + 25);

                // След от старта до метки
                double target = x0 + Math.Min(w.Experience, range) * scale;
                var trail = new Rectangle
                {
                    Height = 6, RadiusX = 3, RadiusY = 3, Fill = Brushes.White,
                    Opacity = crossed ? 0.9 : 0.4, Width = Math.Max(0, target - x0)
                };
                Add(canvas, trail, x0, laneTop + LaneHeight / 2 - 3);

                // Метка: число лет стажа
                var marker = new Border
                {
                    Width = Marker, Height = Marker, CornerRadius = new CornerRadius(Marker / 2),
                    Background = crossed ? Infield : Brushes.White,
                    BorderBrush = crossed ? Brushes.White : TartanBrush, BorderThickness = new Thickness(crossed ? 2 : 0),
                    ToolTip = $"{w.FullName} — {Ru.Years(w.Experience)}, с {w.HireYear} г.",
                    Child = new TextBlock
                    {
                        Text = w.Experience.ToString(), FontFamily = Display, FontSize = 15,
                        Foreground = crossed ? Brushes.White : Ink,
                        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
                    }
                };
                Add(canvas, marker, target - Marker / 2, laneTop + (LaneHeight - Marker) / 2);

                if (animate)
                {
                    var delay = TimeSpan.FromMilliseconds(80 + i * 45);
                    var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                    var duration = TimeSpan.FromMilliseconds(700);
                    marker.BeginAnimation(Canvas.LeftProperty,
                        new DoubleAnimation(x0 - Marker / 2, target - Marker / 2, duration) { BeginTime = delay, EasingFunction = ease });
                    trail.BeginAnimation(FrameworkElement.WidthProperty,
                        new DoubleAnimation(0, trail.Width, duration) { BeginTime = delay, EasingFunction = ease });
                }
            }

            // Подпись над границей стажа
            double fx = x0 + threshold * scale;
            var tag = new Border
            {
                Background = Ink, CornerRadius = new CornerRadius(4), Padding = new Thickness(7, 1, 7, 2),
                Child = Text($"больше {threshold}", Data, 11.5, Brushes.White)
            };
            tag.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Add(canvas, tag, Math.Min(fx - tag.DesiredSize.Width / 2, width - tag.DesiredSize.Width - 4), Top - 27);
        }

        private static Brush Checker()
        {
            var group = new GeometryGroup();
            group.Children.Add(new RectangleGeometry(new Rect(0, 0, 5, 5)));
            group.Children.Add(new RectangleGeometry(new Rect(5, 5, 5, 5)));
            var drawing = new DrawingGroup();
            drawing.Children.Add(new GeometryDrawing(Brushes.White, null, new RectangleGeometry(new Rect(0, 0, 10, 10))));
            drawing.Children.Add(new GeometryDrawing(Ink, null, group));
            var brush = new DrawingBrush(drawing)
            {
                TileMode = TileMode.Tile, Viewport = new Rect(0, 0, 10, 10), ViewportUnits = BrushMappingMode.Absolute
            };
            brush.Freeze();
            return brush;
        }

        private static TextBlock Text(string text, FontFamily font, double size, Brush brush)
        {
            var t = new TextBlock { Text = text, FontSize = size, Foreground = brush };
            if (font != null) t.FontFamily = font;
            return t;
        }

        private static void Add(Canvas canvas, UIElement element, double left, double top)
        {
            Canvas.SetLeft(element, left);
            Canvas.SetTop(element, top);
            canvas.Children.Add(element);
        }

        private static Brush Frozen(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }
    }
}
