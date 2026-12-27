using System.Text.Json;

namespace Dayline;

public sealed class PlanStore(string path)
{
    public List<Plan> Read() => File.Exists(path)
        ? JsonSerializer.Deserialize(File.ReadAllText(path), PlanJson.Default.ListPlan) ?? []
        : [];

    public void Save(List<Plan> plans)
    {
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(plans, PlanJson.Default.ListPlan));
        File.Move(path + ".tmp", path, true);
    }
}

[System.Text.Json.Serialization.JsonSerializable(typeof(List<Plan>))]
internal partial class PlanJson : System.Text.Json.Serialization.JsonSerializerContext { }
