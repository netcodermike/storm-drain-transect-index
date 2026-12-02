# Storm Drain Transect Index

Tie synthetic drain observations to a route and flag skipped segments and duplicate survey IDs.

![Excerpt of the sample command output](docs/demo.webp)

## Run

Install the .NET 8 SDK and run these commands from the repository root.

```sh
dotnet build --nologo -c Release
dotnet bin/Release/net8.0/App.dll sample.json
```

## Map observations to a route

List route segments in survey order and enter each length in meters.
Each observation provides an ID, segment, offset from that segment's
start, and a condition note. The output sorts observations by cumulative
distance from the route's start. Offsets at either endpoint are accepted.

An observation with an unknown segment or invalid offset is flagged and
excluded from coverage. Repeated IDs are flagged after their first
appearance, even if the first record contains an issue. Segments without a
valid, unique observation are listed in route order. A skipped segment
indicates missing survey coverage.

## Verify

After building, run `python check.py` with Python 3.11 or newer.
The checks cover the sample, edge cases, and invalid inputs.
