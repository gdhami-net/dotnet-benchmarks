"""Files the latest BenchmarkDotNet full-JSON export under results/.

Usage: python scripts/collect.py <sdk-version>
Layout: results/<utc-date>-sdk<version>/<original-report-name>.json
The raw reports keep full host info (CPU, OS, runtime) so the site
generator — and anyone auditing the numbers — sees exactly what ran.
"""
import glob
import os
import shutil
import sys
from datetime import datetime, timezone

sdk = sys.argv[1] if len(sys.argv) > 1 else "unknown"
root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
reports = sorted(glob.glob(os.path.join(root, "BenchmarkDotNet.Artifacts", "results", "*-report-full.json")))
if not reports:
    sys.exit("no *-report-full.json found under BenchmarkDotNet.Artifacts/results")

stamp = datetime.now(timezone.utc).strftime("%Y-%m-%d")
dest = os.path.join(root, "results", f"{stamp}-sdk{sdk}")
os.makedirs(dest, exist_ok=True)
for r in reports:
    shutil.copy2(r, dest)
    print(f"filed {os.path.basename(r)} -> results/{os.path.basename(dest)}/")
print(f"{len(reports)} report(s) filed")
