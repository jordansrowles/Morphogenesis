using Rowles.Morphogenesis.Checkpoints;
using Rowles.Morphogenesis.Model;

namespace Rowles.Morphogenesis.Dynamics;

/// <summary>A running simulation, whichever kernel drives it.</summary>
public interface ICellularPottsSimulation
{
    string KernelId { get; }

    MorphogenesisState State { get; }

    /// <summary>Copy attempts so far, including the attempts an event kernel skipped.</summary>
    long AttemptCount { get; }

    long CompletedMcs { get; }

    long ConnectivityFallbackCount { get; }

    McsSummary RunMcs();

    /// <summary>Captures everything needed to continue this simulation with an identical trajectory.</summary>
    SimulationCheckpoint CreateCheckpoint();
}
