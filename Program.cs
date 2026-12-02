using System.Text.Json;

try
{
    if (args.Length != 1)
        throw new ArgumentException("Pass one path to a JSON input file, such as sample.json.");
    string path = Path.GetFullPath(args[0]);
    using var data = JsonDocument.Parse(File.ReadAllText(path));
    Console.WriteLine(JsonSerializer.Serialize(
        Analyze(data.RootElement),
        new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    return 0;
}
catch (Exception error) when (error is IOException or JsonException or FormatException
                               or ArgumentException or InvalidOperationException
                               or KeyNotFoundException or ArithmeticException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}

static string RequiredText(JsonElement item, string property)
{
    string? value = item.GetProperty(property).GetString();
    if (string.IsNullOrWhiteSpace(value))
        throw new ArgumentException($"{property} needs a value.");
    return value;
}

static object Analyze(JsonElement input)
{
    string route = RequiredText(input, "route");
    var segments = new Dictionary<string, (decimal Start, decimal Length)>(StringComparer.Ordinal);
    decimal cursor = 0;
    foreach (var row in input.GetProperty("segments").EnumerateArray())
    {
        decimal length = row.GetProperty("lengthM").GetDecimal();
        if (length is <= 0 or > 1_000_000m)
            throw new ArgumentException("Segment length must be greater than zero and at most 1,000,000 m.");
        if (!segments.TryAdd(RequiredText(row, "id"), (cursor, length)))
            throw new ArgumentException("Segment IDs must be unique.");
        cursor += length;
    }
    if (segments.Count == 0)
        throw new ArgumentException("The route must contain at least one segment.");
    var issues = new List<object>();
    var covered = new HashSet<string>(StringComparer.Ordinal);
    var used = new HashSet<string>(StringComparer.Ordinal);
    var located = new List<DrainObservation>();
    int rowNumber = 0;
    foreach (var row in input.GetProperty("observations").EnumerateArray())
    {
        rowNumber++;
        string id = RequiredText(row, "id");
        string segment = RequiredText(row, "segment");
        string condition = RequiredText(row, "condition");
        decimal offset = row.GetProperty("offsetM").GetDecimal();
        bool duplicate = !used.Add(id);
        if (duplicate)
            issues.Add(new { Kind = "duplicate-survey-id", Row = rowNumber, Id = id, Segment = segment });
        if (!segments.TryGetValue(segment, out var span))
        {
            issues.Add(new { Kind = "unknown-segment", Row = rowNumber, Id = id, Segment = segment });
        }
        else if (offset < 0 || offset > span.Length)
        {
            issues.Add(new { Kind = "offset-outside-segment", Row = rowNumber, Id = id, Segment = segment,
                OffsetM = offset, SegmentLengthM = span.Length });
        }
        else if (!duplicate)
        {
            located.Add(new DrainObservation(id, segment, offset, span.Start + offset, condition));
            covered.Add(segment);
        }
    }
    var missing = segments.Where(pair => !covered.Contains(pair.Key))
        .OrderBy(pair => pair.Value.Start)
        .Select(pair => new { Segment = pair.Key, StartM = pair.Value.Start, LengthM = pair.Value.Length }).ToArray();
    return new { Route = route, RouteLengthM = cursor, SegmentCount = segments.Count, CoveredSegmentCount = covered.Count,
        LocatedCount = located.Count, SkippedSegmentCount = missing.Length, IssueCount = issues.Count,
        SkippedSegments = missing, Issues = issues,
        Observations = located.OrderBy(row => row.ChainageM).ThenBy(row => row.Id, StringComparer.Ordinal) };
}

sealed record DrainObservation(string Id, string Segment, decimal OffsetM, decimal ChainageM, string Condition);
