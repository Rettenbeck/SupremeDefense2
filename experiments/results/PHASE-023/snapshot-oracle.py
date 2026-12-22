#!/usr/bin/env python3
"""Independent stdlib implementation of the documented canonical state stream.
Checks the actual JSON payload, effective Rules, and independently calculates
every fixture boundary from seed and scheduled commands (no product imports)."""
import copy, hashlib, json, struct, sys
from decimal import Decimal
from pathlib import Path
def pack(fmt,*args): return struct.pack("<"+fmt,*args)
def txt(s):
    b=s.encode("utf-8")
    return pack("I",len(b))+b
def raw(v): return int(Decimal(v)*1_000_000)
def dec(n): return format(Decimal(n)/1_000_000,"f")
def hash_state(root):
    s=root["state"];rng=s["rng"];p=s["pending"];rows=s["entities"]
    versions={"sd2.foundation.tick.v1":1,"sd2.rules.tick.v2":2,"sd2.commands.tick.v3":3}
    v=versions[root["simulationCompatibilityId"]]
    header=txt("SD2.STATE")+pack("I",v)+txt(root["simulationCompatibilityId"])
    if root["rulesHash"] is not None: header+=txt(root["rulesHash"])
    header+=txt(rng["algorithm"])+pack("QiQQIQQQI",int(s["completedTick"]),s["ticksPerSecond"],int(s["seed"]),int(s["nextEntityId"]),1,int(rng["streamId"]),int(rng["state"]),int(rng["increment"]),len(p))
    for x in p: header+=txt(x["type"])+pack("IQQ",x["version"],int(x["dueTick"]),int(x["source"]))
    data=[header,pack("I",len(rows))]
    kinds=["generic","player","team","tower","weapon","projectile","marker"]
    for row in sorted(rows,key=lambda x:int(x["id"])):
        c=row["components"];data.append(pack("QI",int(row["id"]),len(c)))
        for key,x in sorted(c.items()):
            data.append(txt(key)+pack("I",x["version"]))
            name=key.removeprefix("sd2.")
            if name=="attribution": b=pack("QQQ",*(int(x[k]) for k in ("source","owner","team")))
            elif name=="definition": b=txt(x["id"])
            elif name=="kind": b=pack("i",kinds.index(x["value"]))
            elif name=="motion": b=pack("qqii?",raw(x["velocityX"]),raw(x["velocityY"]),x["remainderX"],x["remainderY"],x["emitEcho"])
            elif name=="ownership": b=pack("Q?",int(x["owner"]),x["inheritsParent"])
            elif name in ("parent","target","team"): b=pack("Q",int(x[name]))
            elif name=="position": b=pack("qq",raw(x["x"]),raw(x["y"]))
            elif name=="wallet": b=pack("I",len(x["balances"]))+b"".join(txt(k)+pack("q",raw(v)) for k,v in sorted(x["balances"].items()))
            else: raise ValueError(key)
            data.append(b)
    return hashlib.sha256(b"".join(data)).digest()
def row(id,definition,kind,**components):
    c={"sd2.definition":{"id":definition},"sd2.kind":{"value":kind}}
    c.update({"sd2."+k:v for k,v in components.items()})
    return {"id":str(id),"components":{k:{"version":1,**v} for k,v in c.items()}}
def fixture(rules_hash,t):
    rows=[row(i,"core:team","team") for i in (1,2)]
    paid={3:int(t>=1)+int(t>=218),4:int(t>=217),5:int(t>=400)}
    for player,team in ((3,1),(4,1),(5,2)):
        rows.append(row(player,"lab:controller","player",team={"team":str(team)},wallet={"balances":{"core:gold":str(150-40*paid[player]),"core:energy":str(7-3*paid[player])}}))
    rows.append(row(6,"core:player","player"))
    pos={"x":"10","y":"20"}
    for i,gate in enumerate(("owner","owner","team","enemy","any"),7):
        kw={"ownership":{"owner":"3","inheritsParent":False}} if i<11 else {}
        rows.append(row(i,"lab:"+gate+"_gate","tower",position=pos,**kw))
    displacement,remainder=divmod(t*1_000_001,30)
    rows.append(row(12,"core:fixture_agent","generic",position={"x":dec(100_000_000+displacement),"y":dec(200_000_000-displacement)},motion={"velocityX":"1.000001","velocityY":"-1.000001","remainderX":remainder,"remainderY":-remainder,"emitEcho":False}))
    for tick,player in ((1,3),(217,4),(218,3),(400,5)):
        if t<tick: break
        id=len(rows)+1
        rows.extend([row(id,"core:fixture_tower","tower",position=pos,ownership={"owner":str(player),"inheritsParent":False}),
                     row(id+1,"core:fixture_weapon","weapon",parent={"parent":str(id)},ownership={"owner":"0","inheritsParent":True})])
    pcg=((3+42)*6364136223846793005+3)&((1<<64)-1)
    return {"simulationCompatibilityId":"sd2.commands.tick.v3","rulesHash":rules_hash,
      "state":{"completedTick":str(t),"ticksPerSecond":30,"seed":"42","nextEntityId":str(len(rows)+1),
               "rng":{"algorithm":"pcg-xsh-rr-64-32-v1","streamId":"1","state":str(pcg),"increment":"3"},"pending":[],"entities":rows}}
def main():
    root=json.loads(Path(sys.argv[1]).read_text())
    rules_hash=hashlib.sha256(json.dumps(root["effectiveRules"],sort_keys=True,separators=(",",":"),ensure_ascii=True).encode()).hexdigest()
    assert root["rulesHash"]==rules_hash
    actual=hash_state(root).hex()
    assert actual==root["stateHash"]
    chain=[hash_state(fixture(rules_hash,t)) for t in range(601)]
    assert chain[217].hex()==actual
    # Compare exact semantic representation, including all components.
    expected=fixture(rules_hash,217)["state"]
    assert hash_state({**root,"state":expected})==chain[217]
    out={"rules_sha256":rules_hash,"state_hash_217":actual,"state_hash_600":chain[600].hex(),"chain_sha256":hashlib.sha256(b"".join(chain)).hexdigest()}
    lines=Path(sys.argv[2]).read_text().splitlines()
    for k,v in out.items():
        print(k+"="+v)
        assert k+"="+v in lines,k
    print("SD2_SNAPSHOT_ORACLE_PASS boundaries=601 payload=verified")
if __name__=="__main__":main()
