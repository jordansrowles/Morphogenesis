using Rowles.Morphogenesis.Dynamics;
using Rowles.Morphogenesis.Dynamics.Acceleration;

namespace Rowles.Morphogenesis.Experiments.Configuration;

/// <summary>
/// How copy attempts are sampled. The kernels follow the same statistics but not the same trajectories.
/// </summary>
public enum ExperimentKernel
{
    /// <summary>Samples every lattice site. This is the reference dynamics.</summary>
    CanonicalSerial,

    /// <summary>Samples only sites on a cell border and skips the attempts that cannot change anything.</summary>
    BorderSites,

    /// <summary>Samples only pairs of unlike sites and skips the attempts that cannot change anything.</summary>
    DirectedInterface
}

/// <summary>Extensions for <see cref="ExperimentKernel"/>.</summary>
public static class ExperimentKernelExtensions
{
    /// <summary>Returns the versioned kernel identifier recorded in experiment results.</summary>
    public static string GetKernelId(this ExperimentKernel kernel) => kernel switch
    {
        ExperimentKernel.CanonicalSerial => SerialSimulation.KernelId,
        ExperimentKernel.BorderSites => EventClockSimulation.GetKernelId(ProposalSpaceKind.BorderSites),
        ExperimentKernel.DirectedInterface => EventClockSimulation.GetKernelId(ProposalSpaceKind.DirectedInterface),
        _ => throw new ArgumentOutOfRangeException(nameof(kernel))
    };
}
