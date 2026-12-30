using Rowles.Morphogenesis.Checkpoints;
using Rowles.Morphogenesis.Model;
using Rowles.Morphogenesis.Random;

namespace Rowles.Morphogenesis.Dynamics.Acceleration;

/// <summary>The copy attempts that an event kernel chooses from.</summary>
public enum ProposalSpaceKind
{
    /// <summary>Every site next to a different cell, the medium or a wall.</summary>
    BorderSites,

    /// <summary>Every ordered pair of neighbouring sites that differ, and every pair across a wall.</summary>
    DirectedInterface
}

/// <summary>
/// Opt-in proposal-space kernel with an integer canonical-equivalent attempt clock.
/// Its geometric sampler approximates the continuous inverse CDF on the PRNG's finite grid;
/// trajectory identity with uniform-lattice sampling is neither expected nor claimed.
/// </summary>
public sealed class EventClockSimulation : ICellularPottsSimulation
{
    /// <summary>The version of the rule that counts skipped attempts.</summary>
    public const string ClockVersion = "geometric-canonical-slots-v1";

    private readonly IRandomSource _random;
    private readonly ProposalRandom _proposalRandom;
    private readonly SerialSimulation _evaluator;
    private readonly InterfaceIndex _index;
    private readonly ProposalSpaceKind _kind;
    private bool _waiting;
    private long _skipsRemaining;

    /// <summary>Creates a simulation from a seed. The same state, seed and kind always give the same run.</summary>
    /// <param name="state">The starting state, which the simulation then changes.</param>
    /// <param name="seed">The seed of the random generator.</param>
    /// <param name="fluctuationAmplitude">The fluctuation amplitude. Higher values accept more copies that raise the energy; 0 accepts none.</param>
    /// <param name="kind">The attempts to choose from.</param>
    public EventClockSimulation(
        MorphogenesisState state,
        ulong seed,
        double fluctuationAmplitude,
        ProposalSpaceKind kind)
        : this(state, new Xoshiro256StarStar(seed), fluctuationAmplitude, kind)
    {
    }

    /// <summary>Creates a simulation with its own random source.</summary>
    /// <param name="state">The starting state, which the simulation then changes.</param>
    /// <param name="random">The random source.</param>
    /// <param name="fluctuationAmplitude">The fluctuation amplitude. Higher values accept more copies that raise the energy; 0 accepts none.</param>
    /// <param name="kind">The attempts to choose from.</param>
    public EventClockSimulation(
        MorphogenesisState state,
        IRandomSource random,
        double fluctuationAmplitude,
        ProposalSpaceKind kind)
        : this(state, random, fluctuationAmplitude, kind, eventProposals: 0, connectivityFallbackCount: 0)
    {
    }

    private EventClockSimulation(
        MorphogenesisState state,
        IRandomSource random,
        double fluctuationAmplitude,
        ProposalSpaceKind kind,
        long eventProposals,
        long connectivityFallbackCount)
    {
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        _random = random ?? throw new ArgumentNullException(nameof(random));
        _kind = kind;
        _index = new InterfaceIndex(state);
        _proposalRandom = new ProposalRandom(random, state.SiteCount, _index.Degree);
        _evaluator = SerialSimulation.Restore(
            state, _proposalRandom, fluctuationAmplitude, eventProposals, completedMcs: 0, connectivityFallbackCount);
    }

    /// <summary>The attempts that this simulation chooses from.</summary>
    public ProposalSpaceKind ProposalSpace => _kind;

    /// <inheritdoc/>
    public string KernelId => GetKernelId(_kind);

    /// <inheritdoc/>
    public MorphogenesisState State => _evaluator.State;

    /// <summary>
    /// All attempts so far, including the skipped ones. It corresponds to the attempt count of
    /// <see cref="SerialSimulation"/>.
    /// </summary>
    public long CanonicalEquivalentAttempts { get; private set; }

    /// <summary>Attempts that were actually evaluated.</summary>
    public long RawEventProposals => _evaluator.AttemptCount;

    /// <summary>Attempts that were skipped because they could not change anything.</summary>
    public long SkippedNoOpAttempts => CanonicalEquivalentAttempts - RawEventProposals;

    /// <summary>Evaluated attempts that turned out to join two sites of the same cell or of the medium.</summary>
    public long RetainedNoOpEvents => NoOpProposals - SkippedNoOpAttempts;

    /// <summary>Evaluated attempts that were rejected for any reason.</summary>
    public long RejectedProposals => HardConstraintRejections + EnergyRejections + FixedWallRejections;

    /// <summary>Evaluated attempts that ended with an exception.</summary>
    public long FailedEventProposals => RawEventProposals - AcceptedCopies - RetainedNoOpEvents - RejectedProposals;

    /// <inheritdoc/>
    public long CompletedMcs => CanonicalEquivalentAttempts / State.SiteCount;

    /// <summary>Attempts that changed the lattice.</summary>
    public long AcceptedCopies { get; private set; }

    /// <summary>Attempts that could not change anything, skipped or not.</summary>
    public long NoOpProposals { get; private set; }

    /// <summary>Attempts that would have removed or split a cell.</summary>
    public long HardConstraintRejections { get; private set; }

    /// <summary>Attempts that raised the energy and were not accepted.</summary>
    public long EnergyRejections { get; private set; }

    /// <summary>Attempts to copy from outside a lattice with walls.</summary>
    public long FixedWallRejections { get; private set; }

    /// <summary>Attempts that needed a full search to check that a cell stays in one piece.</summary>
    public long ConnectivityFallbacks => _evaluator.ConnectivityFallbackCount;

    /// <summary>The number of sites next to a different cell, the medium or a wall.</summary>
    public int BorderSiteCount => _index.BorderSites.Count;

    /// <summary>Labelled unlike-ID and fixed-wall proposals; wall directions are retained rejection events.</summary>
    public int DirectedInterfaceCount => _index.DirectedProposals.Count;

    long ICellularPottsSimulation.AttemptCount => CanonicalEquivalentAttempts;
    long ICellularPottsSimulation.ConnectivityFallbackCount => ConnectivityFallbacks;

    /// <summary>Returns the versioned kernel identifier recorded in results.</summary>
    /// <param name="kind">The attempts that the kernel chooses from.</param>
    public static string GetKernelId(ProposalSpaceKind kind) => kind switch
    {
        ProposalSpaceKind.BorderSites => "border-geometric-v1",
        ProposalSpaceKind.DirectedInterface => "directed-interface-geometric-v1",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    /// <inheritdoc/>
    public SimulationCheckpoint CreateCheckpoint() => SimulationCheckpoint.Capture(
        this,
        _random,
        _evaluator.FluctuationAmplitude,
        new EventClockState(
            _waiting,
            _skipsRemaining,
            _index.BorderSites.ToArray(),
            _index.DirectedProposals.ToArray(),
            RawEventProposals,
            AcceptedCopies,
            NoOpProposals,
            HardConstraintRejections,
            EnergyRejections,
            FixedWallRejections));

    internal static EventClockSimulation Restore(
        MorphogenesisState state,
        IRandomSource random,
        double fluctuationAmplitude,
        ProposalSpaceKind kind,
        EventClockState saved,
        long attemptCount,
        long connectivityFallbackCount)
    {
        if (saved.SkipsRemaining < 0 || saved.EventProposals < 0 || saved.EventProposals > attemptCount)
        {
            throw new ArgumentException("The saved event clock is invalid.", nameof(saved));
        }

        EventClockSimulation simulation = new(state, random, fluctuationAmplitude, kind, saved.EventProposals, connectivityFallbackCount)
        {
            CanonicalEquivalentAttempts = attemptCount,
            AcceptedCopies = saved.AcceptedCopies,
            NoOpProposals = saved.NoOpProposals,
            HardConstraintRejections = saved.HardConstraintRejections,
            EnergyRejections = saved.EnergyRejections,
            FixedWallRejections = saved.FixedWallRejections
        };
        simulation._waiting = saved.Waiting;
        simulation._skipsRemaining = saved.SkipsRemaining;
        simulation._index.BorderSites.Reorder(saved.BorderSites);
        simulation._index.DirectedProposals.Reorder(saved.DirectedProposals);
        return simulation;
    }

    /// <inheritdoc/>
    public McsSummary RunMcs() => Advance(State.SiteCount);

    /// <summary>Advance exactly attempts slots; checkpoint partitioning never resamples pending skips.</summary>
    public McsSummary Advance(int attempts)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(attempts);
        _ = checked(CanonicalEquivalentAttempts + attempts);
        int remaining = attempts;
        int accepted = 0, rejected = 0, noOps = 0;
        long fallbacksBefore = ConnectivityFallbacks;
        while (remaining > 0)
        {
            int members = _kind == ProposalSpaceKind.BorderSites ? BorderSiteCount : DirectedInterfaceCount;
            if (members == 0)
            {
                noOps += remaining;
                NoOpProposals += remaining;
                CanonicalEquivalentAttempts += remaining;
                break;
            }
            if (!_waiting)
            {
                long proposalCount = _kind == ProposalSpaceKind.BorderSites
                    ? State.SiteCount : (long)State.SiteCount * _index.Degree;
                _skipsRemaining = GeometricWaitingTime.Sample(members, proposalCount, _random);
                _waiting = true;
            }
            int skips = (int)Math.Min(_skipsRemaining, remaining);
            _skipsRemaining -= skips;
            remaining -= skips;
            noOps += skips;
            NoOpProposals += skips;
            CanonicalEquivalentAttempts += skips;
            if (remaining == 0) break;

            int target, direction;
            if (_kind == ProposalSpaceKind.BorderSites)
            {
                target = _index.BorderSites.Select(_random);
                direction = _random.NextInt(_index.Degree);
                if ((uint)direction >= (uint)_index.Degree)
                    throw new InvalidOperationException("The random source returned an invalid direction.");
            }
            else
            {
                int edge = _index.DirectedProposals.Select(_random);
                target = edge / _index.Degree;
                direction = edge % _index.Degree;
            }
            _proposalRandom.Prepare(target, direction);
            _waiting = false;
            remaining--;
            CanonicalEquivalentAttempts++;
            AttemptResult result = _evaluator.Attempt();
            switch (result.Status)
            {
                case AttemptStatus.Accepted:
                    accepted++;
                    AcceptedCopies++;
                    _index.UpdateAfterAcceptedCopy(target);
                    break;
                case AttemptStatus.NoOp:
                    noOps++;
                    NoOpProposals++;
                    break;
                case AttemptStatus.Rejected:
                    rejected++;
                    if (result.RejectionReason == RejectionReason.Metropolis) EnergyRejections++;
                    else if (result.RejectionReason == RejectionReason.FixedWall) FixedWallRejections++;
                    else HardConstraintRejections++;
                    break;
            }
        }
        return new McsSummary(attempts, accepted, rejected, noOps, checked((int)(ConnectivityFallbacks - fallbacksBefore)));
    }

    private sealed class ProposalRandom(IRandomSource acceptanceRandom, int siteCount, int degree) : IRandomSource
    {
        private int _target;
        private int _direction;
        private int _draw;

        internal void Prepare(int target, int direction)
        {
            _target = target;
            _direction = direction;
            _draw = 0;
        }

        public int NextInt(int exclusiveUpperBound)
        {
            if (_draw == 0 && exclusiveUpperBound == siteCount)
            {
                _draw++;
                return _target;
            }
            if (_draw == 1 && exclusiveUpperBound == degree)
            {
                _draw++;
                return _direction;
            }
            throw new InvalidOperationException("The event evaluator changed its proposal draw contract.");
        }

        public double NextDouble()
        {
            if (_draw != 2) throw new InvalidOperationException("Acceptance preceded proposal resolution.");
            return acceptanceRandom.NextDouble();
        }
    }
}
