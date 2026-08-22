"""Files the latest BenchmarkDotNet full-JSON export under results/.

Usage: python scripts/collect.py <sdk-version> [tag]
Layout: results/<utc-date>-<hhmm>-sdk<version>-<tag>/<report>.json
The tag carries the suite version and run index (e.g. suite-v3-run2); the
site generator groups runs of the same SDK+suite and publishes the median.
Raw reports keep full host info so anyone can audit exactly what ran.
"""
import glob
import os
import shutil
import sys
from datetime import datetime, timezone

sdk = sys.argv[1] if len(sys.argv) > 1 else "unknown"
tag = sys.argv[2] if len(sys.argv) > 2 else "untagged"
root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
reports = sorted(glob.glob(os.path.join(root, "BenchmarkDotNet.Artifacts", "results", "*-report-full.json")))
if not reports:
    sys.exit("no *-report-full.json found under BenchmarkDotNet.Artifacts/results")

stamp = datetime.now(timezone.utc).strftime("%Y-%m-%d-%H%M")
dest = os.path.join(root, "results", f"{stamp}-sdk{sdk}-{tag}")
os.makedirs(dest, exist_ok=True)
for r in reports:
    shutil.copy2(r, dest)
    print(f"filed {os.path.basename(r)} -> results/{os.path.basename(dest)}/")
print(f"{len(reports)} report(s) filed")
