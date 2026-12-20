#!/usr/bin/env python3
"""Run the built Debug/Release CLI in fresh processes and compare every hash.
Optional diagnostic harness (Python standard library); not required to run SD2."""
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import importlib.util

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
spec = importlib.util.spec_from_file_location("oracle", HERE/"canonical-oracle.py")
oracle = importlib.util.module_from_spec(spec)
spec.loader.exec_module(oracle)

def run(output):
    output.mkdir(parents=True, exist_ok=True)
    records = []
    baseline = {}
    for seed in (42,99):
        expected = list(oracle.hashes(64,seed,600))
        digest = hashlib.sha256(b"".join(expected)).hexdigest()
        expected_lines = [f"{i}={h.hex()}" for i,h in enumerate(expected)]
        for config in ("Debug","Release"):
            app = ROOT/"src"/"SD2.Headless"/"bin"/config/"net10.0"/"SD2.Headless.dll"
            for order in ("forward","reverse"):
                for repeat in (1,2):
                    args = ["dotnet",str(app),"--chain","--seed",str(seed)]
                    if order=="reverse": args.append("--reverse")
                    p = subprocess.run(args,cwd=ROOT,capture_output=True,timeout=60,check=True)
                    if p.stderr: raise RuntimeError(p.stderr.decode())
                    lines = p.stdout.decode("utf-8").splitlines()
                    assert len(lines)==606 and lines[3:604]==expected_lines, (seed,config,order,repeat)
                    assert lines[-2:]==["chain_sha256="+digest,"SD2_CHAIN_PASS"]
                    if seed in baseline: assert p.stdout==baseline[seed], (seed,config,order,repeat)
                    else: baseline[seed]=p.stdout
                    if order=="forward" and repeat==1:
                        (output/f"chain-{config}-{seed}.txt").write_bytes(p.stdout)
                    records.append(dict(seed=seed,configuration=config,order=order,repeat=repeat,
                                        exitCode=p.returncode,boundaries=601,chainSha256=digest,
                                        stdoutSha256=hashlib.sha256(p.stdout).hexdigest(),
                                        everyTickMatchesOracle=True))
    assert baseline[42]!=baseline[99]
    (output/"process-chain-checks.json").write_text(json.dumps(records,indent=2)+"\n")
    print(f"SD2_PROCESS_CHAIN_PASS processes={len(records)} hash_comparisons={len(records)*601}")

if __name__=="__main__":
    run(Path(sys.argv[1]).resolve())
