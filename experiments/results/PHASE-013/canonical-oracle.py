#!/usr/bin/env python3
"""Independent reference for the 01.3 CLI fixture hashes. Python stdlib only.
Uses closed-form position after n ticks; no ECS, production code, or per-tick loop."""
import hashlib
import struct
import sys

MASK = (1 << 64) - 1
SCALE = 1_000_000

def u32(v): return struct.pack("<I", v)
def i32(v): return struct.pack("<i", v)
def u64(v): return struct.pack("<Q", v)
def i64(v): return struct.pack("<q", v)
def text(v):
    encoded = v.encode("utf-8")
    return u32(len(encoded)) + encoded

def comp(name, payload):
    return text("sd2." + name) + u32(1) + payload

def entity(identifier, *components):
    # All component IDs are encoded in sorted order before their payload.
    return u64(identifier) + u32(len(components)) + b"".join(comp(name, data) for name, data in sorted(components))

def kind(k): return "kind", i32(k)
def owner(p): return "ownership", u64(p) + b"\x00"
def team(t): return "team", u64(t)
def attribution(source, p, t): return "attribution", u64(source) + u64(p) + u64(t)
def position(x,y): return "position", i64(x) + i64(y)
def motion(vx,vy,rx,ry): return "motion", i64(vx) + i64(vy) + i32(rx) + i32(ry) + b"\x00"

def pcg_step(state):
    next_state = (state * 6364136223846793005 + 3) & MASK
    bits = (((state >> 18) ^ state) >> 27) & 0xFFFFFFFF
    rot = state >> 59
    out = ((bits >> rot) | (bits << ((32-rot) % 32))) & 0xFFFFFFFF
    return next_state, out

def bounded(state, bound):
    threshold = ((1<<32) - bound) % bound
    while True:
        state, value = pcg_step(state)
        if value >= threshold: return state, value % bound

def trunc_div(a,b):
    return abs(a)//b * (-1 if a<0 else 1)

def move(x,y,vx,vy,tick):
    dx = trunc_div(vx*tick,30)
    dy = trunc_div(vy*tick,30)
    return position(x+dx,y+dy),motion(vx,vy,vx*tick-30*dx,vy*tick-30*dy)

def fixture(seed,tick):
    state,_=pcg_step((3+seed)&MASK)
    rows = [
        entity(1, kind(1), team(2)),
        entity(2, kind(2)),
        entity(3, kind(0), owner(1), position(10*SCALE, 20*SCALE)),
        entity(4, kind(1), team(2)),
        entity(5, kind(0), owner(4), position(-2*SCALE, 3*SCALE))
    ]
    next_id=6
    intents=[]
    if tick>=1:
        state,jitter1=bounded(state,30)
        state,jitter2=bounded(state,30)
        vx1,vx2,vy=1_000_001+jitter1,1_000_001+jitter2,-1_000_001
        rows.extend([
            entity(6,kind(6),owner(1),attribution(3,1,2),*move(11*SCALE,20*SCALE,vx1,vy,tick)),
            entity(7,kind(6),owner(4),attribution(5,4,2),*move(-2*SCALE,3*SCALE,vx2,vy,tick))
        ])
        next_id=8
        if tick==1:
            intents.append(text("sd2.echo")+u32(1)+u64(2)+u64(6))
        else:
            at_first_tick,_=move(11*SCALE,20*SCALE,vx1,vy,1)
            rows.append(entity(8,kind(6),owner(1),attribution(6,1,2),at_first_tick))
            next_id=9
    raw = (text("SD2.STATE")+u32(1)+text("sd2.foundation.tick.v1")+
           text("pcg-xsh-rr-64-32-v1")+u64(tick)+i32(30)+u64(seed)+u64(next_id)+
           u32(1)+u64(1)+u64(state)+u64(3)+u32(len(intents))+b"".join(intents)+
           u32(len(rows))+b"".join(rows))
    return hashlib.sha256(raw).hexdigest()

if __name__=="__main__":
    seed=int(sys.argv[1]) if len(sys.argv)>1 else 42
    for tick in (0,1,2,30,600):
        print(f"state_hash_{tick}={fixture(seed,tick)}")
