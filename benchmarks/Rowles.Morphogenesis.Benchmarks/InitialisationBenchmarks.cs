using BenchmarkDotNet.Attributes;
using Rowles.Morphogenesis.Initialisation;

namespace Rowles.Morphogenesis.Benchmarks;

[MemoryDiagnoser]
public class InitialisationBenchmarks
{
    private BenchmarkScenario _scenario = null!;

    [ParamsSource(nameof(ScenarioIds))]
    public string ScenarioId { get; set; } = string.Empty;

    public IEnumerable<string> ScenarioIds => BenchmarkScenario.All.Select(scenario => scenario.Id);

    [GlobalSetup]
    public void SelectScenario() => _scenario = BenchmarkScenario.Get(ScenarioId);

    [Benchmark]
    public PackedAggregateInitialisation CreatePackedAggregate() =>
        PackedAggregateInitialiser.Create(_scenario.Manifest, _scenario.Manifest.BaseSeed);
}
