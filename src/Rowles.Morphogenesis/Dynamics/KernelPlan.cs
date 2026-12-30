using Rowles.Morphogenesis.Lattice;
using Rowles.Morphogenesis.Model;

namespace Rowles.Morphogenesis.Dynamics;

internal readonly record struct NeighbourOffset(int Dx, int Dy);

/// <summary>Validated immutable built-in execution data, resolved once outside proposal evaluation.</summary>
internal sealed class KernelPlan
{
    private static readonly NeighbourOffset[] _vonNeumann = CreateOffsets(ContactCouplingNeighbourhood.VonNeumann);
    private static readonly NeighbourOffset[] _moore = CreateOffsets(ContactCouplingNeighbourhood.Moore);
    private readonly NeighbourOffset[] _contactOffsets;
    private readonly NeighbourOffset[] _perimeterOffsets;
    private readonly ContactEnergyMatrix _contactEnergies;

    internal KernelPlan(SimulationConfiguration configuration, ContactEnergyMatrix contactEnergies)
    {
        _contactEnergies = contactEnergies;
        ContactTypeCount = contactEnergies.TypeCount;
        _contactOffsets = configuration.Conventions.ContactCouplingNeighbourhood == ContactCouplingNeighbourhood.Moore ? _moore : _vonNeumann;
        _perimeterOffsets = configuration.Conventions.PerimeterNeighbourhood == PerimeterNeighbourhood.Moore ? _moore : _vonNeumann;
    }

    internal int ContactTypeCount { get; }
    internal ReadOnlySpan<double> ContactValues => _contactEnergies.Values;
    internal ReadOnlySpan<NeighbourOffset> ContactOffsets => _contactOffsets;
    internal ReadOnlySpan<NeighbourOffset> PerimeterOffsets => _perimeterOffsets;

    private static NeighbourOffset[] CreateOffsets(ContactCouplingNeighbourhood neighbourhood)
    {
        NeighbourOffset[] offsets = new NeighbourOffset[StencilGeometry.Count(neighbourhood)];
        for (int index = 0; index < offsets.Length; index++)
        {
            StencilGeometry.ContactOffset(neighbourhood, index, out int dx, out int dy);
            offsets[index] = new NeighbourOffset(dx, dy);
        }
        return offsets;
    }
}
