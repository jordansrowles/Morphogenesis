# Canonical experiment pack

These schema-v1 JSON manifests run through the production library. The canonical cases use the `canonical-serial-v1` kernel. Each scientific value that affects the simulation or measurement is explicit. Result JSON preserves the resolved manifest, random-stream provenance, raw replicate series, failures, snapshots when enabled, and the complete aggregate summary.

## Cases

| Case | Purpose | Main setup |
| --- | --- | --- |
| E00 | Single-cell mechanics smoke test through the experiment runner | One type-A cell, 20×20 periodic lattice, 40 MCS, one replicate |
| E01 low/middle/high | Fluctuation-amplitude sweep with common replicate seeds and initial tissues | 16 cells, 32×32 lattice, 40 MCS, eight replicates per amplitude |
| E02 control/sorting | Main two-type differential-adhesion comparison | 16 cells, 32×32 lattice, 80 MCS, 16 replicates per regime |
| E02 population perturbation | Check that the regime ordering survives a 25% increase in cell count | 20 cells, 36×36 lattice, 80 MCS, 16 replicates per regime |
| E03 control/engulfment | One cell type spreads around the other | 60 cells in a round tissue, 56×56 lattice, 600 MCS, 16 replicates per regime |
| E04 checkerboard | Unlike cells mix | As E03, compared with the E03 control |

E02 conditions share the same base seed, initialiser, cell mechanics, fluctuation amplitude, measurement schedule, and replicate count. Each matched replicate index therefore has the same initial occupancy and A/B assignment, plus the same dynamics seed. The control contact matrix has `J(A,A)=J(B,B)=J(A,B)=2`; the sorting matrix changes only `J(A,B)` to 20. Both use `J(medium,A)=J(medium,B)=10` and `J(medium,medium)=0`. The intended effective type-interface energy is therefore higher in the sorting condition. Acceptance depends on replicate distributions and supporting contact measurements.

E03 and E04 start from the same tissues as the E03 control and change only the contact matrix. In E03 engulfment, contact with the medium costs type A less than type B (4 against 16), so type A should end up on the outside. The primary measurement is type A's share of all contacts with the medium. In E04, contact between unlike cells costs less than contact between like cells (2 against 16), so the unlike-cell contact fraction should rise well above the control.

## Manifest options

All settings are required except the ones in this table. Settings that are left out do not appear in results.

| Setting | Effect |
| --- | --- |
| `cellTypes[].mechanics` | Mechanics for one cell type. Other types use the shared `mechanics`. |
| `initialiser.typeBId` | Leave it out for a tissue with one cell type, and set `typeAProportion` to 1. |
| `initialiser.lattice` | The starting lattice for the `lattice` layout. |
| `measurements.includeCells` | `true` also records every cell. |

`initialiser.kind` selects the starting layout:

| Kind | Layout |
| --- | --- |
| `packedAggregate` | A block of equal rectangular cells |
| `roundAggregate` | A round tissue of irregular cells; with one cell, a single round cell |
| `lattice` | The exact cells in `initialiser.lattice`, usually from `import` |

`kernel` selects how copy attempts are sampled:

| Kernel | Use |
| --- | --- |
| `canonicalSerial` | The reference dynamics. Use it unless speed is a problem. |
| `borderSites`, `directedInterface` | Skip attempts that cannot change anything. They follow the same statistics but not the same trajectory. |

The skipping kernels help when most of the lattice is empty. In a rough check on a busy machine they were about five times faster with ten cells on a 512×512 lattice, and no faster once cells filled a quarter of the lattice.

## Random streams and provenance

The PRNG is `xoshiro256** with SplitMix64`. The `splitmix64-domain-v1` seed policy first derives a replicate seed from the manifest base seed and zero-based replicate index. It derives separate initialisation and dynamics seeds from that replicate seed using fixed domain tags and the SplitMix64 finaliser. If the two domain outputs ever collide, the dynamics seed's low bit is toggled. The derivation code and scheme identifier are in each result JSON.

Per replicate, results record `seed`, `initialisationSeed`, and `dynamicsSeed`. The aggregate `random` object records the PRNG algorithm and seed-derivation scheme once. The initialiser consumes only the initialisation stream; the canonical serial kernel consumes only the dynamics stream. Replicate derivation does not depend on execution order. The same base seed and replicate index therefore preserve the same initial tissue between matched E02 regimes even when their contact energies differ.

## Measurements

The primary metric is heterotypic interface fraction. It counts each unordered Moore-neighbour pair of lattice sites once, excludes pairs within one biological cell, and excludes every pair containing medium. Its denominator is the remaining interface count between distinct biological cells. A zero denominator maps to fraction 0. Supporting measurements include heterotypic and total homotypic pair counts, homotypic contacts by type, total cell-cell contact count, A/B cell counts, area and configured perimeter summaries, and connected type domains. Contacts with the medium are counted separately for each cell type. A type domain is a connected component in the graph whose vertices are biological cells and whose edges are same-type cell interfaces in the configured measurement neighbourhood.

The E02 scientific regression gate keeps heterotypic-interface fraction primary. It also requires higher total homotypic contact under sorting than in the matched initial tissue and control, and requires each sorted replicate to retain more than one quarter of its initial cell-cell interfaces. The latter is a loose guard against catastrophic dispersal.

Cell perimeter uses the configured perimeter stencil and is a lattice-model quantity. With `includeCells`, each sample also lists every cell: area, perimeter, centroid, the long and short axes of the equivalent ellipse, shape index (perimeter divided by the square root of area), neighbours, contacts by kind, displacement, path length and speed. Movement follows cells across periodic edges, so a cell must move less than half the lattice between measurements.

One MCS is an update unit, not physical time. Fluctuation amplitude is not physical temperature. Contact energies are model parameters, not measured molecular adhesion forces.

## Running

From the repository root:

```sh
dotnet run --project tools/Rowles.Morphogenesis.Experiments -- run experiments/canonical/E00-single-cell-relaxation.json
dotnet run --project tools/Rowles.Morphogenesis.Experiments -- run experiments/canonical/E01-fluctuation-middle.json
dotnet run --project tools/Rowles.Morphogenesis.Experiments -- run experiments/canonical/E02-control.json
dotnet run --project tools/Rowles.Morphogenesis.Experiments -- run experiments/canonical/E02-sorting.json
```

Replicates run in parallel, one per processor. Use `--parallel <count>` to change that; the count never affects results. Use `--output <path>` to choose a result file. `--replicates <count>` is a development override; the emitted result contains the resolved override. The tool does not replace seeds implicitly. Its default result path is `artifacts/experiments/<experiment-id>.json`, which Git ignores.

Add `--csv` to write tables next to the result: `<result>.samples.csv` has one row per replicate and measured MCS, and `<result>.cells.csv` has one row per cell when `includeCells` is on.

### Stopping and continuing

```sh
dotnet run --project tools/Rowles.Morphogenesis.Experiments -c Release -- run experiments/canonical/E03-engulfment.json --checkpoint-dir artifacts/checkpoints
```

If the run is interrupted, repeat the same command. It continues from the last save, and the result is identical to that of an uninterrupted run apart from timings. Progress is saved every 100 MCS (change this with `--checkpoint-every <mcs>`) and when you press Ctrl+C. The files are deleted once the result is written.

Checkpoints belong to one manifest and one source commit. The run stops with an error if either has changed.

### Starting from an image

`import` turns a segmented image into a manifest:

```sh
dotnet run --project tools/Rowles.Morphogenesis.Experiments -c Release -- import labels.png --types types.png --template experiments/canonical/E02-sorting.json --output tissue.json
```

`labels.png` needs one value per cell and 0 for the background, which is how tools such as Cellpose and ImageJ export label masks. It must be a greyscale (up to 16-bit) or palette PNG. One pixel becomes one lattice site. If a label covers separate areas, only the largest is kept and the command says so.

`types.png` is optional and holds a cell type ID for each pixel. Without it, types are assigned at random in the template's proportion. Everything else comes from the template, so check that its target area and perimeter suit the size of the imported cells.

The other manifests are run in the same way. The files in `experiments/results` are the archived outputs for the current qualification. Change them only when you mean to replace that record.

## Watching

`play` shows one experiment and `compare` shows two side by side:

```sh
dotnet run --project tools/Rowles.Morphogenesis.Experiments -c Release -- play experiments/canonical/E02-sorting.json --replicate 5
dotnet run --project tools/Rowles.Morphogenesis.Experiments -c Release -- compare experiments/canonical/E02-control.json experiments/canonical/E02-sorting.json
```

Both commands re-run the replicate and keep the frames in memory. Playback can start before the simulation finishes. `--replicate` counts from 1 and matches the number in the replicate ID. Compared experiments must have the same MCS count.

| Key | Action |
| --- | --- |
| Space | Play or pause; at the end, play again |
| Left, Right | Step one frame |
| Page Up, Page Down | Step ten frames |
| Home, End | Go to the first frame or the latest simulated frame |
| Up, Down | Change speed from 0.25x to 8x |
| V | Switch between type, cell and interface views |
| N, P | Next or previous replicate |
| Q, Escape, Ctrl+C | Quit |

Click a cell to inspect it, or drag the slider to seek. The interface view highlights contacts between different cell types.

Use a terminal with 24-bit colour. Each character shows two lattice sites, one above the other. Lattices that do not fit are sampled, and cell outlines are hidden. Every MCS is kept unless the frames would need more than 512 MiB; the player then keeps every second, fourth or later MCS.
