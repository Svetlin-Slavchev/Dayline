namespace Dayline;

public partial class Planner
{
    static View TimePanel(TimeOnly time, DayOfWeek[] repeat, Action<TimeOnly, DayOfWeek[]> apply)
    {
        var selected = repeat.ToHashSet();
        var overlay = new Grid { Padding = 20 };
        var shade = new BoxView { Color = Color.FromArgb("#50000000"), Margin = -20 };
        overlay.Add(Tap(shade, () => overlay.IsVisible = false));
        var panel = new VerticalStackLayout { Padding = 18, Spacing = 14 };
        panel.Add(Txt("Select time", 25, Ink, true));
        var fields = new List<Border>();
        void Highlight(int index)
        {
            for (int i = 0; i < fields.Count; i++)
            {
                fields[i].BackgroundColor = i == index ? Color.FromArgb("#FFE7DB") : Paper;
                fields[i].Stroke = i == index ? Red : Colors.Transparent;
            }
        }
        Entry Number(int start, int index, string name, int maximum)
        {
            var input = new Entry { Text = start.ToString("00"), MaxLength = 2,
                Keyboard = Keyboard.Numeric, FontSize = 55, TextColor = Ink,
                HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center,
                BackgroundColor = Colors.Transparent };
            SemanticProperties.SetDescription(input, name);
            input.HandlerChanged += (_, _) =>
            {
                if (input.Handler?.PlatformView is Android.Widget.EditText native)
                {
                    native.Background = null;
                    native.SetPadding(0,0,0,0);
                    native.SetSelectAllOnFocus(true);
                }
            };
            input.Focused += (_, _) => Highlight(index);
            var field = Box(input, 14, Paper, Red);
            field.HeightRequest = 82;
            foreach (var direction in new[] { SwipeDirection.Up, SwipeDirection.Down })
            {
                var swipe = new SwipeGestureRecognizer { Direction = direction, Threshold = 22 };
                swipe.Swiped += (_, _) =>
                {
                    Highlight(index);
                    int.TryParse(input.Text, out int value);
                    input.Text = ((value + (direction == SwipeDirection.Up ? 1 : -1) + maximum) % maximum).ToString("00");
                };
                field.GestureRecognizers.Add(swipe);
            }
            fields.Add(field);
            return input;
        }
        var hour = Number(time.Hour, 0, "Hour", 24);
        var minute = Number(time.Minute, 1, "Minute", 60);
        hour.ReturnType = ReturnType.Next;
        hour.Completed += (_, _) => minute.Focus();
        Highlight(0);
        panel.Add(Line((fields[0], -1), (Center(":", 50, Ink, true), 36), (fields[1], -1)));
        panel.Add(Line((Center("Hour", 15), -1), (new Grid(), 36), (Center("Minute", 15), -1)));
        var days = Enumerable.Range(1, 7).Select(i => (DayOfWeek)(i % 7)).ToArray();
        panel.Add(Line(days.Select(d =>
        {
            var label = Center(d.ToString()[..1], 16, Ink, true);
            var circle = Box(label, 17);
            circle.WidthRequest = circle.HeightRequest = 34;
            circle.HorizontalOptions = LayoutOptions.Center;
            void Paint()
            {
                circle.BackgroundColor = selected.Contains(d) ? Red : Paper;
                label.TextColor = selected.Contains(d) ? White : Ink;
            }
            Paint();
            return ((View)Tap(circle, () =>
            {
                if (!selected.Add(d)) selected.Remove(d);
                Paint();
            }, d.ToString()), -1d);
        }).ToArray()));
        panel.Add(Divider());
        var error = Txt("Enter a time from 00:00 to 23:59", 14, Red);
        error.IsVisible = false;
        panel.Add(error);
        void Done()
        {
            if (!int.TryParse(hour.Text, out int h) || h is < 0 or > 23 ||
                !int.TryParse(minute.Text, out int m) || m is < 0 or > 59)
            {
                error.IsVisible = true;
                return;
            }
            apply(new TimeOnly(h, m), days.Where(selected.Contains).ToArray());
            overlay.IsVisible = false;
        }
        panel.Add(Line((Icon("clock", 23), 28), (new Grid(), -1),
            (Pill("Cancel", Cream, Ink, () => overlay.IsVisible = false, 36), 0),
            (Pill("Done", Red, White, Done, 36), 0)));
        var card = Box(new ScrollView { Content = panel }, 16, Cream);
        card.VerticalOptions = LayoutOptions.Center;
        card.MaximumWidthRequest = 420;
        overlay.Add(card);
        return overlay;
    }
}

