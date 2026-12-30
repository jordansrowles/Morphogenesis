using Rowles.Morphogenesis.Checkpoints;
using Rowles.Morphogenesis.Energy;
using Rowles.Morphogenesis.Lattice;
using Rowles.Morphogenesis.Model;
using Rowles.Morphogenesis.Random;
using Rowles.Morphogenesis.Topology;
using Rowles.StrictMaths;

namespace Rowles.Morphogenesis.Dynamics;

/// <summary>
/// The reference Cellular Potts dynamics. Each attempt picks a random site and a random neighbour, and may copy the
/// neighbour's cell ID to the site.
/// </summary>
public sealed class SerialSimulation : ICellularPottsSimulation
{
    /// <summary>The kernel identifier recorded in results.</summary>
    public const string KernelId = "canonical-serial-v1";

    private readonly IRandomSource _random;
    private readonly ConnectivityWorkspace _connectivityWorkspace;
    private readonly int[] _initialCellIds;
    private readonly CellReplayParameters[] _initialCells;
    private readonly double[,] _initialContactEnergies;
    private readonly BoundaryMode _initialBoundaryMode;
    private readonly LatticeConventions _initialConventions;

    /// <summary>Creates a simulation with its own random source. It cannot make replay records.</summary>
    /// <param name="state">The starting state, which the simulation then changes.</param>
    /// <param name="random">The random source.</param>
    /// <param name="fluctuationAmplitude">The fluctuation amplitude. Higher values accept more copies that raise the energy; 0 accepts none.</param>
    public SerialSimulation(
        MorphogenesisState state,
        IRandomSource random,
        double fluctuationAmplitude)
    {
        State = state ?? throw new ArgumentNullException(nameof(state));
        _random = random ?? throw new ArgumentNullException(nameof(random));
        if (!double.IsFinite(fluctuationAmplitude) || fluctuationAmplitude < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(fluctuationAmplitude));
        }

        FluctuationAmplitude = fluctuationAmplitude;
        _connectivityWorkspace = new ConnectivityWorkspace(state.SiteCount);
        RandomAlgorithm = random is Xoshiro256StarStar
            ? Xoshiro256StarStar.AlgorithmName
            : random.GetType().FullName ?? random.GetType().Name;

        _initialCellIds = state.GetCellIdsCopy();
        _initialContactEnergies = state.ContactEnergies.ToArray();
        _initialBoundaryMode = state.Configuration.BoundaryMode;
        _initialConventions = state.Configuration.Conventions;
        List<CellReplayParameters> initialCells = [];
        for (int cellId = 1; cellId < state.Cells.Length; cellId++)
        {
            CellRuntime cell = state.Cells[cellId];
            if (cell.IsAlive)
            {
                initialCells.Add(new CellReplayParameters(
                    cellId,
                    cell.CellTypeId,
                    cell.TargetArea,
                    cell.AreaStiffness,
                    cell.TargetPerimeter,
                    cell.PerimeterStiffness));
            }
        }

        _initialCells = initialCells.ToArray();
    }

    /// <summary>Creates a simulation from a seed. The same state and seed always give the same run.</summary>
    /// <param name="state">The starting state, which the simulation then changes.</param>
    /// <param name="seed">The seed of the random generator.</param>
    /// <param name="fluctuationAmplitude">The fluctuation amplitude. Higher values accept more copies that raise the energy; 0 accepts none.</param>
    public SerialSimulation(
        MorphogenesisState state,
        ulong seed,
        double fluctuationAmplitude)
        : this(state, new Xoshiro256StarStar(seed), fluctuationAmplitude)
    {
        Seed = seed;
    }

    string ICellularPottsSimulation.KernelId => KernelId;

    /// <summary>The lattice and cells. Each attempt can change them.</summary>
    public MorphogenesisState State { get; }

    /// <summary>The fluctuation amplitude. It is a model parameter, not a physical temperature.</summary>
    public double FluctuationAmplitude { get; }

    /// <summary>Completed calls to <see cref="RunMcs"/>. Single attempts do not count towards it.</summary>
    public long CompletedMcs { get; private set; }

    /// <summary>Attempts that needed a full search to check that a cell stays in one piece.</summary>
    public long ConnectivityFallbackCount { get; private set; }

    /// <summary>All copy attempts so far.</summary>
    public long AttemptCount { get; private set; }

    /// <summary>The seed, or null for a custom random source or a restored checkpoint.</summary>
    public ulong? Seed { get; }

    /// <summary>The name of the random generator, or its type name for a custom source.</summary>
    public string RandomAlgorithm { get; }

    /// <inheritdoc/>
    public SimulationCheckpoint CreateCheckpoint() =>
        SimulationCheckpoint.Capture(this, _random, FluctuationAmplitude, eventClock: null);

    internal static SerialSimulation Restore(
        MorphogenesisState state,
        IRandomSource random,
        double fluctuationAmplitude,
        long attemptCount,
        long completedMcs,
        long connectivityFallbackCount) =>
        new(state, random, fluctuationAmplitude)
        {
            AttemptCount = attemptCount,
            CompletedMcs = completedMcs,
            ConnectivityFallbackCount = connectivityFallbackCount
        };

    /// <summary>Records the starting point, seed and number of attempts, so that the run can be repeated.</summary>
    /// <exception cref="InvalidOperationException">The simulation was not created from a seed.</exception>
    public SimulationReplayRecord CreateReplayRecord()
    {
        if (Seed is null || RandomAlgorithm != Xoshiro256StarStar.AlgorithmName)
        {
            throw new InvalidOperationException(
                "Deterministic run replay is supported only for simulations created with the seeded xoshiro256** constructor.");
        }

        return new SimulationReplayRecord(
            State.Width,
            State.Height,
            _initialCellIds,
            _initialCells,
            _initialContactEnergies,
            _initialBoundaryMode,
            _initialConventions,
            Seed.Value,
            RandomAlgorithm,
            FluctuationAmplitude,
            AttemptCount,
            CompletedMcs);
    }

    /// <summary>
    /// Creates a simulation at the start of a recorded run. Make <see cref="SimulationReplayRecord.AttemptCount"/>
    /// attempts to reach the recorded state.
    /// </summary>
    /// <param name="record">The recorded run.</param>
    /// <exception cref="NotSupportedException">The record uses another format, model version or random generator.</exception>
    public static SerialSimulation FromReplayRecord(SimulationReplayRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        if (record.ReplayFormatVersion != SimulationReplayRecord.CurrentReplayFormatVersion)
        {
            throw new NotSupportedException($"Unsupported replay format '{record.ReplayFormatVersion}'.");
        }

        if (record.KernelVersion != SimulationReplayRecord.SerialKernelVersion)
        {
            throw new NotSupportedException($"Unsupported serial kernel '{record.KernelVersion}'.");
        }

        if (record.RandomAlgorithm != Xoshiro256StarStar.AlgorithmName)
        {
            throw new NotSupportedException($"Unsupported replay random algorithm '{record.RandomAlgorithm}'.");
        }

        CellDefinition[] cells = record.Cells
            .Select(cell => new CellDefinition(
                cell.CellId,
                cell.CellTypeId,
                cell.TargetArea,
                cell.AreaStiffness,
                cell.TargetPerimeter,
                cell.PerimeterStiffness))
            .ToArray();

        MorphogenesisState state = new(
            record.Width,
            record.Height,
            record.CellIds,
            cells,
            new ContactEnergyMatrix(record.ContactEnergies),
            new SimulationConfiguration(record.BoundaryMode, record.Conventions));

        return new SerialSimulation(state, record.Seed, record.FluctuationAmplitude);
    }

    /// <summary>Makes one copy attempt.</summary>
    public AttemptResult Attempt()
    {
        AttemptCount = checked(AttemptCount + 1);
        int targetIndex = _random.NextInt(State.SiteCount);
        if ((uint)targetIndex >= (uint)State.SiteCount)
        {
            throw new InvalidOperationException("The random source returned a target index outside its requested range.");
        }

        int direction = _random.NextInt(StencilGeometry.Count(State.Configuration.Conventions.CopyNeighbourhood));
        if ((uint)direction >= (uint)StencilGeometry.Count(State.Configuration.Conventions.CopyNeighbourhood))
        {
            throw new InvalidOperationException("The random source returned a copy-neighbour index outside its requested range.");
        }

        StencilGeometry.CopyOffset(State.Configuration.Conventions.CopyNeighbourhood, direction, out int dx, out int dy);
        int sourceIndex = State.Resolve(targetIndex, dx, dy);
        int oldCellId = State.Lattice[targetIndex];
        if (sourceIndex < 0)
        {
            return Rejected(targetIndex, -1, oldCellId, 0, RejectionReason.FixedWall);
        }

        int newCellId = State.Lattice[sourceIndex];
        if (oldCellId == newCellId)
        {
            return new AttemptResult(
                targetIndex,
                sourceIndex,
                oldCellId,
                newCellId,
                AttemptStatus.NoOp,
                RejectionReason.None,
                default,
                null,
                null,
                false);
        }

        bool usedFallback = false;
        if (oldCellId > 0)
        {
            CellRuntime losingCell = State.Cells[oldCellId];
            if (losingCell.Area <= 1)
            {
                return Rejected(targetIndex, sourceIndex, oldCellId, newCellId, RejectionReason.FinalSite);
            }

            ConnectivityEvaluation connectivity = CellConnectivity.EvaluateRemoval(State, targetIndex, _connectivityWorkspace);
            usedFallback = connectivity.UsedGlobalFallback;
            if (usedFallback)
            {
                ConnectivityFallbackCount++;
            }

            if (!connectivity.RemainsConnected)
            {
                return Rejected(targetIndex, sourceIndex, oldCellId, newCellId, RejectionReason.Disconnected, usedFallback);
            }
        }

        MoveEvaluation evaluation = EnergyDeltaCalculator.Evaluate(State, targetIndex, newCellId);
        double probability = AcceptanceProbability(evaluation.Total, FluctuationAmplitude);
        if (evaluation.Total <= 0)
        {
            Commit(targetIndex, oldCellId, newCellId, evaluation);
            return Accepted(targetIndex, sourceIndex, oldCellId, newCellId, evaluation, probability, null, usedFallback);
        }

        double randomValue = _random.NextDouble();
        if (!double.IsFinite(randomValue) || randomValue < 0 || randomValue >= 1)
        {
            throw new InvalidOperationException("The random source must return acceptance values in [0, 1).");
        }

        if (ShouldAccept(probability, randomValue))
        {
            Commit(targetIndex, oldCellId, newCellId, evaluation);
            return Accepted(targetIndex, sourceIndex, oldCellId, newCellId, evaluation, probability, randomValue, usedFallback);
        }

        return new AttemptResult(
            targetIndex,
            sourceIndex,
            oldCellId,
            newCellId,
            AttemptStatus.Rejected,
            RejectionReason.Metropolis,
            evaluation.Terms,
            probability,
            randomValue,
            usedFallback);
    }

    /// <summary>Runs one Monte Carlo step: as many attempts as the lattice has sites.</summary>
    public McsSummary RunMcs()
    {
        int accepted = 0;
        int rejected = 0;
        int noOps = 0;
        long fallbacksBefore = ConnectivityFallbackCount;
        for (int index = 0; index < State.SiteCount; index++)
        {
            AttemptResult result = Attempt();
            switch (result.Status)
            {
                case AttemptStatus.Accepted:
                    accepted++;
                    break;
                case AttemptStatus.Rejected:
                    rejected++;
                    break;
                case AttemptStatus.NoOp:
                    noOps++;
                    break;
            }
        }

        CompletedMcs++;
        int fallbacks = checked((int)(ConnectivityFallbackCount - fallbacksBefore));
        return new McsSummary(State.SiteCount, accepted, rejected, noOps, fallbacks);
    }

    /// <summary>
    /// Returns the probability of accepting a copy: 1 when the energy does not rise, otherwise <c>exp(-deltaH /
    /// fluctuationAmplitude)</c>.
    /// </summary>
    /// <param name="deltaH">The energy change.</param>
    /// <param name="fluctuationAmplitude">The fluctuation amplitude. Higher values accept more copies that raise the energy; 0 accepts none.</param>
    public static double AcceptanceProbability(double deltaH, double fluctuationAmplitude)
    {
        if (double.IsNaN(deltaH))
        {
            throw new ArgumentOutOfRangeException(nameof(deltaH));
        }

        if (!double.IsFinite(fluctuationAmplitude) || fluctuationAmplitude < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(fluctuationAmplitude));
        }

        if (deltaH <= 0)
        {
            return 1;
        }

        if (fluctuationAmplitude == 0)
        {
            return 0;
        }

        return StrictMath.Exp(-deltaH / fluctuationAmplitude);
    }

    /// <summary>Returns whether a random value accepts a copy.</summary>
    /// <param name="probability">The acceptance probability.</param>
    /// <param name="acceptanceRandomValue">A random value from 0 up to, but not including, 1.</param>
    public static bool ShouldAccept(double probability, double acceptanceRandomValue)
    {
        if (!double.IsFinite(probability) || probability < 0 || probability > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(probability));
        }

        if (!double.IsFinite(acceptanceRandomValue) || acceptanceRandomValue < 0 || acceptanceRandomValue >= 1)
        {
            throw new ArgumentOutOfRangeException(nameof(acceptanceRandomValue));
        }

        return acceptanceRandomValue < probability;
    }

    private static AttemptResult Rejected(
        int targetIndex,
        int sourceIndex,
        int oldCellId,
        int newCellId,
        RejectionReason reason,
        bool usedFallback = false) =>
        new(
            targetIndex,
            sourceIndex,
            oldCellId,
            newCellId,
            AttemptStatus.Rejected,
            reason,
            default,
            null,
            null,
            usedFallback);

    private static AttemptResult Accepted(
        int targetIndex,
        int sourceIndex,
        int oldCellId,
        int newCellId,
        MoveEvaluation evaluation,
        double probability,
        double? acceptanceRandomValue,
        bool usedFallback) =>
        new(
            targetIndex,
            sourceIndex,
            oldCellId,
            newCellId,
            AttemptStatus.Accepted,
            RejectionReason.None,
            evaluation.Terms,
            probability,
            acceptanceRandomValue,
            usedFallback);

    private void Commit(int targetIndex, int oldCellId, int newCellId, MoveEvaluation evaluation)
    {
        State.Lattice[targetIndex] = newCellId;
        if (oldCellId > 0)
        {
            State.Cells[oldCellId].Area--;
            State.Cells[oldCellId].Perimeter += evaluation.OldCellPerimeterDelta;
        }

        if (newCellId > 0)
        {
            State.Cells[newCellId].Area++;
            State.Cells[newCellId].Perimeter += evaluation.NewCellPerimeterDelta;
        }
    }
}
