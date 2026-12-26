namespace Dayline;

public class App : Application
{
    protected override Window CreateWindow(IActivationState? activationState)
    {
        UserAppTheme = AppTheme.Light;
        return new Window(new NavigationPage(new Planner()));
    }
}

public partial class Planner : ContentPage
{
    readonly PlanStore store = Reminders.Store;
    readonly VerticalStackLayout body = new();
    List<Plan> plans;
    static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
    DateOnly day = Today;

    public Planner()
    {
        NavigationPage.SetHasNavigationBar(this, false);
        BackgroundColor = Cream;
        plans = store.Read();
        Reminders.Restore();
        SizeChanged += (_, _) =>
        {
            if (Width <= 0) return;
            var inset = (Width - Math.Min(Width * 0.9, 1050)) / 2;
            if (Math.Abs(body.Padding.Left - inset) < 0.1) return;
            body.Padding = new Thickness(inset, 32, inset, 32);
            Show(day);
        };
        var scroll = new ScrollView { Content = body };
        foreach (var direction in new[] { SwipeDirection.Left, SwipeDirection.Right })
        {
            var swipe = new SwipeGestureRecognizer { Direction = direction, Threshold = 45 };
            swipe.Swiped += (_, _) => Show(day.AddDays(direction == SwipeDirection.Left ? 7 : -7));
            scroll.GestureRecognizers.Add(swipe);
        }
        Content = scroll;
        Show(day);
    }

    void Show(DateOnly selected)
    {
        day = selected;
        body.Clear();
        var today = Control("Today", () => Show(Today));
        today.BorderColor = Color.FromArgb("#CCCAC3");
        today.BorderWidth = 1;
        today.WidthRequest = 82;
        var wordmark = Txt("Dayline", 23, Ink, true);
        wordmark.CharacterSpacing = -1;
        body.Add(Line((Icon("sun", 37), 37), (new Grid(), 12), (wordmark, -1), (today, 0)));
        var date = Line((Txt(day.ToString("MMMM d, yyyy", En), 19), -1),
            (IconButton("prev", 22, 48, "Previous week", () => Show(day.AddDays(-7))), 48),
            (IconButton("next", 22, 48, "Next week", () => Show(day.AddDays(7))), 48));
        date.Margin = new Thickness(0, Width > 600 ? 57 : 34, -8, 4);
        body.Add(date);
        var size = Math.Min(154, (Width > 0 ? Width : 400) * 0.135);
        var head = Head(day.ToString("dddd", En), size);
        head.Margin = new Thickness(-0.05 * size, 0, 0, 40);
        body.Add(head);
        body.Add(Divider(true));
        var monday = day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
        var days = Enumerable.Range(0, 7).Select(i =>
        {
            var d = monday.AddDays(i);
            var active = d == day;
            var color = active ? White : Ink;
            var name = Center(d.ToString("ddd", En).ToUpperInvariant(), 12, color);
            name.CharacterSpacing = 1;
            var labels = new VerticalStackLayout { InputTransparent = true, Spacing = 7,
                VerticalOptions = LayoutOptions.Center, Children = { name, Center(d.Day.ToString(), 22, color) } };
            var cell = Box(labels, 9, active ? ActiveDay : Colors.Transparent);
            cell.HeightRequest = 81;
            
            return ((View)Tap(cell, () => Show(d), d.ToString("D", En)), -1d);
        }).ToArray();
        var week = Line(days);
        week.ColumnSpacing = 4;
        week.Margin = new Thickness(0, 10);
        body.Add(week);
        body.Add(Divider(true));
        var list = plans.Where(p => p.Includes(day)).OrderBy(p => p.Time).ToList();
        var count = list.Count(p => p.Completed.Contains(day));
        var add = Control("+  Add task", () => Edit(null), true);
        var schedule = Txt("Schedule", Width > 600 ? 22 : 19);
        schedule.CharacterSpacing = -0.7;
        var section = Line((schedule, -1), (Txt($"{count} of {list.Count} done", 14, Grey), 0),
            (new Grid(), 12), (add, 0));
        section.Margin = new Thickness(0, 40, 0, 12);
        body.Add(section);
        if (list.Count == 0) body.Add(new VerticalStackLayout { Padding = new Thickness(0, 32),
            Children = { Center("No tasks planned", 17, Grey) } });
        foreach (var plan in list)
        {
            var done = plan.Completed.Contains(day);
            var mark = Box(Center(done ? "✓" : "", 15, White, true), 12,
                done ? Red : Cream, done ? Red : Color.FromArgb("#999999"));
            mark.HeightRequest = mark.WidthRequest = 25;
            mark.StrokeThickness = 1.5;
            mark.HorizontalOptions = mark.VerticalOptions = LayoutOptions.Center;
            var title = Txt(plan.Title, Math.Clamp(Width * 0.03, 20, 34), done ? Color.FromArgb("#85857D") : Ink);
            title.CharacterSpacing = -0.04 * title.FontSize;
            title.LineBreakMode = LineBreakMode.CharacterWrap;
            if (done) title.TextDecorations = TextDecorations.Strikethrough;
            var check = Tap(new Grid { Children = { mark } }, () =>
            {
                var changed = plan.Toggle(day);
                if (Save(this, plan, changed)) Show(day);
            }, done ? "Mark incomplete" : "Mark complete");
            var row = Line((Tap(Txt(plan.Time.ToString("HH:mm"), Width > 600 ? 18 : 15, Ink), () => Edit(plan)), Width > 600 ? 61 : 42),
                (check, Width > 600 ? 73 : 49), (Tap(title, () => Edit(plan)), -1),
                (IconButton("more", 20, 48, "Task options", async () =>
                {
                    var choice = await DisplayActionSheetAsync(plan.Title, "Cancel", "Delete", "Edit");
                    if (choice == "Edit") Edit(plan);
                    if (choice == "Delete" && await DisplayAlertAsync("Delete task?", "This includes all repeats.", "Delete", "Cancel")
                        && Save(this, plan, null)) Show(day);
                }), 48));
            row.MinimumHeightRequest = 72;
            row.Margin = new Thickness(0, 0, -14, 0);
            row.Padding = new Thickness(0, 12);
            body.Add(row);
            body.Add(Divider());
        }
    }

    bool Save(ContentPage page, Plan? previous, Plan? next)
    {
        var updated = plans.Where(p => p.Id != previous?.Id).ToList();
        if (next != null) updated.Add(next);
        try { store.Save(updated); }
        catch (IOException)
        {
            _ = page.DisplayAlertAsync("Could not save", "Check available storage.", "OK");
            return false;
        }
        plans = updated;
        if (previous != null) Reminders.Cancel(previous.Id);
        if (next != null) Reminders.Schedule(next);
        return true;
    }
}




