# dotnet-benchmarks

A fixed benchmark suite, re-run on every .NET release, **always on the
same machine**. The point is not any single number — it's the ledger:
how the same eight workloads move from release to release, measured
under identical conditions. Charts live at
[gdhami.net/benchmarks](https://gdhami.net/benchmarks.html).

## Methodology, the part that matters

- The workloads are **pinned**: same code, same fixed random seed
  (42), same data shapes, every run. Changes to a workload end its
  history and start a new series — they're never silently edited.
- The hardware is **pinned**: one physical machine, plugged in, no
  thermal throttling excuses. Cloud CI hardware varies per run, which
  turns release-to-release deltas into noise — that's why this suite
  doesn't run in Actions.
- [BenchmarkDotNet](https://github.com/dotnet/BenchmarkDotNet) does
  the measuring: warmups, multiple iterations, statistical outlier
  handling, `MemoryDiagnoser` for allocations.
- Raw full JSON reports are committed under `results/`, host info
  included. Audit them.

## The workloads

| class | what it measures |
| --- | --- |
| `Json` | System.Text.Json serialize + deserialize of 1k records |
| `Linq` | Where/Select/Sum and GroupBy over 10k records |
| `Collections` | Dictionary fill + lookup, 10k string keys |
| `Text` | StringBuilder report vs interpolation + Join |
| `Regexes` | source-generated regex over 5k lines |
| `Sorting` | Array.Sort of 100k ints |
| `Hashing` | SHA-256 of 1 MB |
| `Allocation` | small-object churn (GC pressure) |

## Run it

```
run.cmd
```

Runs the full suite against net9.0 and net10.0, files the JSON
reports under `results/`, and commits locally. Expect it to take a
while — that's BenchmarkDotNet being careful.

MIT licensed. Argue with the numbers — that's what the raw reports
are for.
