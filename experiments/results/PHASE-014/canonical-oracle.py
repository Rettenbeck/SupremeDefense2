#!/usr/bin/env python3
"""Independent closed-form fixture oracle, no .NET or ECS code.
SHA256 of all raw 32-byte S0..SN state hashes (schema v1)."""
import hashlib
import struct
import sys

U32 = lambda v: struct.pack("<I", v)
I32 = lambda v: struct.pack("<i", v)
U64 = lambda v: struct.pack("<Q", v)
def text(v):
    b = v.encode("utf-8")
    return U32(len(b)) + b
def component(name, data):
    return text("sd2." + name) + U32(1) + data
def entity(id, components):
    return U64(id) + U32(len(components)) + b"".join(component(k,v) for k,v in sorted(components.items()))
def kind(k): return I32(k)
def own(id, inherited=False): return U64(id) + bytes([inherited])
def pos(x,y): return struct.pack("<qq", x,y)
def attr(source, owner, team): return struct.pack("<QQQ", source,owner,team)
def moved(x,y,vx,vy,t):
    # All start with zero rest. Truncation toward zero is NOT Python floor division.
    dx = (abs(vx*t)//30) * (1 if vx>=0 else -1)
    dy = (abs(vy*t)//30) * (1 if vy>=0 else -1)
    return dict(position=pos(x+dx,y+dy),
                motion=struct.pack("<qqii?",vx,vy,vx*t-30*dx,vy*t-30*dy,False))
def pcg(state):
    bits = (((state >> 18) ^ state) >> 27) & 0xffffffff
    rot = state >> 59
    return (state*6364136223846793005+3)&((1<<64)-1), ((bits>>rot)|(bits<<((32-rot)%32)))&0xffffffff
def bounded(state,n):
    while True:
        state,value=pcg(state)
        if value >= ((1<<32)-n)%n:
            return state,value%n

def hashes(n, seed, ticks):
    static = b"".join([
        entity(1,dict(kind=kind(2))),
        entity(2,dict(kind=kind(1),team=U64(1))),
        entity(3,dict(kind=kind(1),team=U64(1))),
        entity(4,dict(kind=kind(3),ownership=own(2),position=pos(100_000_000,200_000_000),target=U64(8))),
        entity(5,dict(kind=kind(4),parent=U64(4),ownership=own(0,True),target=U64(8))),
        entity(6,dict(kind=kind(5),ownership=own(2),attribution=attr(5,2,1),position=pos(101_000_000,200_000_000),target=U64(8))),
        entity(7,dict(kind=kind(3),ownership=own(3),position=pos(300_000_000,400_000_000)))
    ])
    # Pre-encode stable parts; patch explicit offsets of moving data in each row.
    agents=bytearray()
    locations=[]
    for i in range(n):
        x=(1000+(i%128)*3)*1_000_000
        y=(1000+(i//128)*3)*1_000_000
        vx=1_000_001+(i%29)
        vy=-1_000_001-(i%23)
        if i%2: vx=-vx; vy=-vy
        pre=U64(i+8)+U32(5)+component("kind",kind(0))+text("sd2.motion")+U32(1)+struct.pack("<qq",vx,vy)
        agents.extend(pre)
        rx_offset=len(agents)
        agents.extend(struct.pack("<ii?",0,0,False)+component("ownership",own(3))+text("sd2.position")+U32(1))
        p_offset=len(agents)
        agents.extend(pos(x,y)+component("target",U64(4)))
        locations.append((x,y,vx,vy,rx_offset,p_offset))
    state,_=pcg((3+seed)&((1<<64)-1))
    next_id=n+8
    for t in range(ticks+1):
        extra=b""; pending=b""; count=0
        phase=(t-1)%30+1 if t else 0
        if phase==1:
            state,jitter=bounded(state,30)
            marker=next_id
            next_id+=1
        if phase in (1,2):
            velocity=1_000_001+jitter
            marker_data=moved(101_000_000,200_000_000,velocity,-1_000_001,phase)
            extra=entity(marker,dict(kind=kind(6),ownership=own(2),attribution=attr(4,2,1),**marker_data))
            count=1
            if phase==1:
                pending=text("sd2.echo")+U32(1)+U64(t+1)+U64(marker)
            else:
                extra+=entity(next_id,dict(kind=kind(6),ownership=own(2),attribution=attr(marker,2,1),
                                          position=moved(101_000_000,200_000_000,velocity,-1_000_001,1)["position"]))
                next_id+=1
                count=2
        for x,y,vx,vy,rx,p in locations:
            dx=(abs(vx*t)//30)*(1 if vx>=0 else -1)
            dy=(abs(vy*t)//30)*(1 if vy>=0 else -1)
            struct.pack_into("<ii",agents,rx,vx*t-dx*30,vy*t-dy*30)
            struct.pack_into("<qq",agents,p,x+dx,y+dy)
        header=(text("SD2.STATE")+U32(1)+text("sd2.foundation.tick.v1")+text("pcg-xsh-rr-64-32-v1")+
                U64(t)+I32(30)+U64(seed)+U64(next_id)+U32(1)+U64(1)+U64(state)+U64(3)+
                U32(bool(pending))+pending+U32(n+7+count)+static)
        h=hashlib.sha256(header)
        h.update(agents); h.update(extra)
        yield h.digest()

if __name__=="__main__":
    n,seed,ticks=map(int,sys.argv[1:4])
    chain=hashlib.sha256()
    for i,h in enumerate(hashes(n,seed,ticks)):
        chain.update(h)
        if len(sys.argv)>4 and sys.argv[4]=="--full":
            print(f"{i}={h.hex()}")
    print(f"agents={n} seed={seed} ticks={ticks} chain={chain.hexdigest()} final={h.hex()}")
