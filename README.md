# Rowles.Morphogenesis

[![CI](https://github.com/jordansrowles/Morphogenesis/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/jordansrowles/Morphogenesis/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/Morphogenesis)](https://www.nuget.org/packages/Morphogenesis)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![Licence](https://img.shields.io/github/license/jordansrowles/Morphogenesis)](LICENSE)

Rowles.Morphogenesis is a CPU-first .NET library for reproducible two-dimensional Cellular Potts Model simulations.

## Architecture

The repository contains two deliberately separate Cellular Potts implementations:

- `Rowles.Morphogenesis.Reference` is an independent mathematical reference implementation. It uses whole-state calculations, deterministic fixtures and topology diagnostics.
- `Rowles.Morphogenesis` is the production Cellular Potts implementation. It uses incremental geometry, hard connectivity constraints, explicit periodic and wall boundaries, and deterministic run replay.

The production implementation is checked against the reference implementation in tests. The reference project is not used in the production simulation path.

The repository also contains a reusable quality-diversity layer:

- `Rowles.Evolution` is a reusable deterministic .NET Grid MAP-Elites library with bounded numeric search, Iso+LineDD variation, archive metrics and checkpoint/resume support. It has no Morphogenesis dependency.
- `Rowles.Morphogenesis.Evolution` adapts Morphogenesis experiments to `Rowles.Evolution` without coupling the generic library back to the simulator.
- `Rowles.StrictMaths` supplies portable elementary functions for reproducibility-sensitive paths.

The experiment framework runs versioned JSON manifests and records measurements, snapshots and provenance. It can:

- start from packed cells, a round tissue, an explicit lattice or a segmented image
- give each cell type its own size, stiffness and contact energies
- run replicates in parallel with the same results as a sequential run
- save progress and continue an interrupted run with an identical trajectory
- measure the shape, contacts and movement of every cell, and export tables as CSV

Matched runs agree statistically with [Artistoo](https://artistoo.net/), an independent simulator; see [`experiments/comparison/README.md`](experiments/comparison/README.md).

The headless runner and canonical experiment pack are documented in [`experiments/README.md`](experiments/README.md). Archived results and their scientific interpretation are documented in [`experiments/results/README.md`](experiments/results/README.md).

## Terminal player

![Two terminal panels playing side by side from the same starting tissue. On the left, one cell type spreads around the other. On the right, the two types mix into a checkerboard.](docs/images/compare.gif)

Watch an experiment in the terminal:

```sh
dotnet run --project tools/Rowles.Morphogenesis.Experiments -c Release -- play experiments/canonical/E02-sorting.json
```

Put two experiments side by side on the same replicate, as shown above:

```sh
dotnet run --project tools/Rowles.Morphogenesis.Experiments -c Release -- compare experiments/canonical/E03-engulfment.json experiments/canonical/E04-checkerboard.json
```

The player re-runs the seeded simulation, so it needs no recording files. See [`experiments/README.md`](experiments/README.md#watching) for the controls.

## Build and test

The repository uses one solution, `Rowles.Morphogenesis.slnx`, and sets the .NET 10 SDK version in `global.json`.

```sh
dotnet restore Rowles.Morphogenesis.slnx
dotnet build Rowles.Morphogenesis.slnx --no-restore --configuration Release
dotnet test Rowles.Morphogenesis.slnx --no-build --no-restore --configuration Release
```

Run the deterministic synthetic baseline and bounded Morphogenesis QD proving campaign with:

```sh
dotnet run --project benchmarks/Rowles.Evolution.Benchmarks --configuration Release
```

Seeded serial runs are intended to be reproducible. A replay record rebuilds a run from its first attempt. A checkpoint stores the complete state and continues from where the run stopped.

## Packages

```sh
dotnet add package Morphogenesis
```

| Package | Project | Contents |
| --- | --- | --- |
| `Morphogenesis` | `src/Rowles.Morphogenesis` | The simulator and experiment framework |
| `Rowles.StrictMaths` | `src/Rowles.StrictMaths` | Portable elementary functions; `Morphogenesis` depends on it |

Both libraries are compatible with NativeAOT. CI checks that a NativeAOT build reaches the same final states as a normal build.

## Licence

MIT; see [`LICENSE`](LICENSE). `Rowles.StrictMaths` adapts algorithms from FDLIBM 5.3, whose notice is kept in [`src/Rowles.StrictMaths/NOTICE`](src/Rowles.StrictMaths/NOTICE).
