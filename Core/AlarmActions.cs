namespace Dayline;

public static class AlarmActions
{
    public static DateTime Minute(DateTime value) => value.AddTicks(-(value.Ticks % TimeSpan.TicksPerMinute));

    public static List<Plan> Pending(IEnumerable<Plan> plans, DateTime due)
    {
        var date = DateOnly.FromDateTime(due);
        return plans.Where(p => p.Mode == Reminder.Alarm && p.Includes(date) &&
            !p.Completed.Contains(date) && p.Time.Hour == due.Hour && p.Time.Minute == due.Minute).ToList();
    }

    public static List<Guid> ApplyGroup(List<Plan> plans, DateTime due, DateTime now, int minutes, Guid? only = null)
    {
        var changed = new List<Guid>();
        var date = DateOnly.FromDateTime(due);
        foreach (var item in Pending(plans, due))
        {
            if (only.HasValue && item.Id != only.Value) continue;
            int before = plans.Count;
            if (!Apply(plans, item.Id, date.ToDateTime(item.Time), now, minutes)) continue;
            changed.Add(item.Id);
            if (plans.Count > before) changed.Add(plans[^1].Id);
        }
        return changed;
    }

    // One occurrence can be moved without changing the rest of a weekly schedule.
    public static bool Apply(List<Plan> plans, Guid id, DateTime due, DateTime now, int minutes)
    {
        var index = plans.FindIndex(p => p.Id == id);
        if (index < 0 || minutes is not (0 or 10 or 60 or 1440)) return false;
        var plan = plans[index];
        var day = DateOnly.FromDateTime(due);
        if (!plan.Includes(day) || plan.Completed.Contains(day) ||
            plan.Time != TimeOnly.FromDateTime(due) || plan.Mode != Reminder.Alarm) return false;

        if (minutes == 0)
        {
            plans[index] = plan.Toggle(day);
            return true;
        }

        var target = now.AddMinutes(minutes);
        var moved = new Plan(id, plan.Title, DateOnly.FromDateTime(target),
            TimeOnly.FromDateTime(target), []);
        if (plan.Repeat.Length == 0) plans[index] = moved;
        else
        {
            plans[index] = plan with { Exceptions = [.. plan.Exceptions, day] };
            plans.Add(moved with { Id = Guid.NewGuid() });
        }
        return true;
    }
}
