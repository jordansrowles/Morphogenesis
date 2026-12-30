using Rowles.Morphogenesis.Dynamics;
using Rowles.Morphogenesis.Diagnostics;
using Rowles.Morphogenesis.Energy;
using Rowles.Morphogenesis.Lattice;
using Rowles.Morphogenesis.Topology;

namespace Rowles.Morphogenesis.Model;

/// <summary>
/// The lattice and cells of a simulation. A simulation owns its state and changes it, so do not read the state from
/// another thread while the simulation runs.
/// </summary>
public sealed class MorphogenesisState
{
    private readonly int[] _lattice;
    internal readonly CellRuntime[] Cells;

    /// <summary>Creates a state from a lattice of cell IDs.</summary>
    /// <param name="width">The lattice width in sites.</param>
    /// <param name="height">The lattice height in sites.</param>
    /// <param name="cellIds">The cell ID of every site, row by row. ID 0 is the medium.</param>
    /// <param name="cells">One definition for every cell on the lattice.</param>
    /// <param name="contactEnergies">The contact energies between cell types.</param>
    /// <param name="configuration">The boundary and neighbourhoods. Defaults to <see cref="SimulationConfiguration.PeriodicCanonical"/>.</param>
    /// <exception cref="ArgumentException">The lattice and cells do not match, a cell is empty or in several pieces, or the lattice is too small for a periodic neighbourhood.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A dimension, cell ID, cell type or cell parameter is out of range.</exception>
    public MorphogenesisState(
        int width,
        int height,
        int[] cellIds,
        IReadOnlyList<CellDefinition> cells,
        ContactEnergyMatrix contactEnergies,
        SimulationConfiguration? configuration = null)
    {
        ArgumentNullException.ThrowIfNull(cellIds);
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(contactEnergies);
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Lattice dimensions must be positive.");
        }

        Width = width;
        Height = height;
        SiteCount = checked(width * height);
        if (cellIds.Length != SiteCount)
        {
            throw new ArgumentException("The flat lattice length must equal width × height.", nameof(cellIds));
        }

        Configuration = configuration ?? SimulationConfiguration.PeriodicCanonical;
        ContactEnergies = contactEnergies;
        ValidateConfiguration();
        ValidatePeriodicStencils();
        KernelPlan = new KernelPlan(Configuration, contactEnergies);

        int largestId = 0;
        for (int index = 0; index < cells.Count; index++)
        {
            ValidateDefinition(cells[index], contactEnergies.TypeCount);
            largestId = Math.Max(largestId, cells[index].CellId);
        }

        _lattice = (int[])cellIds.Clone();
        Cells = new CellRuntime[checked(largestId + 1)];
        for (int index = 0; index < cells.Count; index++)
        {
            CellDefinition definition = cells[index];
            if (Cells[definition.CellId].IsAlive)
            {
                throw new ArgumentException($"Cell ID {definition.CellId} has duplicate metadata.", nameof(cells));
            }

            Cells[definition.CellId] = new CellRuntime
            {
                CellTypeId = definition.CellTypeId,
                IsAlive = true,
                TargetArea = definition.TargetArea,
                AreaStiffness = definition.AreaStiffness,
                TargetPerimeter = definition.TargetPerimeter,
                PerimeterStiffness = definition.PerimeterStiffness
            };
        }

        for (int index = 0; index < _lattice.Length; index++)
        {
            int cellId = _lattice[index];
            if (cellId < 0 || cellId >= Cells.Length || (cellId > 0 && !Cells[cellId].IsAlive))
            {
                throw new ArgumentException($"Lattice site {index} refers to unregistered cell ID {cellId}.", nameof(cellIds));
            }

            if (cellId > 0)
            {
                Cells[cellId].Area++;
            }
        }

        for (int cellId = 1; cellId < Cells.Length; cellId++)
        {
            if (Cells[cellId].IsAlive && Cells[cellId].Area == 0)
            {
                throw new ArgumentException($"Live cell ID {cellId} must occupy at least one lattice site.", nameof(cells));
            }
        }

        for (int index = 0; index < _lattice.Length; index++)
        {
            int cellId = _lattice[index];
            if (cellId == 0)
            {
                continue;
            }

            int perimeter = 0;
            for (int offsetIndex = 0; offsetIndex < StencilGeometry.Count(Configuration.Conventions.PerimeterNeighbourhood); offsetIndex++)
            {
                StencilGeometry.PerimeterOffset(Configuration.Conventions.PerimeterNeighbourhood, offsetIndex, out int dx, out int dy);
                int neighbour = Resolve(index, dx, dy);
                if (neighbour < 0 || _lattice[neighbour] != cellId)
                {
                    perimeter++;
                }
            }

            Cells[cellId].Perimeter += perimeter;
        }

        int[] initialComponents = CellConnectivity.CountComponentsByCell(this);
        for (int cellId = 1; cellId < Cells.Length; cellId++)
        {
            if (Cells[cellId].IsAlive && initialComponents[cellId] != 1)
            {
                throw new ArgumentException($"Initial cell ID {cellId} must be connected under the configured adjacency.", nameof(cellIds));
            }
        }
    }

    /// <summary>The lattice width in sites.</summary>
    public int Width { get; }

    /// <summary>The lattice height in sites.</summary>
    public int Height { get; }

    /// <summary>The number of lattice sites.</summary>
    public int SiteCount { get; }

    /// <summary>One more than the highest cell ID. Some IDs below it may be unused.</summary>
    public int CellCapacity => Cells.Length;

    /// <summary>The boundary and neighbourhoods.</summary>
    public SimulationConfiguration Configuration { get; }

    /// <summary>The contact energies between cell types.</summary>
    public ContactEnergyMatrix ContactEnergies { get; }

    /// <summary>Returns the cell ID at a site, or 0 for the medium.</summary>
    public int CellIdAt(int x, int y)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height)
        {
            throw new ArgumentOutOfRangeException(nameof(x), "The requested site is outside the lattice.");
        }

        return _lattice[y * Width + x];
    }

    /// <summary>Returns the cell ID at a site, or 0 for the medium.</summary>
    /// <param name="linearIndex">The site index: <c>y * Width + x</c>.</param>
    public int CellIdAt(int linearIndex)
    {
        if ((uint)linearIndex >= (uint)SiteCount)
        {
            throw new ArgumentOutOfRangeException(nameof(linearIndex));
        }

        return _lattice[linearIndex];
    }

    /// <summary>Returns the state of a cell.</summary>
    /// <param name="cellId">The cell ID.</param>
    /// <exception cref="ArgumentOutOfRangeException">There is no such cell.</exception>
    public CellState GetCellState(int cellId)
    {
        if (cellId <= 0 || cellId >= Cells.Length || !Cells[cellId].IsAlive)
        {
            throw new ArgumentOutOfRangeException(nameof(cellId), "The ID does not identify a live biological cell.");
        }

        return CreateCellState(cellId);
    }

    /// <summary>Gets the state of a cell, or returns false when there is no such cell.</summary>
    /// <param name="cellId">The cell ID.</param>
    /// <param name="state">The state of the cell when it exists.</param>
    public bool TryGetCellState(int cellId, out CellState state)
    {
        if (cellId <= 0 || cellId >= Cells.Length || !Cells[cellId].IsAlive)
        {
            state = default;
            return false;
        }

        state = CreateCellState(cellId);
        return true;
    }

    /// <summary>Copies the cell ID of every site, row by row.</summary>
    /// <param name="destination">A span with room for <see cref="SiteCount"/> values.</param>
    public void CopyCellIdsTo(Span<int> destination)
    {
        if (destination.Length < SiteCount)
        {
            throw new ArgumentException("The destination must contain at least one element per lattice site.", nameof(destination));
        }

        _lattice.AsSpan().CopyTo(destination);
    }

    /// <summary>Returns the cell ID of every site, row by row, in a new array.</summary>
    public int[] GetCellIdsCopy() => (int[])_lattice.Clone();

    /// <summary>Calculates the total energy from the whole lattice. This is slow and meant for checks.</summary>
    public HamiltonianBreakdown RecomputeHamiltonian() => InvariantValidator.RecomputeHamiltonian(this);

    /// <summary>Checks the lattice and the stored cell data against a full recalculation.</summary>
    /// <exception cref="InvalidOperationException">The state is inconsistent.</exception>
    public void ValidateInvariants() => InvariantValidator.Validate(this);

    internal int CellTypeId(int cellId) => cellId == 0 ? 0 : Cells[cellId].CellTypeId;

    internal int Resolve(int linearIndex, int dx, int dy)
    {
        int x = linearIndex % Width + dx;
        int y = linearIndex / Width + dy;
        if ((uint)x < (uint)Width && (uint)y < (uint)Height)
        {
            return y * Width + x;
        }

        if (Configuration.BoundaryMode == BoundaryMode.Wall)
        {
            return -1;
        }

        x %= Width;
        y %= Height;
        if (x < 0)
        {
            x += Width;
        }

        if (y < 0)
        {
            y += Height;
        }

        return y * Width + x;
    }

    internal KernelPlan KernelPlan { get; }

    internal int[] Lattice => _lattice;

    private CellState CreateCellState(int cellId)
    {
        CellRuntime cell = Cells[cellId];
        return new CellState(
            cellId,
            cell.CellTypeId,
            cell.IsAlive,
            cell.Area,
            cell.Perimeter,
            cell.TargetArea,
            cell.AreaStiffness,
            cell.TargetPerimeter,
            cell.PerimeterStiffness);
    }

    private void ValidateConfiguration()
    {
        if (!Enum.IsDefined(Configuration.BoundaryMode) ||
            !Enum.IsDefined(Configuration.Conventions.CopyNeighbourhood) ||
            !Enum.IsDefined(Configuration.Conventions.ContactCouplingNeighbourhood) ||
            !Enum.IsDefined(Configuration.Conventions.PerimeterNeighbourhood) ||
            !Enum.IsDefined(Configuration.Conventions.ConnectivityAdjacency))
        {
            throw new ArgumentOutOfRangeException(nameof(Configuration), "Configuration contains an unsupported boundary or stencil.");
        }
    }

    private void ValidatePeriodicStencils()
    {
        if (Configuration.BoundaryMode != BoundaryMode.Periodic)
        {
            return;
        }

        ValidatePeriodicStencil(StencilGeometry.Count(Configuration.Conventions.CopyNeighbourhood),
            (int index, out int x, out int y) => StencilGeometry.CopyOffset(Configuration.Conventions.CopyNeighbourhood, index, out x, out y));
        ValidatePeriodicStencil(StencilGeometry.Count(Configuration.Conventions.ContactCouplingNeighbourhood),
            (int index, out int x, out int y) => StencilGeometry.ContactOffset(Configuration.Conventions.ContactCouplingNeighbourhood, index, out x, out y));
        ValidatePeriodicStencil(StencilGeometry.Count(Configuration.Conventions.PerimeterNeighbourhood),
            (int index, out int x, out int y) => StencilGeometry.PerimeterOffset(Configuration.Conventions.PerimeterNeighbourhood, index, out x, out y));
        ValidatePeriodicStencil(StencilGeometry.Count(Configuration.Conventions.ConnectivityAdjacency),
            (int index, out int x, out int y) => StencilGeometry.ConnectivityOffset(Configuration.Conventions.ConnectivityAdjacency, index, out x, out y));
    }

    private void ValidatePeriodicStencil(int count, OffsetProvider getOffset)
    {
        HashSet<int> neighbours = [];
        for (int offsetIndex = 0; offsetIndex < count; offsetIndex++)
        {
            getOffset(offsetIndex, out int dx, out int dy);
            int x = dx % Width;
            int y = dy % Height;
            if (x < 0)
            {
                x += Width;
            }

            if (y < 0)
            {
                y += Height;
            }

            int index = y * Width + x;
            if (index == 0 || !neighbours.Add(index))
            {
                throw new ArgumentException("A periodic stencil aliases lattice sites for these dimensions.", nameof(Configuration));
            }
        }
    }

    private static void ValidateDefinition(CellDefinition definition, int typeCount)
    {
        if (definition.CellId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(definition), "Biological cell IDs must be positive.");
        }

        if ((uint)definition.CellTypeId >= (uint)typeCount)
        {
            throw new ArgumentOutOfRangeException(nameof(definition), "Cell type IDs must index the contact matrix.");
        }

        if (!double.IsFinite(definition.TargetArea) || definition.TargetArea < 0 ||
            !double.IsFinite(definition.AreaStiffness) || definition.AreaStiffness < 0 ||
            !double.IsFinite(definition.TargetPerimeter) || definition.TargetPerimeter < 0 ||
            !double.IsFinite(definition.PerimeterStiffness) || definition.PerimeterStiffness < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(definition), "Targets and stiffnesses must be finite and non-negative.");
        }
    }

    private delegate void OffsetProvider(int index, out int x, out int y);
}
