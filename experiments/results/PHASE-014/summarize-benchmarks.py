#!/usr/bin/env python3
"""Recompute nearest-rank percentiles and allocation/GC totals from raw samples."""
import json
import math
from pathlib import Path
import sys

def summary(directory):
    stages = {}
    for stage in ("baseline","optimized"):
        reports = [json.loads((directory/f"{stage}-{r}.json").read_text()) for r in (1,2,3)]
        groups = {}
        for agents in (1000,10000):
            cases = [next(x for x in d["Cases"] if x["Agents"]==agents) for d in reports]
            assert all(x["MeasuredTicks"]==300 and x["WarmupTicks"]==90 for x in cases)
            assert all([s["Tick"] for s in x["Samples"]]==list(range(91,391)) for x in cases)
            assert len({x["ChainSha256"] for x in cases})==1
            samples = [s for c in cases for s in c["Samples"]]
            durations=sorted(s["Milliseconds"] for s in samples)
            assert all(math.isfinite(x) and x>=0 for x in durations)
            rank=lambda p:durations[math.ceil(p*len(durations))-1]
            groups[str(agents)] = dict(samples=len(samples), p50Ms=rank(.5), p95Ms=rank(.95),
                p99Ms=rank(.99), maxMs=max(durations), meanMs=sum(durations)/len(durations),
                over33_333ms=sum(x>1000/30 for x in durations),
                meanAllocatedBytes=sum(s["AllocatedBytes"] for s in samples)/len(samples),
                gcTotals=[sum(c[key] for c in cases) for key in ("Gen0","Gen1","Gen2")],
                workingSetAfterMiBRange=[min(c["WorkingSetAfterBytes"] for c in cases)/2**20,
                                        max(c["WorkingSetAfterBytes"] for c in cases)/2**20],
                processPeakMiBMax=max(c["ProcessPeakWorkingSetBytes"] for c in cases)/2**20,
                processCpuMsRange=[min(c["ProcessCpuMs"] for c in cases),max(c["ProcessCpuMs"] for c in cases)],
                perRunP95Ms=[c["P95Ms"] for c in cases], chainSha256=cases[0]["ChainSha256"],
                finalStateHash=cases[0]["FinalStateHash"])
        stages[stage]=groups
    for agents in ("1000","10000"):
        assert stages["baseline"][agents]["chainSha256"]==stages["optimized"][agents]["chainSha256"]
        assert stages["baseline"][agents]["finalStateHash"]==stages["optimized"][agents]["finalStateHash"]
    return stages

if __name__=="__main__":
    print(json.dumps(summary(Path(sys.argv[1])),indent=2))
