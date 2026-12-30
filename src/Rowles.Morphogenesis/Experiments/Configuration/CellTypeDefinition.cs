using System.Text.Json.Serialization;

namespace Rowles.Morphogenesis.Experiments.Configuration;

public sealed record CellTypeDefinition
{
    public required int TypeId { get; init; }

    public required string Name { get; init; }

    /// <summary>Mechanics for this type only. When omitted, the type uses the manifest's shared mechanics.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CellMechanicsConfiguration? Mechanics { get; init; }
}
