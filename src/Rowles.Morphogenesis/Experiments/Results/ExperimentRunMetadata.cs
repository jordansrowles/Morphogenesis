using System.Text.Json.Serialization;

namespace Rowles.Morphogenesis.Experiments.Results;

/// <summary>The software and machine that produced a result.</summary>
/// <param name="SoftwareVersion">The version of this library.</param>
/// <param name="SoftwareCommit">The source commit, if known.</param>
/// <param name="RuntimeVersion">The .NET runtime version.</param>
/// <param name="SdkVersion">The .NET SDK version, if known.</param>
/// <param name="OperatingSystem">The operating system.</param>
/// <param name="Architecture">The processor architecture.</param>
/// <param name="KernelId">The versioned kernel identifier.</param>
/// <param name="SourceTreeState">Whether the source had uncommitted changes: clean, dirty or unknown.</param>
/// <param name="Parallelism">How many replicates could run at the same time.</param>
public sealed record ExperimentRunMetadata(
    string SoftwareVersion,
    string? SoftwareCommit,
    string RuntimeVersion,
    string? SdkVersion,
    string OperatingSystem,
    string Architecture,
    string KernelId,
    string SourceTreeState,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Parallelism = null);
