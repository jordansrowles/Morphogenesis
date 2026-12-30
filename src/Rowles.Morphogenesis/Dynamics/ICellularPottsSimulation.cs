using Rowles.Morphogenesis.Checkpoints;
using Rowles.Morphogenesis.Model;

namespace Rowles.Morphogenesis.Dynamics;

/// <summary>A running simulation, whichever kernel drives it.</summary>
public interface ICellularPottsSimulation
{
    /// <summary>The versioned identifier of the kernel, as recorded in results.</summary>
    string KernelId { get; }

    /// <summary>The lattice and cells. Each step changes them.</summary>
    MorphogenesisState State { get; }

    /// <summary>Copy attempts so far, including the attempts an event kernel skipped.</summary>
    long AttemptCount { get; }

    /// <summary>Completed Monte Carlo steps. One step makes as many copy attempts as the lattice has sites.</summary>
    long CompletedMcs { get; }

    /// <summary>Attempts that needed a full search to check that a cell stays in one piece.</summary>
    long ConnectivityFallbackCount { get; }

    /// <summary>Runs one Monte Carlo step.</summary>
    McsSummary RunMcs();

    /// <summary>Captures everything needed to continue this simulation with an identical trajectory.</summary>
    SimulationCheckpoint CreateCheckpoint();
}
