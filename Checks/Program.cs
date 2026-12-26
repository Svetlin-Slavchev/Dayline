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

