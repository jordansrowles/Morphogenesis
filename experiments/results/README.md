# Canonical experiment run record

The eleven adjacent result files contain the resolved manifests, deterministic seed provenance, raw replicate measurements, enabled snapshots and summaries recomputed from the raw data. The archives were generated from the clean source revision below and contain 137 successful replicates in total: one for E00, 24 for E01, 64 for E02, 32 for E03 and 16 for E04.

## Source and run environment

- Source commit: `dcde204df5c319001596d726297accea5654a5af`; source tree state: `clean`.
- .NET SDK: `10.0.403`; .NET runtime: `10.0.14`; production assembly: `1.0.0.0`.
- Host: Debian GNU/Linux 13 (trixie), Linux X64.
- Execution: `canonical-serial-v1`, with up to three replicates at a time. The number does not affect results.
- PRNG: `xoshiro256** with SplitMix64`. SplitMix64 expands each seed into the four xoshiro state words.
- Experiment seed policy: `splitmix64-domain-v1`.

The seed policy derives replicate seed `r` as `Mix(baseSeed + 0x9E3779B97F4A7C15 × (replicateIndex + 1))`, with unchecked 64-bit arithmetic and the SplitMix64 finaliser. It derives separate initialisation and dynamics seeds as `Mix(r XOR domainTag)`, using the fixed `INITIAL1` and `DYNAMIC1` tags. If those two derived values collide, the low bit of the dynamics seed is toggled. Each result records the base seed, replicate seeds, both derived seeds and the exact random algorithm.

E00 uses base seed `1000`. Every other manifest uses base seed `20260929`. The result reader recomputes replicate seeds, derived seeds and every aggregate statistic from raw replicate data. The archive tests also require clean source provenance, a common source commit, successful replicates, correct measurement and snapshot schedules, valid snapshots, and identical initial tissues for matched conditions.

## Canonical cases and parameters

All experiments use periodic boundaries, von Neumann copy proposals, Moore contact and perimeter stencils, von Neumann connectivity checks, and Moore interface measurements. E00 uses area target 16 with stiffness 1.25. E01 and E02 use area target 16 with stiffness 1. The E01 and E02 cell perimeter target is 44 with stiffness 0.1. E00 measures at MCS zero, every five MCS and its final state; snapshots are taken at MCS zero, every ten MCS and the final state. E01 and E02 measure at MCS zero, their configured cadence and the final state; their snapshot cadence is disabled.

| Case | Setup | Grid | MCS | Replicates | Fluctuation | Base seed |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| E00 | One type-A cell; smoke case | 20×20 | 40 | 1 | 8 | 1000 |
| E01 low | 16 cells; fluctuation sweep | 32×32 | 40 | 8 | 2 | 20260929 |
| E01 middle | 16 cells; fluctuation sweep | 32×32 | 40 | 8 | 8 | 20260929 |
| E01 high | 16 cells; fluctuation sweep | 32×32 | 40 | 8 | 24 | 20260929 |
| E02 control | 16 cells; equal cell-cell contacts | 32×32 | 80 | 16 | 12 | 20260929 |
| E02 sorting | 16 cells; higher A-B contact | 32×32 | 80 | 16 | 12 | 20260929 |
| E02 control perturbation | 20 cells; equal cell-cell contacts | 36×36 | 80 | 16 | 12 | 20260929 |
| E02 sorting perturbation | 20 cells; higher A-B contact | 36×36 | 80 | 16 | 12 | 20260929 |
| E03 control | 60 cells, round tissue; equal cell-cell contacts | 56×56 | 600 | 16 | 12 | 20260929 |
| E03 engulfment | 60 cells, round tissue; medium contact cheaper for A | 56×56 | 600 | 16 | 12 | 20260929 |
| E04 checkerboard | 60 cells, round tissue; unlike contacts cheapest | 56×56 | 600 | 16 | 12 | 20260929 |

E03 and E04 use the same mechanics as E02 and start from irregular cells in a disc. Their contact matrices, ordered medium/A/B, are `[[0,10,10],[10,4,4],[10,4,4]]` for the control, `[[0,4,16],[4,4,10],[16,10,4]]` for engulfment and `[[0,10,10],[10,16,2],[10,2,16]]` for the checkerboard. They measure every 100 MCS.

The packed initialiser places equal numbers of type-A and type-B cells in E01 and E02. All cells have target area 16. In E02 the control contact matrix, ordered medium/A/B, is `[[0,10,10],[10,2,2],[10,2,2]]`; the sorting matrix changes only the symmetric A-B and B-A terms to 20. Matched control and sorting replicates use the same initialisation seed, dynamics seed, initial cell occupancy and type assignment. Only the contact-energy matrix differs within each matched pair.

## Measurements and scientific outcomes

The primary metric is the heterotypic interface fraction. It counts every unordered Moore-neighbour pair of lattice sites once, excludes pairs within a single biological cell and pairs containing medium, then divides heterotypic cell-cell pairs by all remaining cell-cell pairs. A zero denominator yields zero. The JSON files retain the raw numerator and denominator. Supporting measurements include homotypic contacts by type, total cell-cell interfaces, accepted-attempt fraction, cell counts, area and configured perimeter summaries, and connected type domains.

Statistics use successful replicates and report count, mean, median, sample standard deviation, minimum and maximum. The full-run summaries are:

| Case | Final heterotypic fraction: mean | Median | Sample SD | Range | Accepted-attempt fraction: mean |
| --- | ---: | ---: | ---: | ---: | ---: |
| E01 low | 0.55285 | 0.53726 | 0.06689 | 0.44867–0.63774 | 0.01432 |
| E01 middle | 0.52570 | 0.53780 | 0.10120 | 0.33333–0.68182 | 0.03962 |
| E01 high | 0.57161 | 0.52290 | 0.11032 | 0.45603–0.78049 | 0.06057 |
| E02 control, 16 cells | 0.52575 | 0.49742 | 0.12025 | 0.35783–0.79286 | 0.04625 |
| E02 sorting, 16 cells | 0.16227 | 0.16751 | 0.03003 | 0.11583–0.22870 | 0.04202 |
| E02 control, 20 cells | 0.54017 | 0.55929 | 0.09867 | 0.30362–0.71618 | 0.04588 |
| E02 sorting, 20 cells | 0.16543 | 0.16723 | 0.04043 | 0.08696–0.22393 | 0.04113 |

At both populations, the sorting median is below the control median by at least 0.15: the observed gaps are `0.32992` for 16 cells and `0.39206` for 20 cells. The full-run ranges are also separated: the sorting maximum remains below the control minimum by `0.12913` and `0.07969`, respectively. The reduced scientific regression uses 50 MCS and eight replicates per condition and retains the `0.15` median-gap threshold.

The supporting anti-dispersal gate requires the sorting median total homotypic interface count to exceed both its matched initial value and the final control value. Those medians are 119 initially, 187 under sorting and 142 in the 16-cell control; for the population perturbation they are 156.5, 257.5 and 167.5. Every full-run sorted replicate retains more than one quarter of its starting cell-cell interfaces: the minimum observed retention is `71.7%` at 16 cells and `81.4%` at 20 cells. These thresholds are intentionally loose and guard against catastrophic dispersal.

The E01 accepted-attempt fraction rises with fluctuation amplitude. Its heterotypic fraction is not monotone, so these results do not support a monotone sorting claim for E01. E00 preserved its one cell through 40 MCS; final area was 9 lattice sites and configured perimeter was 32. E00 is a mechanics and runner smoke case, not a biological calibration.

E03 and E04 were compared with the E03 control on the same 16 starting tissues:

| Case | Unlike-cell contact fraction: mean | Range | Type A share of medium contacts: mean | Range | Mean number of type B domains |
| --- | ---: | ---: | ---: | ---: | ---: |
| E03 control | 0.52635 | 0.44291–0.58530 | 0.47851 | 0.30636–0.62202 | 3.69 |
| E03 engulfment | 0.21699 | 0.19300–0.27862 | 0.99283 | 0.96445–1.00000 | 1.06 |
| E04 checkerboard | 0.92714 | 0.91853–0.93810 | 0.50231 | 0.42442–0.56667 | 5.88 |

At the start, type A held 0.493 of the medium contacts on average and the unlike-cell contact fraction was 0.513. Under the engulfment contacts, type A ended up on nearly all of the outer surface in every replicate. Under the checkerboard contacts, unlike contacts dominated in every replicate. Neither range overlaps the control. The reduced regression repeats both checks with 150 MCS and eight replicates.

## Comparison with Artistoo

E02 has been compared numerically with Artistoo from identical starting tissues. With the same rules, the two programs agree within sampling error. See [`../comparison/README.md`](../comparison/README.md).

## Limits

Timings and allocations in the files depend on the host and its load. They are not benchmarks.

One MCS is an update unit, not physical time. Fluctuation amplitude is not physical temperature. Contact energies are model parameters, not measured molecular adhesion forces. The conclusions are limited to these manifests, seeds, mechanics and measurement definitions.
