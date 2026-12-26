namespace Dayline;

public enum Reminder { Alarm, Notification }

public sealed record Plan(Guid Id, string Title, DateOnly Start, TimeOnly Time,
    DayOfWeek[] Repeat, Reminder Mode = Reminder.Alarm)
{
    public DateOnly[] Completed { get; init; } = [];

    public Plan Toggle(DateOnly day) => this with
    {
        Completed = Completed.Contains(day)
            ? Completed.Where(d => d != day).ToArray()
            : [.. Completed, day]
    };

    public bool Includes(DateOnly day) =>
        Repeat.Length == 0 ? day == Start : day >= Start && Repeat.Contains(day.DayOfWeek);

    public DateTime? Next(DateTime after)
    {
        var first = DateOnly.FromDateTime(after);
        if (first < Start) first = Start;
        for (var i = 0; i <= 7 * (Completed.Length + 1); i++)
        {
            var day = first.AddDays(i);
            var candidate = day.ToDateTime(Time);
            if (Includes(day) && !Completed.Contains(day) && candidate > after) return candidate;
        }
        return null;
    }
}

