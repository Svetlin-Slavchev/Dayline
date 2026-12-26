using System.Text.Json;

namespace Dayline;

public sealed class PlanStore(string path)
{
    public List<Plan> Read() => File.Exists(path)
        ? JsonSerializer.Deserialize<List<Plan>>(File.ReadAllText(path)) ?? []
        : [];

    public void Save(List<Plan> plans)
    {
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(plans));
        File.Move(path + ".tmp", path, true);
    }
}
