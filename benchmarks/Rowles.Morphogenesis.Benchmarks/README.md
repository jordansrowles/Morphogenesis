# Benchmarks

Run these commands from the repository root. Do not run other heavy work at the same time.

## BenchmarkDotNet

```sh
dotnet run -c Release --project benchmarks/Rowles.Morphogenesis.Benchmarks -- --filter '*CanonicalKernelBenchmarks*' --artifacts benchmarks/results/kernel
```

| Class | Measures |
| --- | --- |
| `CanonicalKernelBenchmarks` | The canonical serial kernel |
| `ProposalSpaceBenchmarks` | The canonical kernel against the two `EventClockSimulation` proposal spaces |
| `EndToEndReplicateBenchmarks` | One complete experiment replicate |
| `InitialisationBenchmarks` | Packed aggregate construction |
| `MeasurementBenchmarks` | Tissue measurement |
| `SnapshotBenchmarks` | Snapshot capture |

The scenarios in `BenchmarkScenario.cs` cover a sparse cell, sorting and control tissues, a confluent tissue, walls and grids up to 256×256. Reports go to the ignored `benchmarks/results/` directory.

## JIT and NativeAOT

`Rowles.Morphogenesis.RuntimeProbe` runs fixed scenarios and prints timings, allocations and a hash of the final state. The hashes must be the same under both runtimes.

```sh
dotnet run -c Release --project benchmarks/Rowles.Morphogenesis.RuntimeProbe -- jit 7
dotnet publish benchmarks/Rowles.Morphogenesis.RuntimeProbe -c Release -r linux-x64 -p:PublishAot=true -p:NuGetAudit=false -o benchmarks/results/probe
benchmarks/results/probe/Rowles.Morphogenesis.RuntimeProbe native-aot 7
```

`NuGetAudit=false` is needed because the NativeAOT compiler package that comes with the pinned SDK has a known advisory (CVE-2026-111497). Use the published probe only for local measurement.
