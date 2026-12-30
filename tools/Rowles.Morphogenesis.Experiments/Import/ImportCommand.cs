using Rowles.Morphogenesis.Experiments.Configuration;
using Rowles.Morphogenesis.Initialisation;

namespace Rowles.Morphogenesis.Experiments.Tool.Import;

/// <summary>Builds a manifest whose starting tissue comes from a segmented image.</summary>
internal static class ImportCommand
{
    internal static int Execute(ReadOnlySpan<string> args)
    {
        CommandOptions options = new(args, positionalCount: 1, ["--template", "--output", "--types", "--id"]);
        string templatePath = options.GetPath("--template") ?? throw new ArgumentException("import requires --template <manifest.json>.");
        string outputPath = options.GetPath("--output") ?? throw new ArgumentException("import requires --output <manifest.json>.");
        if (File.Exists(outputPath))
        {
            throw new IOException($"'{outputPath}' already exists.");
        }

        ExperimentManifest template = ExperimentManifest.ReadJson(templatePath);
        PngLabelImage labels = PngLabelImage.Read(Path.GetFullPath(options.Positional[0]));
        PngLabelImage? types = options.GetPath("--types") is { } typesPath ? PngLabelImage.Read(typesPath) : null;
        if (types is not null && (types.Width != labels.Width || types.Height != labels.Height))
        {
            throw new ArgumentException("The type image must have the same size as the label image.");
        }

        LabelImageImport import = LabelImageImporter.Import(labels.Values, labels.Width, types?.Values ?? []);
        ExperimentManifest manifest = Create(
            template, import, options.Get("--id") ?? Path.GetFileNameWithoutExtension(outputPath));
        manifest.Validate();

        // Build the tissue once so that an unusable image fails here rather than in every replicate.
        TissueInitialiser.Create(manifest, seed: 1);
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        File.WriteAllText(outputPath, manifest.ToJson() + "\n");
        Console.WriteLine($"Imported {import.CellCount} cells on a {import.Width}x{import.Height} grid.");
        if (import.SplitLabelCount > 0)
        {
            Console.WriteLine($"{import.SplitLabelCount} cells had separate pieces. The largest piece of each was kept and {import.RemovedSiteCount} pixels became medium.");
        }

        Console.WriteLine($"Mean cell area: {manifest.Initialiser.ApproximateTargetCellArea} pixels. Target area in the template: {string.Join(", ", manifest.CellTypes.Skip(1).Select(type => $"{type.Name} {manifest.GetMechanics(type.TypeId).TargetArea}"))}. Adjust the mechanics if these differ.");
        Console.WriteLine($"Manifest: {outputPath}");
        return 0;
    }

    private static ExperimentManifest Create(ExperimentManifest template, LabelImageImport import, string experimentId)
    {
        InitialiserConfiguration initialiser = template.Initialiser;
        int[]? types = import.Lattice.CellTypeIds;
        long occupied = Rowles.Morphogenesis.Lattice.LatticeRows
            .Decode(import.Lattice.Rows, import.Width, import.Height)
            .LongCount(cellId => cellId != 0);
        return template with
        {
            ExperimentId = experimentId,
            Name = $"{template.Name} from an image",
            GridWidth = import.Width,
            GridHeight = import.Height,
            Initialiser = new InitialiserConfiguration
            {
                Kind = InitialiserKind.Lattice,
                CellCount = import.CellCount,
                ApproximateTargetCellArea = (int)Math.Max(1, Math.Round((double)occupied / import.CellCount)),
                TypeAId = initialiser.TypeAId,
                TypeBId = initialiser.TypeBId,
                TypeAProportion = types is null || initialiser.TypeBId is null
                    ? initialiser.TypeAProportion
                    : (double)types.Count(type => type == initialiser.TypeAId) / types.Length,
                Lattice = import.Lattice
            }
        };
    }
}
