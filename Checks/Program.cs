using Dayline;

var start = new DateOnly(2026, 12, 26);
var time = new TimeOnly(9, 15);
var due = start.ToDateTime(time);
var once = new Plan(Guid.NewGuid(), "Meeting", start, time, []);
var weekly = once with { Repeat = [DayOfWeek.Saturday, DayOfWeek.Monday] };

void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine($"PASS {name}");
}
Check(once.Mode == Reminder.Alarm, "default alarm");
Check(once.Next(due.AddMinutes(-1)) == due, "one-time reminder");
Check(once.Next(due) == null, "expired reminder");
Check(!weekly.Includes(start.AddDays(-7)), "start boundary");
Check(weekly.Next(due) == due.AddDays(2), "weekend");
Check(weekly.Next(due.AddDays(2)) == due.AddDays(7), "new year");
Check((weekly with { Repeat = [DayOfWeek.Saturday] }).Next(due) == due.AddDays(7), "full week");

var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
try
{
    var store = new PlanStore(path);
    Check(store.Read().Count == 0, "empty store");
    store.Save([once, weekly with { Id = Guid.NewGuid(), Mode = Reminder.Notification }]);
    var saved = store.Read();
    Check(saved.Count == 2 && saved[1].Mode == Reminder.Notification &&
        saved[1].Next(due) == due.AddDays(2), "reload repeat and mode");
    store.Save([once with { Title = "Среща с екипа" }]);
    Check(store.Read().Single().Title == "Среща с екипа", "edit, delete and reload Cyrillic title");
}
finally
{
    File.Delete(path);
}

var done = weekly.Toggle(start);
Check(done.Next(due.AddMinutes(-1)) == due.AddDays(2), "skip completed occurrence");
Check(done.Toggle(start).Next(due.AddMinutes(-1)) == due, "restore occurrence");
Check(once.Toggle(start).Next(due.AddMinutes(-1)) == null, "completed one-time task");


var single = new List<Plan> { once };
Check(AlarmActions.Apply(single, once.Id, due, due, 10) && single[0].Next(due) == due.AddMinutes(10), "snooze 10");
Check(!AlarmActions.Apply(single, once.Id, due, due, 0), "ignore stale stop");
Check(AlarmActions.Apply(single, once.Id, due.AddMinutes(10), due.AddMinutes(10), 60)
    && single[0].Next(due) == due.AddMinutes(70), "repeat snooze one hour");
var series = new List<Plan> { weekly };
Check(AlarmActions.Apply(series, weekly.Id, due, due, 1440)
    && series.Count == 2 && series[1].Next(due) == due.AddDays(1)
    && !series[0].Includes(start) && series[0].Next(due) == due.AddDays(2), "snooze day preserves weekly schedule");
Check(AlarmActions.Apply(series, series[1].Id, due.AddDays(1), due.AddDays(1), 0)
    && series[1].Completed.Contains(start.AddDays(1)), "stop completes moved task");
Check(!AlarmActions.Apply(series, series[1].Id, due.AddDays(1), due.AddDays(1), 0), "stop is idempotent");
var late = new List<Plan> { once };
Check(AlarmActions.Apply(late, once.Id, due, start.ToDateTime(new TimeOnly(23,55)), 10)
    && late[0].Start == start.AddDays(1) && late[0].Time == new TimeOnly(0,5), "cross midnight");

var second = weekly with { Id = Guid.NewGuid(), Title = "Second", Time = time.Add(TimeSpan.FromSeconds(30)) };
var third = once with { Id = Guid.NewGuid(), Title = "Third" };
var note = once with { Id = Guid.NewGuid(), Mode = Reminder.Notification };
var later = once with { Id = Guid.NewGuid(), Time = time.AddMinutes(1) };
var batch = new List<Plan> { once, second, third, note, later, once.Toggle(start) with { Id = Guid.NewGuid() } };
Check(AlarmActions.Pending(batch, due).Count == 3, "group same minute excluding notifications and completed tasks");
Check(AlarmActions.Pending(batch, due.AddDays(1)).Count == 0, "group respects calendar date");
Check(AlarmActions.ApplyGroup(batch, due, due, 0, once.Id).SequenceEqual(new[] { once.Id }),
    "check one alarm");
Check(AlarmActions.Pending(batch, due).Count == 2, "two remaining");
Check(AlarmActions.ApplyGroup(batch, due, due.AddSeconds(41), 10).Count == 3,
    "snooze recurring and single together");
Check(AlarmActions.Pending(batch, due.AddMinutes(10)).Count == 2 &&
    batch[0].Completed.Contains(start) && batch[1].Next(due) == due.AddDays(2).AddSeconds(30),
    "preserve checked and future occurrences");
Check(AlarmActions.ApplyGroup(batch, due, due, 0).Count == 0, "ignore stale group action");
Check(AlarmActions.ApplyGroup(batch, due.AddMinutes(10), due.AddMinutes(10), 0).Count == 2 &&
    AlarmActions.Pending(batch, due.AddMinutes(10)).Count == 0, "stop all");
Check(batch[3] == note && batch[4] == later, "leave unrelated tasks intact");
Check(weekly.Duplicates(weekly with { Id = Guid.NewGuid(), Repeat = weekly.Repeat.Reverse().ToArray() }),
    "duplicate repeat order ignored");
Check(!once.Duplicates(once) && !once.Duplicates(third) && !once.Duplicates(note), "no false duplicate");
