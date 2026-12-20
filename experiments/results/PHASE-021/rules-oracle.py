#!/usr/bin/env python3
"""Independent reference for the 02.1 demo using stdlib JSON/decimal/struct.
Computes normalized Rules hashes and the S0/S30 rule-bound state hashes.
Optional jsonschema check validates only structural schema, not semantics."""
import copy
from decimal import Decimal
import hashlib
import json
from pathlib import Path
import struct
import sys

ROOT = Path(__file__).resolve().parents[3]
def merge(target, patch):
    out = copy.deepcopy(target) if isinstance(target, dict) else {}
    for key, value in patch.items():
        if value is None:
            out.pop(key, None)
        elif isinstance(value, dict):
            out[key] = merge(out.get(key), value)
        else:
            out[key] = copy.deepcopy(value)
    return out

def normalize(doc):
    doc = copy.deepcopy(doc)
    for definition in doc["entities"].values():
        for key in ("core:position", "core:motion"):
            values = definition["components"].get(key, {})
            for field, value in values.items():
                number = Decimal(value)
                values[field] = "0" if number == 0 else format(number.normalize(), "f")
    return doc

def digest(doc):
    return hashlib.sha256(json.dumps(normalize(doc), sort_keys=True, separators=(",", ":"), ensure_ascii=True).encode()).hexdigest()

def txt(s):
    b=s.encode()
    return struct.pack("<I", len(b))+b

def entity(number, definition, kind, owner=None, parent=None, pos=None, motion=None, team=None):
    fields = {"definition":txt(definition), "kind":struct.pack("<i",kind)}
    if owner is not None: fields["ownership"]=struct.pack("<Q?", *owner)
    if parent is not None: fields["parent"]=struct.pack("<Q",parent)
    if pos is not None: fields["position"]=struct.pack("<qq",*pos)
    if motion is not None: fields["motion"]=struct.pack("<qqii?",*motion)
    if team is not None: fields["team"]=struct.pack("<Q",team)
    return struct.pack("<QI",number,len(fields))+b"".join(txt("sd2."+key)+struct.pack("<I",1)+value for key,value in sorted(fields.items()))

def state(rules_hash,tick):
    # PCG stream 1, two seed warmup steps, no draws by empty commands.
    initial=((3+42)*6364136223846793005+3)&((1<<64)-1)
    header=(txt("SD2.STATE")+struct.pack("<I",2)+txt("sd2.rules.tick.v2")+txt(rules_hash)+
            txt("pcg-xsh-rr-64-32-v1")+struct.pack("<QiQQIQQQII",tick,30,42,8,1,1,initial,3,0,7))
    data=[entity(1,"core:team",2),entity(2,"core:player",1,team=1),
          entity(3,"core:fixture_tower",3,owner=(2,False),pos=(10_000_000,20_000_000)),
          entity(4,"core:fixture_weapon",4,owner=(0,True),parent=3),
          entity(5,"lab:secondary_weapon",4,owner=(0,True),parent=3)]
    for j in range(2):
        vx,vy=3_250_000,-1_000_001
        dx=vx*tick//30
        dy=-(abs(vy*tick)//30)
        data.append(entity(6+j,"core:fixture_agent",0,owner=(2,False),
                    pos=(100_000_000+j*10_000_000+dx,200_000_000+dy),
                    motion=(vx,vy,vx*tick-30*dx,vy*tick-30*dy,False)))
    return hashlib.sha256(header+b"".join(data)).hexdigest()

def main():
    base=json.loads((ROOT/"src/SD2.Rules/Content/default-rules.json").read_text())
    a=json.loads((ROOT/"src/SD2.Headless/RulesExamples/patch-a.json").read_text())
    b=json.loads((ROOT/"src/SD2.Headless/RulesExamples/patch-b.json").read_text())
    ab,ba=merge(merge(base,a),b),merge(merge(base,b),a)
    hashes={"default_rules_sha256":digest(base),"patch_AB_rules_sha256":digest(ab),"patch_BA_rules_sha256":digest(ba)}
    hashes.update({f"rules_state_hash_{t}":state(hashes["patch_AB_rules_sha256"],t) for t in (0,30)})
    for k,v in hashes.items(): print(k+"="+v)
    if len(sys.argv)>1:
        text=Path(sys.argv[1]).read_text().splitlines()
        for k,v in hashes.items(): assert k+"="+v in text, k
        print("SD2_RULES_ORACLE_PASS")
    if len(sys.argv)>2:
        import jsonschema
        schema=json.loads((ROOT/"src/SD2.Rules/Content/rules.schema.json").read_text())
        jsonschema.Draft202012Validator.check_schema(schema)
        for doc in (base,ab,ba,json.loads(Path(sys.argv[2]).read_text())):
            jsonschema.validate(normalize(doc),schema)
        print("SD2_RULES_SCHEMA_PASS documents=4")

if __name__=="__main__": main()
