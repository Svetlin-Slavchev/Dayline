namespace Dayline;

public partial class Planner
{
    static View DatePanel(DateOnly initial, Action<DateOnly> apply)
    {
        var selected = initial;
        var month = initial.AddDays(1 - initial.Day);
        var overlay = new Grid { Padding = 16 };
        void Close() => overlay.IsVisible = false;
        overlay.Add(Tap(new BoxView { Color = Color.FromArgb("#60000000"), Margin = -16 }, Close));
        var sheet = new VerticalStackLayout { Padding = 14, Spacing = 10 };
        var weeks = new VerticalStackLayout { Spacing = 2 };
        var caption = Txt("", 20, Ink, true);
        sheet.Add(Line((caption, -1), (IconButton("prev", 20, 48, L("Previous month", "Предишен месец"), () => Move(-1)), 48),
            (IconButton("next", 20, 48, L("Next month", "Следващ месец"), () => Move(1)), 48)));
        sheet.Add(Divider());
        sheet.Add(Line(Enumerable.Range(1, 7).Select(i => ShortDay((DayOfWeek)(i % 7))[..2].ToUpperInvariant())
            .Select(name => ((View)Center(name, 12, Grey), -1d)).ToArray()));

        sheet.Add(weeks);
        sheet.Add(Divider());
        sheet.Add(Line((Control(L("Today", "Днес"), () => { selected = Today; month = selected.AddDays(1 - selected.Day); Render(); }), 0),
            (new Grid(), -1), (Control(L("Cancel", "Отказ"), Close), 0),
            (Control(L("Done", "Готово"), () => { apply(selected); Close(); }, true), 0)));
        void Move(int delta)
        {
            if (delta < 0 && month == DateOnly.MinValue || delta > 0 && month.Year == 9999 && month.Month == 12) return;
            month = month.AddMonths(delta);
            Render();
        }
        void Render()
        {
            caption.Text = month.ToString("MMMM yyyy", AppCulture);
            weeks.Clear();
            int offset = ((int)month.DayOfWeek + 6) % 7;
            int length = DateTime.DaysInMonth(month.Year, month.Month);
            for (int row = 0; row < 6; row++)
            {
                var cells = new List<(View, double)>();
                for (int col = 0; col < 7; col++)
                {
                    int number = row * 7 + col - offset + 1;
                    if (number < 1 || number > length) { cells.Add((new Grid(), -1)); continue; }
                    var date = month.AddDays(number - 1);
                    var button = Control(number.ToString(), () => { selected = date; Render(); }, date == selected);
                    button.Padding = 0;
                    button.CornerRadius = 10;
                    button.FontSize = 16;
                    if (date == Today && date != selected)
                    {
                        button.BorderColor = Red;
                        button.BorderWidth = 1;
                    }
                    SemanticProperties.SetDescription(button, date.ToString("D", AppCulture));
                    cells.Add((button, -1));
                }
                var line = Line(cells.ToArray());
                line.HeightRequest = 42;
                weeks.Add(line);
            }
        }
        Render();
        var card = Box(new ScrollView { Content = sheet }, 18, Cream);
        card.VerticalOptions = LayoutOptions.Center;
        card.MaximumWidthRequest = 420;
        overlay.Add(card);
        return overlay;
    }
}



