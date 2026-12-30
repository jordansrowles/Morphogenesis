using System.Text.Json.Serialization;

namespace Rowles.Morphogenesis.Experiments.Configuration;

/// <summary>A cell type, or the medium.</summary>
public sealed record CellTypeDefinition
{
    /// <summary>The type ID, which must equal the position in the list. The medium is 0.</summary>
    public required int TypeId { get; init; }

    /// <summary>A unique name. Type 0 must be called Medium.</summary>
    public required string Name { get; init; }

    /// <summary>Mechanics for this type only. When omitted, the type uses the manifest's shared mechanics.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CellMechanicsConfiguration? Mechanics { get; init; }
}
