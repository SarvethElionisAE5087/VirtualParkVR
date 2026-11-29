"""Static geometry and preservation acceptance checks. These do not run Unity physics."""
import json
import re
import zipfile
import numpy as np
from scipy.spatial import cKDTree
from scipy.spatial.transform import Rotation
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from phase2_assets import *
from phase2_build import BACKUP, REPORT, SCENE, sha
import phase2_landscape as land


def numbers(body,field,count=3):
    raw=value(body,field)
    return np.array([float(v) for v in re.findall(r"[xyzw]: ([^,}]+)",raw)]) if raw else np.zeros(count)


def main():
    data=json.loads((REPORT/"layout.json").read_text())
    checks=[]
    failures=[]
    def check(ok,label,detail=None):
        item={"check":label,"passed":bool(ok)}
        if detail is not None:item["detail"]=detail
        checks.append(item)
        if not ok:failures.append(label)
    s=Scene(SCENE.read_text())
    with zipfile.ZipFile(BACKUP/"authoring-before.zip") as z:
        baseline=Scene(z.read("Assets/VirtualPark_Main.unity").decode("utf-8-sig").replace("\r\n","\n"))
        check(set(baseline.docs)<=set(s.docs),"Every original scene object/component ID retained")
        for path in ("Assets/a.unity","Assets/Scenes/SampleScene.unity"):
            check((ROOT/path).read_bytes()==z.read(path),path+" byte-identical")
        old_packages=json.loads(z.read("Packages/manifest.json"))["dependencies"]
        new_packages=json.loads((ROOT/"Packages/manifest.json").read_text())["dependencies"]
        check(all(new_packages.get(k)==v for k,v in old_packages.items()),"All original package versions preserved")
        check(set(new_packages)-set(old_packages)<={"com.unity.pipeline"},"Only Editor connection package added")
        manifest=json.loads((BACKUP/"manifest.json").read_text())
        settings=[p for p in manifest if p.startswith("ProjectSettings/")]
        check(all(sha(ROOT/p)==manifest[p]["sha256"] for p in settings),"All ProjectSettings byte-identical")
        xr_objects=[baseline.obj(n) for n in ("XR Origin (VR)","Camera Offset","Main Camera","XR Interaction Manager")]
        xr_ids=set()
        queue=xr_objects[:]
        while queue:
            obj=queue.pop()
            if obj in xr_ids:continue
            xr_ids.add(obj)
            xr_ids.update(baseline.components.get(obj,[]))
            t=baseline.comp(obj,4)
            if t:
                for ident,(kind,body) in baseline.docs.items():
                    if kind==4 and value(body,"m_Father")=="{fileID: "+t+"}":
                        match=re.search(r"m_GameObject: \{fileID: (\d+)\}",body)
                        if match:queue.append(match[1])
        changed=[i for i in xr_ids if baseline.docs[i]!=s.docs[i]]
        permitted=[s.comp(s.obj("XR Origin (VR)"),4),s.comp(s.obj("Main Camera"),20)]
        check(set(changed)<=set(permitted),"XR hierarchy/components preserved except spawn height and camera far clip",changed)
    check(sum(k==20 for k,b in s.docs.values())==1,"One serialized camera")
    check(sum(k==81 for k,b in s.docs.values())==1,"One serialized AudioListener")
    generated={}
    for path in sorted((ASSETS/"Meshes").glob("*.asset")):
        text=path.read_text()
        v,t=read_mesh(text)
        p=v[t]
        area=np.linalg.norm(np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0]),axis=1)
        check(np.isfinite(v).all() and t.max()<len(v) and area.min()>1e-9,path.stem+" mesh validity",
              {"vertices":len(v),"triangles":len(t),"minDoubleArea":float(area.min())})
        generated[path.stem]=(v,t)
    route_stats={}
    route_cloud={}
    for name,route in data["routes"].items():
        p=np.array(route["points"])
        h=np.array(route["heights"])
        slope=np.abs(np.diff(h))/np.maximum(np.linalg.norm(np.diff(p,axis=0),axis=1),.001)
        degree=float(np.degrees(np.arctan(slope.max())))
        d,w,_=land.river_query(p[:,0],p[:,1])
        clearance=float(np.min(np.abs(d)-w/2))
        check(degree<18,name+" longitudinal grade below 18 degrees",degree)
        check(clearance>1.3 or name.startswith("Bridge "),name+" centreline outside river",clearance)
        route_stats[name]={"lengthMetres":float(np.linalg.norm(np.diff(p,axis=0),axis=1).sum()),
                           "maxGradeDegrees":degree,"minimumWaterEdgeDistance":clearance}
        route_cloud[name]=p
    # Add the actual bridge span to the route connectivity graph.
    bridge=data["bridge"]
    direction=np.array(bridge["direction"])
    route_cloud["BridgeDeck"]=np.array([-16,11])+np.linspace(-6.25,6.25,60)[:,None]*direction
    names=list(route_cloud)
    edges={name:set() for name in names}
    for i,a in enumerate(names):
        for b in names[i+1:]:
            distance=cKDTree(route_cloud[a]).query(route_cloud[b])[0].min()
            if distance<1.15:
                edges[a].add(b)
                edges[b].add(a)
    reached={"EntranceTrail"}
    queue=list(reached)
    while queue:
        for next_name in edges[queue.pop()]-reached:
            reached.add(next_name)
            queue.append(next_name)
    check(reached==set(names),"All routes connected through the bridge/entrance",{"unreachable":sorted(set(names)-reached)})
    check(bridge["length"]>float(land.WIDTH(11))+5,"Bridge span includes both riverbanks")
    check(bridge["width"]>=2.6,"Bridge walking width at least 2.6m")
    # Check visible deck top against its continuous BoxCollider in serialized coordinates.
    deck=s.obj("Phase 2 - continuous bridge walking surface")
    transform=s.docs[s.comp(deck,4)][1]
    collider=s.docs[s.comp(deck,65)][1]
    top=bridge["position"][1]+numbers(transform,"m_LocalPosition")[1]+numbers(transform,"m_LocalScale")[1]*(
        numbers(collider,"m_Center")[1]+numbers(collider,"m_Size")[1]/2)
    check(abs(top-bridge["deckTopY"])<.0001,"Continuous deck collider top matches visual planks",float(top))
    check(value(collider,"m_Enabled")=="1" and value(collider,"m_IsTrigger")=="0","Bridge collider enabled and solid")
    # Detect route obstruction by preserved solid boxes (supports, benches, signposts, rails).
    matrices={}
    def world(t):
        if t in matrices:return matrices[t]
        body=s.docs[t][1]
        p=numbers(body,"m_LocalPosition")
        scale=numbers(body,"m_LocalScale")
        q=numbers(body,"m_LocalRotation",4)
        m=np.eye(4)
        m[:3,:3]=Rotation.from_quat(q).as_matrix()@np.diag(scale)
        m[:3,3]=p
        parent=re.search(r"fileID: (\d+)",value(body,"m_Father"))[1]
        if parent!="0":m=world(parent)@m
        matrices[t]=m
        return m
    def active(obj):
        if value(s.docs[obj][1],"m_IsActive")=="0":return False
        t=s.comp(obj,4)
        if not t:return True
        parent=re.search(r"fileID: (\d+)",value(s.docs[t][1],"m_Father"))[1]
        if parent=="0":return True
        m=re.search(r"m_GameObject: \{fileID: (\d+)\}",s.docs[parent][1])
        return active(m[1]) if m else True
    obstacles=[]
    all_samples=[]
    for name,r in data["routes"].items():
        p=np.array(r["points"]);h=np.array(r["heights"])
        all_samples.extend((name,point,float(y)) for point,y in zip(p,h))
    for name,ids in s.names.items():
        for obj in ids:
            col=s.comp(obj,65)
            if col is None or not active(obj):continue
            b=s.docs[col][1]
            if value(b,"m_Enabled")!="1" or value(b,"m_IsTrigger")=="1":continue
            mat=world(s.comp(obj,4))
            size=numbers(b,"m_Size")
            center=numbers(b,"m_Center")
            corners=np.array([[x,y,z,1] for x in (-.5,.5) for y in (-.5,.5) for z in (-.5,.5)])
            corners[:,:3]=corners[:,:3]*size+center
            verts=(mat@corners.T).T[:,:3]
            lo,hi=verts.min(axis=0),verts.max(axis=0)
            # AABB is conservative for rotated boxes; exact local-space capsule radius follows.
            inv=np.linalg.inv(mat)
            scale=np.linalg.norm(mat[:3,:3],axis=0)
            for route,p,y in all_samples:
                if hi[1]<y+.12 or lo[1]>y+1.75:continue
                if np.any(p<lo[[0,2]]-.24) or np.any(p>hi[[0,2]]+.24):continue
                local=(inv@np.array([p[0],y+.85,p[1],1]))[:3]-center
                dxz=np.maximum(np.abs(local[[0,2]])-size[[0,2]]/2,0)*scale[[0,2]]
                if np.linalg.norm(dxz)<.24:
                    obstacles.append({"route":route,"object":name,"point":p.tolist()})
                    break
    check(not obstacles,"No standing-height route obstruction from active box colliders",obstacles)
    # Check local waterfall cliff heightfields over each route centreline.
    cliff_hits=[]
    for asset,obj_name in [("Waterfallescarpment","Waterfall escarpment"),("Fallswesternshoulder","Falls western shoulder")]:
        v,t=generated[asset]
        obj=s.obj(obj_name)
        mat=world(s.comp(obj,4))
        v=(mat@np.column_stack((v,np.ones(len(v)))).T).T[:,:3]
        tv=v[t];lo=tv[:,:,[0,2]].min(axis=1);hi=tv[:,:,[0,2]].max(axis=1)
        for route,p,y in all_samples:
            candidates=np.flatnonzero(np.all(lo<=p,axis=1)&np.all(hi>=p,axis=1))
            for i in candidates:
                a,b,c=tv[i]
                denominator=np.cross((b-a)[[0,2]],(c-a)[[0,2]])
                if abs(denominator)<1e-9:continue
                u=np.cross(p-a[[0,2]],(c-a)[[0,2]])/denominator
                w=np.cross((b-a)[[0,2]],p-a[[0,2]])/denominator
                if u>=0 and w>=0 and u+w<=1:
                    rock_y=a[1]+u*(b[1]-a[1])+w*(c[1]-a[1])
                    if rock_y>y+.15:
                        cliff_hits.append({"route":route,"cliff":obj_name,"point":p.tolist(),"rockY":float(rock_y)})
                        break
    check(not cliff_hits,"No route centreline buried in the waterfall cliffs",cliff_hits[:20])
    # Water banks meet terrain below/inside the bank surface instead of protruding through it.
    z=np.linspace(-70,22,160)
    derivative=land.CX.derivative()(z)
    normal=np.column_stack((np.ones(len(z)),-derivative))
    normal/=np.linalg.norm(normal,axis=1)[:,None]
    c=np.column_stack((land.CX(z),z))
    edge=c[:,None,:]+np.array([-1,1])[None,:,None]*normal[:,None,:]*land.WIDTH(z)[:,None,None]*.5
    dry=land.height(edge[:,:,0],edge[:,:,1])-land.level(edge[:,:,1])
    check(float(dry.min())>0.01,"Water edges overlap into rising terrain (analytic surface check)",float(dry.min()))
    result={"kind":"Static serialized geometry checks; NOT Unity physics, rendering, input or headset tests",
            "passed":not failures,"failures":failures,"checks":checks,"routes":route_stats}
    (REPORT/"geometry-checks.json").write_text(json.dumps(result,indent=2))
    draw_map(data,route_stats)
    print(json.dumps({"checks":len(checks),"failures":failures,"obstacles":obstacles,"cliffHits":cliff_hits[:6]},indent=2))
    return 0 if not failures else 1


def draw_map(data,stats):
    fig,ax=plt.subplots(figsize=(11,11),facecolor="#f6f3ed")
    x,z=np.meshgrid(np.linspace(-43,42,280),np.linspace(-47,44,280))
    h=land.height(x,z)
    ax.contourf(x,z,h,levels=np.linspace(-2,6,33),cmap="gist_earth",alpha=.38)
    c=land.CENTER
    w=land.WIDTH(land.Z)/2
    l=c-land.NORMAL*w[:,None];r=c+land.NORMAL*w[:,None]
    ax.fill(np.r_[l[:,0],r[::-1,0]],np.r_[l[:,1],r[::-1,1]],color="#529baf",alpha=.9,label="Carved river")
    angles=np.linspace(0,2*np.pi,100)
    ax.fill(24+8.2*np.cos(angles),18+6.1*np.sin(angles),color="#529baf",alpha=.9)
    for name,route in data["routes"].items():
        p=np.array(route["points"])
        ax.plot(p[:,0],p[:,1],color="#ab793c",lw=3)
    b=data["bridge"];d=np.array(b["direction"])
    endpoints=np.array([-16,11])+np.array([-6.25,6.25])[:,None]*d
    ax.plot(endpoints[:,0],endpoints[:,1],color="#47382e",lw=6)
    markers=[(0,-22,"START"),(-16,11,"REUSED BRIDGE"),(-31,20,"WATERFALL"),(24,18,"SIDE LAKE"),(2,35.7,"VALLEY LOOKOUT"),
             (24,-12,"EXISTING GARDEN"),(-29,-30,"WEST BANK"),(1,-9,"EAST BANK")]
    for x,z,label in markers:
        ax.scatter(x,z,s=22,c="#21382c",zorder=8)
        ax.annotate(label,(x,z),xytext=(5,7),textcoords="offset points",fontsize=8,fontweight="bold",color="#20372d")
    ax.set(xlim=(-43,42),ylim=(-47,44),xlabel="World X (metres)",ylabel="World Z (metres)",aspect="equal")
    ax.set_title("SERENITY PEAKS / PHASE 2\nSaved geometry and route layout — not a Unity render",loc="left",fontsize=16,pad=20)
    ax.grid(alpha=.14)
    fig.text(.13,.025,"Bridge: 12.5 × 2.8 m  |  Bank paths: 2.6 m  |  Existing XR rig retained\nProcedural scenery and textures; engine visual/physics checks pending.",fontsize=9,color="#4d584e")
    fig.savefig(REPORT/"route-map.png",dpi=150,bbox_inches="tight")
    plt.close(fig)


if __name__=="__main__":
    raise SystemExit(main())
