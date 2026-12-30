using Rowles.Morphogenesis.Dynamics;

namespace Rowles.Morphogenesis.Experiments.Execution;

/// <summary>A replicate that is ready to run.</summary>
/// <param name="ExperimentId">The experiment ID from the manifest.</param>
/// <param name="ReplicateId">The experiment ID and the replicate number, which starts at 1.</param>
/// <param name="ReplicateIndex">The replicate index, from 0.</param>
/// <param name="ReplicateSeed">The replicate seed.</param>
/// <param name="InitialisationSeed">The seed of the starting tissue.</param>
/// <param name="DynamicsSeed">The seed of the simulation.</param>
/// <param name="Simulation">The simulation at its starting tissue.</param>
public sealed record ExperimentSimulationInstance(
    string ExperimentId,
    string ReplicateId,
    int ReplicateIndex,
    ulong ReplicateSeed,
    ulong InitialisationSeed,
    ulong DynamicsSeed,
    ICellularPottsSimulation Simulation);
