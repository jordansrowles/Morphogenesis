# Morphogenesis

Reproducible two-dimensional Cellular Potts Model simulations for .NET. The same seed gives the same result on every platform.

```sh
dotnet add package Morphogenesis
```

```csharp
using Rowles.Morphogenesis.Dynamics;
using Rowles.Morphogenesis.Lattice;
using Rowles.Morphogenesis.Model;

// One 3×3 cell in the middle of a 12×12 grid. Site value 0 is the medium.
int[] sites = new int[144];
for (int y = 4; y < 7; y++)
{
    for (int x = 4; x < 7; x++)
    {
        sites[(y * 12) + x] = 1;
    }
}

MorphogenesisState state = new(
    12,
    12,
    sites,
    [new CellDefinition(CellId: 1, CellTypeId: 1, TargetArea: 16, AreaStiffness: 1, TargetPerimeter: 44, PerimeterStiffness: 0.1)],
    new ContactEnergyMatrix(new double[,] { { 0, 10 }, { 10, 2 } }),
    SimulationConfiguration.PeriodicCanonical);

SerialSimulation simulation = new(state, seed: 42, fluctuationAmplitude: 12);
for (int step = 0; step < 100; step++)
{
    simulation.RunMcs();
}

Console.WriteLine(state.GetCellState(1).Area);
```

`ExperimentManifest` and `ExperimentRunner` run complete experiments with replicates, measurements and JSON results. Example manifests are in the [repository](https://github.com/jordansrowles/Morphogenesis/tree/main/experiments/canonical).

The library is compatible with NativeAOT.
