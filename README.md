# dotnet-benchmarks

A fixed benchmark suite, re-run on every .NET release, **always on the
same machine, always under the same conditions**. The point is not any
single number — it's the ledger: how the same workloads move from
release to release, measured identically. Charts and takeaways live at
[gdhami.net/benchmarks](https://gdhami.net/benchmarks.html).

## Methodology — the part that matters

- **Pinned workloads.** Same code, same fixed random seed (42), same data
  shapes, every run. A workload that changes ends its series and starts a
  new one; nothing is silently edited. Every scenario carries a
  `<remarks>` takeaway in the source — the guidance the site shows is
  auditable next to the code it describes.
- **Pinned hardware.** One physical machine, plugged in. Cloud CI hardware
  varies per run, which turns release-to-release deltas into noise — that
  is why this suite does not run in Actions.
- **Quiet-gated.** `run.ps1` refuses to start unless
  [`scripts/quiet-gate.ps1`](scripts/quiet-gate.ps1) passes: AC power, a
  performance power plan, no running Docker containers, CPU below 5%
  averaged over a minute, 4 GB+ free memory. A busy machine produces no
  numbers, not bad numbers.
- **Median of N runs.** Release-day numbers are the median of three
  back-to-back gated runs (`-Repeat 3`); the site shows the median and the
  spread across runs, so a reader sees both the number and how much to
  trust it. A laptop can throttle late in a long run — medians absorb
  that, and saying so out loud costs nothing.
- **Why:** two early runs of this suite on a loaded machine (Docker,
  ~90 browser tabs, LLM sessions) differed by a median of 3.5% but a
  p90 of 12% and a worst case of 63% with identical code. Those runs are
  kept in `results/` as shakedown evidence and are not part of the ledger.
- [BenchmarkDotNet](https://github.com/dotnet/BenchmarkDotNet) does the
  measuring: warmups, multiple iterations, outlier handling,
  `MemoryDiagnoser` for allocations. Raw full JSON reports are committed
  under `results/` with host info. Audit them.

## The workloads (12 categories, 22 comparison scenarios)

| category | scenarios |
| --- | --- |
| Serialization | STJ reflection vs source-gen vs Newtonsoft, serialize + deserialize, 100 / 10k records |
| Strings & search | StringBuilder vs naive `+=` vs Join; IndexOfAny vs SearchValues vs manual loop |
| Collections | Dictionary vs Frozen vs Immutable vs binary search — hits and misses, 1k / 100k |
| LINQ & loops | for vs foreach vs LINQ vs span; GroupBy vs CountBy vs manual dictionary |
| Regex | interpreted vs Compiled vs source-generated |
| Async machinery | Task vs ValueTask; unbounded vs bounded channels |
| Allocation & buffers | new vs ArrayPool vs stackalloc |
| Hashing & ids | SHA-256 vs XxHash64 vs XxHash3; Guid v4 vs v7 |
| Parsing | int Parse/TryParse/Utf8Parser; DateTime Parse/ParseExact/TryParseExact |
| Numerics & SIMD | scalar vs `Vector<T>` vs TensorPrimitives |
| Reflection & DI | new vs Activator vs compiled expression; transient vs scope-per-resolve vs singleton |
| Encoding & buffers | UTF-8 and Base64, allocating vs buffer reuse |

## Run it

```
run.cmd                   # one quiet-gated run
run.cmd -Repeat 3         # release-day protocol: three runs, site publishes the median
run.cmd -Filter *Json*    # iterate on one category
run.cmd -SkipGate         # dev only — tagged "-dev", never published
```

Results are filed under `results/` and **committed locally — never pushed**
by the script. Review the numbers on the site first. `scripts/schedule-nightly.ps1`
registers an optional 03:00 task that runs the gated protocol and simply
skips busy nights.

MIT licensed. Argue with the numbers — that's what the raw reports are for.
