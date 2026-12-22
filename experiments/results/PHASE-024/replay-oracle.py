#!/usr/bin/env python3
"""Independent 02.4 fixture verification; no product/.NET imports.
Reuse the 02.3 independent Python canonical-state implementation, verify every
wire command and hash, then compare actual fresh-process output byte for byte
to the independently generated boundary list."""
import hashlib, importlib.util, json, sys
from pathlib import Path
sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parent
spec=importlib.util.spec_from_file_location("snapshot_oracle",HERE.parent/"PHASE-023/snapshot-oracle.py")
oracle=importlib.util.module_from_spec(spec);spec.loader.exec_module(oracle)
actions={1:(3,7),217:(4,9),218:(3,8),219:(3,8),400:(5,10)}
def main():
    directory=Path(sys.argv[1])
    full=json.loads((directory/"replay-full.json").read_text())
    suffix=json.loads((directory/"replay-suffix.json").read_text())
    rules=full["start"]["effectiveRules"]
    rh=hashlib.sha256(json.dumps(rules,sort_keys=True,separators=(",",":"),ensure_ascii=True).encode()).hexdigest()
    chain=[oracle.hash_state(oracle.fixture(rh,t)) for t in range(601)]
    for name,log,first in (("full",full,0),("suffix",suffix,217)):
        assert log["kind"]=="sd2.replay" and log["formatVersion"]==1
        start=log["start"]
        assert start["effectiveRules"]==rules and start["rulesHash"]==rh
        assert start["simulationMods"]==[] and start["state"]["completedTick"]==str(first)
        assert start["stateHash"]==chain[first].hex()==oracle.hash_state(start).hex()
        assert log["endTick"]=="600" and len(log["ticks"])==600-first
        for t,row in enumerate(log["ticks"],first+1):
            expected=[]
            if t in actions:
                actor,source=actions[t]
                expected=[dict(type="sd2.deploy-definition",version=1,sequence=1,actingPlayer=str(actor),source=str(source),offsetX="0",offsetY="0")]
            assert row["tick"]==str(t) and row["commands"]==expected and row["stateHash"]==chain[t].hex(),t
        expected_hash=hashlib.sha256(b"".join(chain[first:])).hexdigest()
        expected_lines=[f"{t}={chain[t].hex()}" for t in range(first,601)]+["chain_sha256="+expected_hash,"SD2_REPLAY_CHAIN_PASS"]
        for config in ("Release","Debug"):
            assert (directory/f"chain-{name}-{config}.txt").read_text().splitlines()==expected_lines,(name,config)
        print(f"{name}_boundaries={601-first} chain_sha256={expected_hash}")
    assert full["ticks"][217:]==suffix["ticks"]
    print("SD2_REPLAY_ORACLE_PASS files=2 processes=4 hash_comparisons=1970")
if __name__=="__main__":main()
