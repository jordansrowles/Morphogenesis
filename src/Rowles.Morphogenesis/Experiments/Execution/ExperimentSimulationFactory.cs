using Rowles.Morphogenesis.Dynamics;
using Rowles.Morphogenesis.Dynamics.Acceleration;
using Rowles.Morphogenesis.Experiments.Configuration;
using Rowles.Morphogenesis.Experiments.Random;
using Rowles.Morphogenesis.Initialisation;
using Rowles.Morphogenesis.Model;

namespace Rowles.Morphogenesis.Experiments.Execution;

/// <summary>Creates the simulations that a manifest describes.</summary>
public static class ExperimentSimulationFactory
{
    /// <summary>Creates one replicate at its starting tissue.</summary>
    /// <param name="manifest">The experiment.</param>
    /// <param name="replicateIndex">The replicate index, from 0.</param>
    public static ExperimentSimulationInstance Create(
        ExperimentManifest manifest,
        int replicateIndex)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        manifest.Validate();
        if ((uint)replicateIndex >= (uint)manifest.ReplicateCount)
        {
            throw new ArgumentOutOfRangeException(nameof(replicateIndex));
        }

        string replicateId = $"{manifest.ExperimentId}-r{replicateIndex + 1:D4}";
        ulong replicateSeed = ReplicateSeedDerivation.Derive(manifest.BaseSeed, replicateIndex);
        ulong initialisationSeed = ExperimentSeedDerivation.DeriveInitialisation(replicateSeed);
        ulong dynamicsSeed = ExperimentSeedDerivation.DeriveDynamics(replicateSeed);
        MorphogenesisState state = TissueInitialiser.Create(manifest, initialisationSeed);
        ICellularPottsSimulation simulation = manifest.Kernel switch
        {
            ExperimentKernel.CanonicalSerial => new SerialSimulation(state, dynamicsSeed, manifest.FluctuationAmplitude),
            ExperimentKernel.BorderSites => new EventClockSimulation(
                state, dynamicsSeed, manifest.FluctuationAmplitude, ProposalSpaceKind.BorderSites),
            ExperimentKernel.DirectedInterface => new EventClockSimulation(
                state, dynamicsSeed, manifest.FluctuationAmplitude, ProposalSpaceKind.DirectedInterface),
            _ => throw new ArgumentException($"Kernel '{manifest.Kernel}' is not supported.", nameof(manifest))
        };

        return new ExperimentSimulationInstance(
            manifest.ExperimentId,
            replicateId,
            replicateIndex,
            replicateSeed,
            initialisationSeed,
            dynamicsSeed,
            simulation);
    }
}
