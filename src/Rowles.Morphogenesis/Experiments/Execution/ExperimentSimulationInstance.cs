using Rowles.Morphogenesis.Dynamics;

namespace Rowles.Morphogenesis.Experiments.Execution;

public sealed record ExperimentSimulationInstance(
    string ExperimentId,
    string ReplicateId,
    int ReplicateIndex,
    ulong ReplicateSeed,
    ulong InitialisationSeed,
    ulong DynamicsSeed,
    ICellularPottsSimulation Simulation);
