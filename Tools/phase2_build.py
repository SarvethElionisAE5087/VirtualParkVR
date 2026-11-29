"""Construct Phase 2 in the saved main scene, retaining original IDs and assets.

Unity startup is not required for file authoring. Unity import/physics checks remain separate.
Re-running rejects intervening scene/asset edits instead of overwriting user work.
"""
import hashlib
import json
import math
import re
import zipfile
from pathlib import Path
import numpy as np
from scipy.spatial import cKDTree
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from phase2_assets import *
from phase2_materials import create_materials
import phase2_landscape as land

BACKUP=ROOT/"Backups/SerenityPeaks-20261011-Phase2"
REPORT=ROOT/"Reports/SerenityPeaks/Phase2"
SCENE=ROOT/"Assets/VirtualPark_Main.unity"
RECORD=REPORT/"construction.json"


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def snapshot():
    BACKUP.mkdir(parents=True,exist_ok=True)
    archive=BACKUP/"authoring-before.zip"
    if not archive.exists():
        manifest={}
        with zipfile.ZipFile(archive,"x",zipfile.ZIP_DEFLATED) as z:
            for folder in ("Assets","Packages","ProjectSettings"):
                for path in sorted((ROOT/folder).rglob("*")):
                    if path.is_file():
                        relative=path.relative_to(ROOT).as_posix()
                        data=path.read_bytes()
                        manifest[relative]={"bytes":len(data),"sha256":hashlib.sha256(data).hexdigest()}
                        z.writestr(relative,data)
        (BACKUP/"manifest.json").write_text(json.dumps(manifest,indent=2))
    with zipfile.ZipFile(archive) as z:
        assert z.testzip() is None
        baseline=z.read("Assets/VirtualPark_Main.unity").decode("utf-8-sig").replace("\r\n","\n")
    if RECORD.exists():
        prior=json.loads(RECORD.read_text())
        for name,digest in prior["managedFiles"].items():
            path=ROOT/name
            assert path.is_file() and sha(path)==digest, f"User edit detected; refusing regeneration: {name}"
    else:
        assert SCENE.read_text(encoding="utf-8-sig")==baseline, "Main scene changed after snapshot"
    return baseline


def add_behaviour(s,obj,script_guid,class_name,fields,label):
    body=("MonoBehaviour:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n"
          "  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n"
          f"  m_GameObject: {{fileID: {obj}}}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n"
          f"  m_Script: {{fileID: 11500000, guid: {script_guid}, type: 3}}\n  m_Name: \n"
          f"  m_EditorClassIdentifier: Assembly-CSharp::SerenityPeaks.{class_name}\n"+fields)
    return s.attach(obj,114,body,label)


def assign(s,name,mesh_ref,material):
    obj=s.obj(name)
    s.replace_mesh(obj,mesh_ref)
    s.material(obj,material)
    return obj


def new_path(s,name,points,mat,parent,width=2.6,elevations=None):
    obj=s.clone(s.obj("Entrance Trail"),"Phase 2 - "+name,parent)
    s.transform(obj,[0,0,0],[1,1,1],0)
    s.replace_mesh(obj,land.ribbon(name,points,width,elevations))
    s.material(obj,mat)
    return obj


def connected_parts(v,t):
    edges=np.concatenate([t[:,[0,1]],t[:,[1,2]],t[:,[2,0]]])
    graph=coo_matrix((np.ones(len(edges)),(edges[:,0],edges[:,1])),shape=(len(v),len(v)))
    count,labels=connected_components(graph,directed=False)
    return [np.flatnonzero(labels==i) for i in range(count)]


def resolve_mesh(s,obj):
    ref=value(s.docs[s.comp(obj,33)][1],"m_Mesh")
    ext=re.search(r"guid: ([0-9a-f]+)",ref)
    if ext:
        for path in (ROOT/"Assets").rglob("*.asset.meta"):
            if "guid: "+ext[1] in path.read_text():
                return read_mesh(Path(str(path)[:-5]).read_text())
        raise RuntimeError("Missing source mesh "+ref)
    identifier=re.search(r"fileID: (\d+)",ref)[1]
    return read_mesh(s.docs[identifier][1])


def prune_mesh(s,obj,name,positions,materials):
    """Translate connected original props to terrain and discard only route/water conflicts in the new mesh."""
    v,t=positions
    groups=connected_parts(v,t)
    keep=np.ones(len(v),bool)
    routes=np.concatenate([np.asarray(r["points"]) for r in land.ROUTES.values()])
    route_tree=cKDTree(routes)
    kept=0
    for indices in groups:
        p=v[indices]
        lo,hi=p.min(axis=0),p.max(axis=0)
        centre=(lo+hi)*.5
        dx=centre[[0,2]]
        d,w,_=land.river_query(dx[0],dx[1])
        radius=max(hi[0]-lo[0],hi[2]-lo[2])*.5
        path_distance=route_tree.query(dx)[0]
        in_lake=((dx[0]-24)/9.8)**2+((dx[1]-18)/7.8)**2<1
        if abs(float(d))<float(w)/2+1.0+radius or path_distance<1.45+radius or in_lake:
            keep[indices]=False
        else:
            v[indices,1]+=float(land.height(dx[0],dx[1]))
            kept+=1
    retained=t[keep[t].all(axis=1)]
    used=np.unique(retained)
    remap=np.zeros(len(v),int)
    remap[used]=np.arange(len(used))
    s.replace_mesh(obj,mesh(name,v[used],remap[retained]))
    s.material(obj,materials)
    return {"originalParts":len(groups),"retainedParts":kept}


def replant_forest(s,mats):
    """Use one clearance decision and ground elevation for every part of each original tree."""
    trunks=s.obj("Pine tree trunks")
    crowns=s.obj("Pine crowns")
    tv,tt=resolve_mesh(s,trunks)
    cv,ct=resolve_mesh(s,crowns)
    parts=connected_parts(tv,tt)
    centers=np.unique(np.round(np.array([(tv[p].min(axis=0)+tv[p].max(axis=0))*.5 for p in parts])[:,[0,2]],3),axis=0)
    route_tree=cKDTree(np.concatenate([np.asarray(r["points"]) for r in land.ROUTES.values()]))
    d,w,_=land.river_query(centers[:,0],centers[:,1])
    keep=(np.abs(d)>w*.5+3)&(route_tree.query(centers)[0]>3.6)
    keep &= ((centers[:,0]-24)/10.8)**2+((centers[:,1]-18)/8.8)**2>1
    tree=cKDTree(centers)
    for obj,name,v,t,material in [(trunks,"RelocatedTrunks",tv,tt,mats["Bark"]),(crowns,"RelocatedCrowns",cv,ct,mats["Pine"])]:
        mask=np.zeros(len(v),bool)
        for part in connected_parts(v,t):
            center=(v[part].min(axis=0)+v[part].max(axis=0))*.5
            idx=tree.query(center[[0,2]])[1]
            if keep[idx]:
                mask[part]=True
                v[part,1]+=float(land.height(*centers[idx]))
        tris=t[mask[t].all(axis=1)]
        used=np.unique(tris)
        remap=np.zeros(len(v),int)
        remap[used]=np.arange(len(used))
        s.replace_mesh(obj,mesh(name,v[used],remap[tris]))
        s.material(obj,material)
    return {"originalTrees":len(centers),"retainedTrees":int(keep.sum()),"clearanceMetres":3.6}


def bridge(s,mats,parent):
    obj=s.obj("Crossing bridge - timber footbridge")
    bt=s.comp(obj,4)
    derivative=float(land.CX.derivative()(11))
    direction=np.array([1.,-derivative])
    direction/=np.linalg.norm(direction)
    yaw=-math.degrees(math.atan2(direction[1],direction[0]))
    s.transform(obj,[-16,.10,11],[1,1,1],yaw)
    plank_ids=s.names["Individual bridge deck plank"].copy()
    prototype=plank_ids[0]
    while len(plank_ids)<49:
        plank_ids.append(s.clone(prototype,f"Phase 2 - bridge plank {len(plank_ids)+1:02}",bt))
    for i,p in enumerate(plank_ids):
        s.transform(p,[-6+i*.25,.17,0],[.242,.15,2.8],0)
        s.material(p,mats["Timber"])
        s.set(s.comp(p,65),"m_Enabled",0)
    beam=s.obj("Bridge underbeam")
    s.transform(beam,[0,.015,0],[12.5,.26,2.8],0)
    s.material(beam,mats["Bark"])
    # The continuous deck collider is independent of visual plank joints.
    collider=s.comp(beam,65)
    s.set(collider,"m_Size",vector([1,1,1]))
    # Top of collider equals top of the planks (local .245).
    s.set(collider,"m_Center",vector([0,(.245-.015-.13)/.26,0]))
    s.set(collider,"m_Size",vector([1,(.26+.10)/.26,1]))
    # Better: preserve underbeam collision and add a thin continuous walking deck.
    s.set(collider,"m_Center",vector([0,0,0]))
    s.set(collider,"m_Size",vector([1,1,1]))
    deck=s.clone(beam,"Phase 2 - continuous bridge walking surface",bt)
    s.transform(deck,[0,.17,0],[12.5,.15,2.8],0)
    s.set(s.comp(deck,23),"m_Enabled",0)
    # Add a teleportable collider using the installed area's serialized settings.
    source_area=next(i for i in s.components[s.obj("Entrance Trail")] if s.docs[i][0]==114)
    body=s.docs[source_area][1]
    body=re.sub(r"m_GameObject: \{fileID: \d+\}",f"m_GameObject: {{fileID: {deck}}}",body,count=1)
    body=re.sub(r"  m_Colliders:(?: \[\]\n|\n(?:  - [^\n]*\n)*)","  m_Colliders:\n  - {fileID: "+s.comp(deck,65)+"}\n",body,count=1)
    s.attach(deck,114,body,"Bridge deck teleportation area")
    posts=s.names["Bridge handrail post"].copy()
    while len(posts)<14:
        posts.append(s.clone(posts[0],f"Phase 2 - bridge rail post {len(posts)+1}",bt))
    for i,p in enumerate(posts):
        side=-1 if i<7 else 1
        s.transform(p,[-6+(i%7)*2,.80,side*1.34],[.14,1.26,.14],0)
        s.material(p,mats["Bark"])
    for label,y,h in [("Bridge handrail",1.43,.13),("Bridge lower rail",.72,.11)]:
        for i,p in enumerate(s.names[label]):
            s.transform(p,[0,y,(-1 if i==0 else 1)*1.34],[12.35,h,.13],0)
            s.material(p,mats["Timber"])
    for side in (-1,1):
        a=np.array([-16,11])+direction*side*6.1
        b=np.array([-16,11])+direction*side*8.8
        # End beyond the bank trail centre so both ribbon surfaces overlap.
        h=float(land.height(*b))+.055
        new_path(s,"Bridge "+("East" if side==1 else "West")+" Approach",[a,b],
                 mats["Gravel"],parent,2.8,[.345,h])
        for zside in (-1,1):
            support=s.clone(beam,f"Phase 2 - bridge abutment {side} {zside}",bt)
            s.transform(support,[side*5.6,-.58,zside*1.04],[.65,1.42,.52],0)
            s.material(support,mats["Rock"])
    return {"position":[-16,.1,11],"yaw":yaw,"length":12.5,"width":2.8,
            "deckTopY":.345,"direction":direction.tolist()}


def main():
    baseline=snapshot()
    REPORT.mkdir(parents=True,exist_ok=True)
    ensure_folders()
    mats=create_materials()
    s=Scene(baseline)
    parent=s.comp(s.obj("SERENITY PEAKS - Virtual Mountain Park"),4)
    # Reuse the original ground object and its collider, with actual channel relief.
    ground=land.grid_surface("ValleyTerrain",np.linspace(-85,85,241),np.linspace(-76,110,265))
    go=assign(s,"Park_Ground",ground,[mats["Meadow"],mats["Bank"],mats["Rock"]])
    s.transform(go,[0,0,0],[1,1,1],0)
    river=assign(s,"Creek flowing from the falls",land.river_surface(),mats["Water"])
    s.set(s.comp(river,23),"m_CastShadows",0)
    add_behaviour(s,river,"57f420730b4e4d2c964e47db25a92d8b","RiverFlowSurface",
                  "  uvSpeed: {x: 0, y: 0.045}\n","river flow")
    from serenity_phase1_migrate import GUIDS
    add_behaviour(s,river,GUIDS["WaterSurfaceMotion"],"WaterSurfaceMotion",
                  "  motionAxis: 1\n  amplitude: 0.009\n  frequency: 1.7\n  speed: 0.8\n  updatesPerSecond: 24\n","river ripples")
    lake=assign(s,"Serenity Lake - expanded existing Pond",land.lake_surface(),mats["Water"])
    # Existing lake boundary and water-motion component are retained.
    s.transform(s.obj("Waterfall - animated mountain cascade"),[-29,float(land.level(23.2)),23.2])
    s.transform(s.obj("Waterfall spray mist"),[-29,float(land.level(23.2))+.3,22.6])
    bank_z=np.linspace(-42,17.5,200)
    east=land.bank_points(1,bank_z)
    west=land.bank_points(-1,bank_z)
    assign(s,"Waterfall and River Trail",land.ribbon("EastBankTrail",east),mats["Gravel"])
    assign(s,"Creekside Clearing Trail",land.ribbon("WestBankTrail",west),mats["Gravel"])
    routes={
        "Entrance Trail":[[0,-28],[0,-22],[.2,-16],[0,-10],[0,-4],[0,3],[0,9]],
        "Lake Loop Trail":[[0,8],[2,13],[8,18],[11,22],[11,24]],
        "Ridge Viewpoint Trail":[[0,8],[-1,14],[1,20],[3,26],[2.3,31.8],[2,33.7]],
        "Resting Garden Trail":[[0,0],[7,-3],[13,-7],[17,-11.5],[20.6,-12],[24,-12]],
        "Lake East Shore Trail":[[24,-12],[27.1,-12],[28.8,-12],[31,-8],[34,1],[34,6],[34,8]],
    }
    for name,points in routes.items():
        elevations=None
        if name in ("Ridge Viewpoint Trail","Resting Garden Trail","Lake East Shore Trail"):
            elevations=[float(land.height(x,z))+.055 for x,z in points]
            if name=="Ridge Viewpoint Trail":
                elevations[-2:]=[1.43,1.43]
            elif name=="Resting Garden Trail":
                elevations[-2:]=[.30,.30]
            else:
                elevations[:2]=[.30,.30]
        assign(s,name,land.ribbon(name.replace(" ",""),points,elevations=elevations),mats["Gravel"])
    # Preserve obsolete flat cross-path primitives as disabled originals.
    for name in ("Main_Path","Cross_path"):
        s.set(s.obj(name),"m_IsActive",0)
    east_start=land.bank_points(1,[-22])[0]
    new_path(s,"Entrance River Link",[[0,-22],[-3,-22],east_start],mats["Gravel"],parent)
    east_mid=land.bank_points(1,[5])[0]
    new_path(s,"River Viewpoint Link",[east_mid,[-3,8],[0,8]],mats["Gravel"],parent)
    bridge_info=bridge(s,mats,parent)
    # Keep the existing interactive board and signs, but move them out of walking corridors.
    board=s.obj("Welcome information board")
    s.transform(board,[5.4,float(land.height(5.4,-17)),-17])
    s.transform(s.obj("To the garden"),[12.4,float(land.height(12.4,-12.5)),-12.5])
    s.transform(s.obj("Garden welcome marker"),[20,float(land.height(20,-15.8)),-15.8])
    # Turnaround pads make the ends deliberate scenic stops instead of dangling ribbons.
    for side,points in (("West",west),("East",east)):
        for end,point in (("South",points[0]),("Falls",points[-1])):
            theta=np.linspace(0,2*np.pi,65)
            rim=np.column_stack((point[0]+np.cos(theta)*1.9,point[1]+np.sin(theta)*1.9))
            v=np.vstack(([point[0],float(land.height(*point))+.055,point[1]],
                         np.column_stack((rim[:,0],land.height(rim[:,0],rim[:,1])+.055,rim[:,1]))))
            t=np.array([[0,i+2,i+1] for i in range(64)])
            obj=s.clone(s.obj("Entrance Trail"),f"Phase 2 - {side} {end} scenic clearing",parent)
            s.replace_mesh(obj,mesh(f"{side}{end}Clearing",v,t))
            s.material(obj,mats["Gravel"])
    safety=s.clone(s.obj("Entrance Trail"),"Phase 2 - river edge safety collider",parent,component_kinds=[33,64])
    s.replace_mesh(safety,land.safety_boundary())
    boundary=s.clone(s.obj("Entrance Trail"),"Phase 2 - park extent safety collider",parent,component_kinds=[33,64])
    s.replace_mesh(boundary,land.perimeter_boundary())
    # Mountain objects are reused. Their old cone snow overlays are retained but disabled.
    near=[(-210,160,165,220),(-145,280,180,290),(15,320,190,330),(215,260,200,300),
          (300,70,195,240),(270,-165,190,210),(125,-320,220,220),(-90,-340,230,210),
          (-280,-220,200,250),(-320,15,215,260)]
    far=[(-760,920,440,810),(-430,1120,420,1060),(-25,1180,460,1120),
         (425,1050,420,990),(780,680,390,820),(-940,490,390,850)]
    for prefix,specs in (("Alpine ridge",near),("Misty far range",far)):
        for i,(x,z,r,h) in enumerate(specs,1):
            name=f"{prefix} {i}"
            obj=assign(s,name,land.mountain(name.replace(" ",""),r,h,100+i+(500 if prefix.startswith("Misty") else 0),81),
                       [mats["Rock"],mats["SnowRock"],mats["Snow"]])
            s.transform(obj,[x,-2,z],[1,1,1],0)
            if name+" snow crown" in s.names:
                s.set(s.obj(name+" snow crown"),"m_IsActive",0)
    for name,x,z,r,h,seed in [("Waterfall escarpment",-29,32,12,14,808),("Falls western shoulder",-42,31,10,10,809)]:
        obj=assign(s,name,land.mountain(name.replace(" ",""),r,h,seed,49),[mats["Rock"],mats["Rock"],mats["Rock"]])
        s.transform(obj,[x,-.8,z],[1,1,1],0)
    # Reuse original forest/rock meshes, clearing the new river and trail corridors.
    scenery={"forest":replant_forest(s,mats)}
    for name,asset,material in [("Fern and berry shrubs","RelocatedShrubs","Pine"),
                                ("Meadow boulders and trail stones","RelocatedBoulders","Rock")]:
        obj=s.obj(name)
        scenery[name]=prune_mesh(s,obj,asset,resolve_mesh(s,obj),mats[material])
    # Reuse existing benches as river viewpoints; lake/garden furniture remains in place.
    bench=s.obj("Garden west bench")
    p=land.bank_points(-1,[-25])[0]
    p=p+np.array([-3.1,0])
    s.transform(bench,[p[0],float(land.height(*p)),p[1]],[1,1,1],-90)
    for name in ("Lake overlook bench","Lake east bank bench","Garden north bench"):
        obj=s.obj(name)
        pos=value(s.docs[s.comp(obj,4)][1],"m_LocalPosition")
        xyz=np.array([float(v) for v in re.findall(r"[xyz]: ([^,}]+)",pos)])
        xyz[1]=float(land.height(xyz[0],xyz[2]))
        s.transform(obj,xyz)
    # Apply timber/stone textures to the existing constructed scenery without replacing it.
    for name,ids in list(s.names.items()):
        for obj in ids:
            renderer=s.comp(obj,23)
            if renderer and any(word in name.lower() for word in ("bench","gate ","gazebo cedar","timber floor","trail sign","board post")):
                s.material(obj,mats["Timber"])
    # Ground existing independent rocks and signs that remain outside the new paths.
    for name,ids in list(s.names.items()):
        if name.startswith("Falls boulder") or name.startswith("Entrance stone"):
            for obj in ids:
                tr=s.comp(obj,4)
                pos=value(s.docs[tr][1],"m_LocalPosition")
                xyz=np.array([float(v) for v in re.findall(r"[xyz]: ([^,}]+)",pos)])
                xyz[1]+=float(land.height(xyz[0],xyz[2]))
                s.transform(obj,xyz)
                s.material(obj,mats["Rock"])
    # Single existing directional light, restrained sky/fog, no extra lights or pipeline change.
    s.set("2","m_LinearFogStart",160)
    s.set("2","m_LinearFogEnd",2600)
    s.set("2","m_FogColor","{r: 0.66, g: 0.73, b: 0.78, a: 1}")
    s.set("2","m_AmbientSkyColor","{r: 0.49, g: 0.59, b: 0.67, a: 1}")
    s.set("2","m_AmbientEquatorColor","{r: 0.34, g: 0.38, b: 0.37, a: 1}")
    s.set("2","m_AmbientGroundColor","{r: 0.17, g: 0.18, b: 0.16, a: 1}")
    sun=s.obj("Directional Light")
    light=s.comp(sun,108)
    s.set(light,"m_Color","{r: 1, g: 0.93, b: 0.83, a: 1}")
    s.set(light,"m_Intensity",1.15)
    # Quaternion for pitch 29 degrees and yaw -38 degrees.
    pitch,yaw=np.radians([29,-38])*.5
    s.set(s.comp(sun,4),"m_LocalRotation","{x: %.9g, y: %.9g, z: %.9g, w: %.9g}" %
          (np.sin(pitch)*np.cos(yaw),np.cos(pitch)*np.sin(yaw),-np.sin(pitch)*np.sin(yaw),np.cos(pitch)*np.cos(yaw)))
    s.set(s.comp(sun,4),"m_LocalEulerAnglesHint",vector([29,-38,0]))
    s.set("2","m_Sun","{fileID: "+light+"}")
    camera=s.comp(s.obj("Main Camera"),20)
    s.set(camera,"far clip plane",3000)
    s.transform(s.obj("XR Origin (VR)"),[0,.15,-22])
    # Save actual Unity-serialized scene and a machine-readable design record.
    write_text(SCENE,s.text())
    layout={"riverCenter":land.CENTER.tolist(),"riverWidths":land.WIDTH(land.Z).tolist(),
            "routes":land.ROUTES,"bridge":bridge_info,"scenery":scenery,
            "start":[0,.15,-22],"terrainBounds":[[-85,-76],[85,110]]}
    (REPORT/"layout.json").write_text(json.dumps(layout,indent=2))
    (REPORT/"meshes.json").write_text(json.dumps(STATS,indent=2))
    samples=[]
    for name,route in land.ROUTES.items():
        for p,h in zip(route["points"][::4],route["heights"][::4]):
            samples.append({"route":name,"position":{"x":p[0],"y":h,"z":p[1]}})
    (REPORT/"editor-validation-points.json").write_text(json.dumps({"samples":samples},indent=2))
    managed=[SCENE]+[p for p in ASSETS.rglob("*") if p.is_file()]
    construction={"kind":"Unity scene and native mesh/material assets written; not an Editor execution",
                  "managedFiles":{p.relative_to(ROOT).as_posix():sha(p) for p in managed},
                  "originalSceneObjects":len([1 for k,_,_ in documents(baseline) if k==1]),
                  "resultSceneObjects":len([1 for k,_ in s.docs.values() if k==1]),
                  "meshCount":len(STATS),"totalTriangles":sum(m["triangles"] for m in STATS.values()),
                  "materialCount":len(mats),"textureSource":"locally authored procedural textures; no downloaded assets"}
    RECORD.write_text(json.dumps(construction,indent=2))
    print(json.dumps({k:v for k,v in construction.items() if k!="managedFiles"},indent=2))


if __name__=="__main__":
    main()
