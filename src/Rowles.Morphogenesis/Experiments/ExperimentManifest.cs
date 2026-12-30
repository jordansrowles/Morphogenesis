using Rowles.Morphogenesis.Serialisation;
using System.Text.Json;
using System.Text.Json.Serialization;
using Rowles.Morphogenesis.Lattice;
using Rowles.Morphogenesis.Experiments.Configuration;
using Rowles.Morphogenesis.Initialisation;
using Rowles.StrictMaths;

namespace Rowles.Morphogenesis.Experiments;

/// <summary>A complete, versioned description of one reproducible serial CPM experiment.</summary>
public sealed record ExperimentManifest
{
    public const int CurrentSchemaVersion = 1;

    private static readonly JsonSerializerOptions _serialiserOptions = CreateOptions();

    public required int SchemaVersion { get; init; }

    public required string ExperimentId { get; init; }

    public required string Name { get; init; }

    public required int GridWidth { get; init; }

    public required int GridHeight { get; init; }

    public required BoundaryMode BoundaryMode { get; init; }

    public required CopyNeighbourhood CopyNeighbourhood { get; init; }

    public required ContactCouplingNeighbourhood ContactCouplingNeighbourhood { get; init; }

    public required PerimeterNeighbourhood PerimeterNeighbourhood { get; init; }

    public required ConnectivityAdjacency ConnectivityAdjacency { get; init; }

    public required ExperimentKernel Kernel { get; init; }

    public required ulong BaseSeed { get; init; }

    public required int McsCount { get; init; }

    public required InitialiserConfiguration Initialiser { get; init; }

    public required CellTypeDefinition[] CellTypes { get; init; }

    /// <summary>Square contact-energy matrix indexed by cell type ID.</summary>
    public required double[][] ContactEnergies { get; init; }

    public required CellMechanicsConfiguration Mechanics { get; init; }

    public required double FluctuationAmplitude { get; init; }

    public required MeasurementConfiguration Measurements { get; init; }

    public required int ReplicateCount { get; init; }

    public void Validate()
    {
        if (SchemaVersion != CurrentSchemaVersion)
        {
            throw new NotSupportedException($"Experiment schema version {SchemaVersion} is not supported; expected {CurrentSchemaVersion}.");
        }

        if (!IsIdentifier(ExperimentId))
        {
            throw new ArgumentException("Experiment ID must contain only letters, digits, dots, underscores, or hyphens.", nameof(ExperimentId));
        }

        if (string.IsNullOrWhiteSpace(Name))
        {
            throw new ArgumentException("Experiment name is required.", nameof(Name));
        }

        if (GridWidth <= 0 || GridHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(GridWidth), "Grid dimensions must be positive.");
        }

        int siteCount = checked(GridWidth * GridHeight);
        if (!Enum.IsDefined(BoundaryMode) ||
            !Enum.IsDefined(CopyNeighbourhood) ||
            !Enum.IsDefined(ContactCouplingNeighbourhood) ||
            !Enum.IsDefined(PerimeterNeighbourhood) ||
            !Enum.IsDefined(ConnectivityAdjacency) ||
            !Enum.IsDefined(Kernel))
        {
            throw new ArgumentException("The manifest contains an unsupported boundary, neighbourhood, or kernel identifier.");
        }

        if (McsCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(McsCount), "MCS count cannot be negative.");
        }

        if (ReplicateCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ReplicateCount), "At least one replicate is required.");
        }

        ArgumentNullException.ThrowIfNull(Initialiser);
        ArgumentNullException.ThrowIfNull(Mechanics);
        ArgumentNullException.ThrowIfNull(Measurements);
        ArgumentNullException.ThrowIfNull(CellTypes);
        ArgumentNullException.ThrowIfNull(ContactEnergies);

        if (!Enum.IsDefined(Initialiser.Kind))
        {
            throw new ArgumentException("The initialiser kind is unsupported.", nameof(Initialiser));
        }

        if (Initialiser.CellCount <= 0 || Initialiser.CellCount > siteCount)
        {
            throw new ArgumentOutOfRangeException(nameof(Initialiser), "Cell count must be positive and cannot exceed the lattice site count.");
        }

        if (Initialiser.ApproximateTargetCellArea <= 0 || Initialiser.ApproximateTargetCellArea > siteCount)
        {
            throw new ArgumentOutOfRangeException(nameof(Initialiser), "Approximate target cell area must be positive and fit on the lattice.");
        }

        if (!double.IsFinite(Initialiser.TypeAProportion) || Initialiser.TypeAProportion < 0 || Initialiser.TypeAProportion > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(Initialiser), "Type A proportion must be finite and in [0, 1].");
        }

        if (Initialiser.TypeBId is null && Initialiser.TypeAProportion != 1)
        {
            throw new ArgumentException("Type A proportion must be 1 when there is no type B.", nameof(Initialiser));
        }

        ValidateMechanics(Mechanics);

        if (!double.IsFinite(FluctuationAmplitude) || FluctuationAmplitude < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(FluctuationAmplitude), "Fluctuation amplitude must be finite and non-negative.");
        }

        ValidateCellTypes();
        ValidateContactEnergies();
        ValidateMeasurements();
        ValidateInitialiserFits();
    }

    /// <summary>Returns the mechanics that cells of one type use.</summary>
    public CellMechanicsConfiguration GetMechanics(int typeId) => CellTypes[typeId].Mechanics ?? Mechanics;

    public string ToJson() => JsonSerializer.Serialize(this, MorphogenesisJsonContext.Instance.ExperimentManifest);

    public static JsonSerializerOptions CreateSerialiserOptions() => new(_serialiserOptions);

    public static ExperimentManifest FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        ExperimentManifest manifest = JsonSerializer.Deserialize(json, MorphogenesisJsonContext.Instance.ExperimentManifest)
            ?? throw new JsonException("The experiment manifest was JSON null.");
        manifest.Validate();
        return manifest;
    }

    public static ExperimentManifest ReadJson(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return FromJson(File.ReadAllText(path));
    }

    private static bool IsIdentifier(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        foreach (char character in value)
        {
            if (!(char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-'))
            {
                return false;
            }
        }

        return true;
    }

    private void ValidateCellTypes()
    {
        if (CellTypes.Length < 2)
        {
            throw new ArgumentException("The medium and at least one biological cell type are required.", nameof(CellTypes));
        }

        HashSet<string> names = new(StringComparer.OrdinalIgnoreCase);
        for (int index = 0; index < CellTypes.Length; index++)
        {
            CellTypeDefinition? type = CellTypes[index];
            if (type is null || type.TypeId != index)
            {
                throw new ArgumentException("Cell type definitions must be ordered by contiguous type ID from zero.", nameof(CellTypes));
            }

            if (string.IsNullOrWhiteSpace(type.Name) || !names.Add(type.Name.Trim()))
            {
                throw new ArgumentException("Cell type names must be non-empty and unique.", nameof(CellTypes));
            }

            if (type.Mechanics is not null)
            {
                if (index == 0)
                {
                    throw new ArgumentException("The medium cannot have mechanics.", nameof(CellTypes));
                }

                ValidateMechanics(type.Mechanics);
            }
        }

        if (CellTypes[0].TypeId != 0 ||
            !CellTypes[0].Name.Equals("Medium", StringComparison.OrdinalIgnoreCase) ||
            Initialiser.TypeAId <= 0 || Initialiser.TypeAId >= CellTypes.Length ||
            (Initialiser.TypeBId is int typeBId &&
                (typeBId <= 0 || typeBId >= CellTypes.Length || typeBId == Initialiser.TypeAId)))
        {
            throw new ArgumentException("Type 0 must be medium and initialiser A/B IDs must name distinct biological types.", nameof(CellTypes));
        }
    }

    private void ValidateContactEnergies()
    {
        if (ContactEnergies.Length != CellTypes.Length)
        {
            throw new ArgumentException("Contact-energy matrix size must equal the number of cell types.", nameof(ContactEnergies));
        }

        for (int row = 0; row < ContactEnergies.Length; row++)
        {
            double[]? values = ContactEnergies[row];
            if (values is null || values.Length != ContactEnergies.Length)
            {
                throw new ArgumentException("Contact-energy matrix must be square and match the cell type count.", nameof(ContactEnergies));
            }

        }

        for (int row = 0; row < ContactEnergies.Length; row++)
        {
            for (int column = 0; column < ContactEnergies.Length; column++)
            {
                if (!double.IsFinite(ContactEnergies[row][column]) || ContactEnergies[row][column] != ContactEnergies[column][row])
                {
                    throw new ArgumentException("Contact energies must be finite and symmetric.", nameof(ContactEnergies));
                }
            }
        }
    }

    private void ValidateMeasurements()
    {
        if (Measurements.EveryMcs <= 0 || Measurements.SnapshotEveryMcs < 0 || Measurements.ValidateInvariantsEveryMcs < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Measurements), "Measurement cadence must be positive; snapshot and invariant cadences cannot be negative.");
        }

        if (!Enum.IsDefined(Measurements.InterfaceNeighbourhood))
        {
            throw new ArgumentException("Measurement neighbourhood is unsupported.", nameof(Measurements));
        }

        if (BoundaryMode == BoundaryMode.Periodic)
        {
            const int minimumDimension = 3;
            if (GridWidth < minimumDimension || GridHeight < minimumDimension)
            {
                throw new ArgumentException("Periodic dimensions alias one of the configured neighbourhood stencils.", nameof(Measurements));
            }
        }
    }

    private static void ValidateMechanics(CellMechanicsConfiguration mechanics)
    {
        if (!double.IsFinite(mechanics.TargetArea) || mechanics.TargetArea < 0 ||
            !double.IsFinite(mechanics.AreaStiffness) || mechanics.AreaStiffness < 0 ||
            !double.IsFinite(mechanics.TargetPerimeter) || mechanics.TargetPerimeter < 0 ||
            !double.IsFinite(mechanics.PerimeterStiffness) || mechanics.PerimeterStiffness < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(mechanics), "Cell targets and stiffnesses must be finite and non-negative.");
        }
    }

    private void ValidateInitialiserFits()
    {
        if ((Initialiser.Kind == InitialiserKind.Lattice) != (Initialiser.Lattice is not null))
        {
            throw new ArgumentException("A lattice is required for the lattice initialiser and not allowed for others.", nameof(Initialiser));
        }

        if (Initialiser.Kind == InitialiserKind.Lattice)
        {
            ValidateLattice(Initialiser.Lattice!);
            return;
        }

        if (Initialiser.Kind == InitialiserKind.RoundAggregate)
        {
            if (!RoundAggregateInitialiser.Fits(Initialiser, GridWidth, GridHeight))
            {
                throw new ArgumentException("The requested round aggregate cannot fit on this lattice.", nameof(Initialiser));
            }

            return;
        }

        int cellWidth = checked((int)Math.Ceiling(StrictMath.Sqrt(Initialiser.ApproximateTargetCellArea)));
        int cellHeight = checked((int)Math.Ceiling((double)Initialiser.ApproximateTargetCellArea / cellWidth));
        bool fits = false;
        for (int columns = 1; columns <= Initialiser.CellCount; columns++)
        {
            int rows = (int)(((long)Initialiser.CellCount + columns - 1) / columns);
            if ((long)columns * cellWidth <= GridWidth && (long)rows * cellHeight <= GridHeight)
            {
                fits = true;
                break;
            }

            if ((long)columns * cellHeight <= GridWidth && (long)rows * cellWidth <= GridHeight)
            {
                fits = true;
                break;
            }
        }

        if (!fits)
        {
            throw new ArgumentException("The requested packed aggregate cannot fit on this lattice.", nameof(Initialiser));
        }
    }

    private void ValidateLattice(LatticeConfiguration lattice)
    {
        int[] cellIds = LatticeRows.Decode(lattice.Rows, GridWidth, GridHeight);
        bool[] present = new bool[Initialiser.CellCount + 1];
        foreach (int cellId in cellIds)
        {
            if (cellId > Initialiser.CellCount)
            {
                throw new ArgumentException($"Lattice cell ID {cellId} is above the cell count {Initialiser.CellCount}.", nameof(Initialiser));
            }

            present[cellId] = true;
        }

        if (present.AsSpan(1).Contains(false))
        {
            throw new ArgumentException("The lattice must contain every cell ID from 1 to the cell count.", nameof(Initialiser));
        }

        if (lattice.CellTypeIds is { } types &&
            (types.Length != Initialiser.CellCount || types.Any(type => type < 1 || type >= CellTypes.Length)))
        {
            throw new ArgumentException("Lattice cell types must give one biological type per cell.", nameof(Initialiser));
        }
    }

    private static JsonSerializerOptions CreateOptions()
    {
        JsonSerializerOptions options = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        };

        options.Converters.Add(new JsonStringEnumConverter<BoundaryMode>(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        options.Converters.Add(new JsonStringEnumConverter<CopyNeighbourhood>(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        options.Converters.Add(new JsonStringEnumConverter<ContactCouplingNeighbourhood>(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        options.Converters.Add(new JsonStringEnumConverter<PerimeterNeighbourhood>(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        options.Converters.Add(new JsonStringEnumConverter<ConnectivityAdjacency>(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        options.Converters.Add(new JsonStringEnumConverter<ExperimentKernel>(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        options.Converters.Add(new JsonStringEnumConverter<InitialiserKind>(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        return options;
    }
}
