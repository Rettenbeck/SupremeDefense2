#!/usr/bin/env python3
"""Independent stdlib oracle for the 02.2 fixture; no .NET or product imports.
Computes all 601 state hashes and the normalized rules hash using explicit LE
encoding and the expected effects of the documented input batches."""
from decimal import Decimal
import hashlib, json, struct, sys
from pathlib import Path
ROOT = Path(__file__).resolve().parents[3]
def txt(s):
    data = s.encode("utf-8")
    return struct.pack("<I", len(data)) + data
def raw(x):
    return int(Decimal(x) * 1_000_000)
def normal(v):
    n = Decimal(v)
    return "0" if n == 0 else format(n.normalize(), "f")
def normalized_rules():
    doc=json.loads((ROOT/"src/SD2.Rules/Content/default-rules.json").read_text())
    patch=json.loads((ROOT/"src/SD2.Headless/SessionExamples/session-patch.json").read_text())
    # This fixture adds disjoint definitions, no overwrite.
    assert not set(doc["entities"]) & set(patch["entities"])
    doc["entities"].update(patch["entities"])
    for d in doc["entities"].values():
        c=d["components"]
        for name in ("core:position","core:motion"):
            if name in c:
                c[name]={k:normal(v) for k,v in c[name].items()}
        if "core:wallet" in c:
            c["core:wallet"]["balances"]={k:normal(v) for k,v in c["core:wallet"]["balances"].items()}
        if "core:deploy" in c:
            c["core:deploy"]["costs"]={k:normal(v) for k,v in c["core:deploy"]["costs"].items()}
    return doc
def entity(number, definition, kind, owner=None, parent=None, pos=None, team=None, wallet=None):
    f={"definition":txt(definition), "kind":struct.pack("<i",kind)}
    if owner is not None: f["ownership"]=struct.pack("<Q?", *owner)
    if parent is not None: f["parent"]=struct.pack("<Q",parent)
    if pos is not None: f["position"]=struct.pack("<qq",*pos)
    if team is not None: f["team"]=struct.pack("<Q",team)
    if wallet is not None:
        f["wallet"]=struct.pack("<I",len(wallet))+b"".join(txt(k)+struct.pack("<q",raw(v)) for k,v in sorted(wallet.items()))
    return struct.pack("<QI",number,len(f))+b"".join(txt("sd2."+key)+struct.pack("<I",1)+value for key,value in sorted(f.items()))
def state(rules_hash,tick):
    # PCG stream 1 at seed 42, no RNG use by definition deployment.
    pcg=((3+42)*6364136223846793005+3)&((1<<64)-1)
    data=[entity(1,"core:team",2),entity(2,"core:team",2)]
    # At tick 1, two paid deployments by player 3, one by 4, one by 5,
    # one free by player 6; tick 2 paid deployment rejected. No movement.
    for player,team in ((3,1),(4,1),(5,2)):
        paid=0 if tick==0 else (2 if player==3 else 1)
        data.append(entity(player,"lab:controller",1,team=team,wallet={"core:gold":150-40*paid,"core:energy":7-3*paid}))
    data.append(entity(6,"core:player",1))
    pos=(10_000_000,20_000_000)
    for i,defn in enumerate(("owner","owner","team","enemy","any"),7):
        data.append(entity(i,"lab:"+defn+"_gate",3,owner=(3,False) if i<11 else None,pos=pos))
    data.append(entity(12,"core:fixture_unused",0))
    if tick:
        for i,player in enumerate((3,3,4,5,6)):
            root=13+2*i
            data.append(entity(root,"core:fixture_tower",3,owner=(player,False),pos=pos))
            data.append(entity(root+1,"core:fixture_weapon",4,owner=(0,True),parent=root))
    header=(txt("SD2.STATE")+struct.pack("<I",3)+txt("sd2.commands.tick.v3")+txt(rules_hash)+
            txt("pcg-xsh-rr-64-32-v1")+struct.pack("<QiQQIQQQII",tick,30,42,len(data)+1,1,1,pcg,3,0,len(data)))
    return hashlib.sha256(header+b"".join(data)).digest()
def main():
    doc=normalized_rules()
    rules_hash=hashlib.sha256(json.dumps(doc,sort_keys=True,separators=(",",":"),ensure_ascii=True).encode()).hexdigest()
    chain=[state(rules_hash,t) for t in range(601)]
    out={"rules_sha256":rules_hash, **{f"state_hash_{t}":chain[t].hex() for t in (0,1,2,600)},
         "chain_sha256":hashlib.sha256(b"".join(chain)).hexdigest()}
    for k,v in out.items(): print(k+"="+v)
    if len(sys.argv)>1:
        lines=Path(sys.argv[1]).read_text().splitlines()
        for k,v in out.items(): assert k+"="+v in lines,k
        print("SD2_SESSION_ORACLE_PASS boundaries=601")
    if len(sys.argv)>2:
        import jsonschema
        schema=json.loads((ROOT/"src/SD2.Rules/Content/rules.schema.json").read_text())
        jsonschema.Draft202012Validator.check_schema(schema)
        jsonschema.validate(doc,schema)
        actual=json.loads(Path(sys.argv[2]).read_text())
        jsonschema.validate(actual,schema)
        assert actual==doc
        print("SD2_SESSION_SCHEMA_PASS")
if __name__=="__main__":main()
