using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using FileForge.Core.Models;
using FileForge.Infrastructure.Search;

if (args.Length > 0 && args[0] == "transfer-beta") return await TransferBetaBenchmark.Run(args);

var scenarios = new Dictionary<string, (int Files, int Terms)>(StringComparer.OrdinalIgnoreCase)
{
    ["small"] = (1_000, 10), ["daily"] = (10_000, 100),
    ["large"] = (100_000, 1_000), ["stress"] = (1_000_000, 5_000)
};
if (args.Length != 1 || !scenarios.TryGetValue(args[0], out var scenario))
{
    Console.Error.WriteLine("Usage: FileForge.Benchmarks <small|daily|large|stress>");
    return 2;
}
var root = Path.Combine(Path.GetTempPath(), "FileForge-bench-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancellation.Cancel(); };
try
{
    var generation = Stopwatch.StartNew();
    var folders = Math.Min(100, scenario.Files / 100);
    for (var folder = 0; folder < folders; folder++) Directory.CreateDirectory(Path.Combine(root, $"batch-{folder:D3}"));
    for (var i = 0; i < scenario.Files; i++)
    {
        cancellation.Token.ThrowIfCancellationRequested();
        var name = $"{i % scenario.Terms:D6} - Product {i:D7}.dat";
        using var file = File.Create(Path.Combine(root, $"batch-{i % folders:D3}", name));
    }
    generation.Stop();
    var terms = Enumerable.Range(0, scenario.Terms).Select(i => (string?)i.ToString("D6", CultureInfo.InvariantCulture)).ToArray();
    var options = new SearchOptions { Mode = MatchMode.ProductCode, Extensions = ["dat"] };
    // Warm the runtime with a nonrecursive scan; dataset generation is excluded from search duration.
    await new FileSearchEngine().SearchAsync(SearchRequest.Single(root, "warmup", new() { Recursive = false }));
    var report = await new FileSearchEngine().SearchAsync(new(root, terms, options), cancellationToken: cancellation.Token);
    var valid = report.Summary.Status == SearchStatus.Completed && report.Summary.UniqueFiles == scenario.Files &&
        report.Summary.InspectedElements == scenario.Files + folders && report.Summary.FoundTerms == scenario.Terms &&
        report.Results.All(x => x.MatchedTerms.Count == 1 && x.Name.StartsWith(x.MatchedTerms[0] + " - ", StringComparison.Ordinal)) &&
        report.Terms.All(x => x.MatchCount == scenario.Files / scenario.Terms);
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        Scenario = args[0], Files = scenario.Files, Terms = scenario.Terms, Mode = options.Mode.ToString(),
        Runtime = RuntimeInformation.FrameworkDescription, OS = RuntimeInformation.OSDescription,
        Architecture = RuntimeInformation.ProcessArchitecture.ToString(), Processors = Environment.ProcessorCount,
        GenerationMilliseconds = generation.Elapsed.TotalMilliseconds, SearchMilliseconds = report.Summary.Duration.TotalMilliseconds,
        report.Summary.InspectedElements, report.Summary.UniqueFiles, report.Summary.FoundTerms,
        report.Summary.Errors, Status = report.Summary.Status.ToString(), AccuracyPassed = valid,
        MatchedAssociations = report.Terms.Sum(x => x.MatchCount),
        PeakWorkingSetBytes = Process.GetCurrentProcess().PeakWorkingSet64
    }, new JsonSerializerOptions { WriteIndented = true }));
    return valid ? 0 : 1;
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("Benchmark cancelled.");
    return 130;
}
finally
{
    var full = Path.GetFullPath(root);
    var parent = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath()));
    if (Path.GetDirectoryName(full) != parent || !Path.GetFileName(full).StartsWith("FileForge-bench-", StringComparison.Ordinal))
        throw new InvalidOperationException("Unexpected benchmark cleanup path.");
    Directory.Delete(full, true);
}
