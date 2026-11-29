"""Deterministic Unity native mesh/material authoring for this project's Unity 6 schema."""
from pathlib import Path
import hashlib
import json
import re
import uuid
import numpy as np
from serenity_audit import ROOT, DOCUMENT, documents, value
from serenity_phase1_migrate import write_text

ASSETS = ROOT / "Assets/SerenityPeaks/Phase2"
STATS = {}


def guid(name):
    return uuid.uuid5(uuid.NAMESPACE_URL, "serenity-peaks/phase2/" + name).hex


def meta(path, file_id=None, extra=""):
    name = path.relative_to(ROOT).as_posix()
    content = f"fileFormatVersion: 2\nguid: {guid(name)}\n"
    if file_id:
        content += ("NativeFormatImporter:\n  externalObjects: {}\n"
                    f"  mainObjectFileID: {file_id}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    content += extra
    write_text(Path(str(path) + ".meta"), content)
    return guid(name)


def ensure_folders():
    for sub in ("", "Meshes", "Materials", "Textures"):
        path = ASSETS / sub
        path.mkdir(parents=True, exist_ok=True)
        meta(path, extra="folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")


def reference(path, file_id=4300000):
    return f"{{fileID: {file_id}, guid: {guid(path.relative_to(ROOT).as_posix())}, type: 2}}"


def vector(v):
    return "{x: %.7g, y: %.7g, z: %.7g}" % tuple(v)


def normals(vertices, triangles):
    normals = np.zeros_like(vertices, dtype=np.float64)
    p = vertices[triangles]
    cross = np.cross(p[:,1] - p[:,0], p[:,2] - p[:,0])
    for i in range(3):
        np.add.at(normals, triangles[:,i], cross)
    length = np.linalg.norm(normals, axis=1)
    normals /= np.maximum(length[:,None], 1e-12)
    normals[length < 1e-9] = [0,1,0]
    return normals


def mesh(name, vertices, triangles, uv=None, materials=None):
    vertices = np.asarray(vertices, dtype=np.float64)
    triangles = np.asarray(triangles, dtype=np.int64).reshape(-1,3)
    assert np.isfinite(vertices).all() and triangles.min() >= 0 and triangles.max() < len(vertices)
    assert len(vertices) > 2 and len(triangles) > 0
    n = normals(vertices, triangles)
    uv = vertices[:,[0,2]] / 3 if uv is None else np.asarray(uv)
    tangent = np.tile([1.,0.,0.], (len(vertices),1))
    tangent -= n * n[:,0,None]
    lengths = np.linalg.norm(tangent, axis=1)
    tangent[lengths < .001] = [0,0,1]
    tangent /= np.maximum(np.linalg.norm(tangent, axis=1)[:,None], 1e-9)
    # Tangent handedness yields +Z as the V direction on horizontal surfaces.
    data = np.column_stack((vertices,n,tangent,-np.ones(len(vertices)),uv)).astype("<f4")
    groups = [triangles] if materials is None else [triangles[np.asarray(materials)==i] for i in range(int(max(materials))+1)]
    assert all(len(g) for g in groups)
    lo, hi = vertices.min(axis=0), vertices.max(axis=0)
    bounds = f"      m_Center: {vector((lo+hi)/2)}\n      m_Extent: {vector((hi-lo)/2)}\n"
    template = (ROOT / "Assets/SerenityPeaks/GeneratedMeshes/WaterfallCreek.asset").read_text()
    template = re.sub(r"  m_Name: .*", "  m_Name: " + name, template, count=1)
    submeshes, offset = "", 0
    for group in groups:
        submeshes += (f"  - serializedVersion: 2\n    firstByte: {offset}\n    indexCount: {group.size}\n"
                      "    topology: 0\n    baseVertex: 0\n    firstVertex: 0\n"
                      f"    vertexCount: {len(vertices)}\n    localAABB:\n" + bounds)
        offset += group.size * 4
    template = re.sub(r"  m_SubMeshes:\n.*?(?=  m_Shapes:)", "  m_SubMeshes:\n" + submeshes, template, count=1, flags=re.S)
    template = re.sub(r"  m_IndexFormat: \d+", "  m_IndexFormat: 1", template)
    index_buffer = np.concatenate(groups).astype("<u4").tobytes().hex()
    template = re.sub(r"  m_IndexBuffer: [^\n]*", "  m_IndexBuffer: " + index_buffer, template)
    channels = [(0,3), (12,3), (24,4), (0,0), (40,2)] + [(0,0)]*9
    channel_text = "".join(f"    - stream: 0\n      offset: {off}\n      format: 0\n      dimension: {dim}\n" for off,dim in channels)
    vertex_data = (f"  m_VertexData:\n    serializedVersion: 3\n    m_VertexCount: {len(vertices)}\n    m_Channels:\n" +
                   channel_text + f"    m_DataSize: {data.nbytes}\n    _typelessdata: {data.tobytes().hex()}\n")
    template = re.sub(r"  m_VertexData:\n.*?(?=  m_CompressedMesh:)", vertex_data, template, count=1, flags=re.S)
    template = re.sub(r"  m_LocalAABB:\n.*?(?=  m_MeshUsageFlags:)",
                      "  m_LocalAABB:\n" + bounds.replace("      ", "    "), template, count=1, flags=re.S)
    # One explicit LOD range per submesh in the Unity 6.5 mesh schema.
    lod="  m_MeshLodInfo:\n    serializedVersion: 2\n    m_LodSelectionCurve:\n      serializedVersion: 1\n      m_LodSlope: 0\n      m_LodBias: 0\n    m_NumLevels: 1\n    m_SubMeshes:\n"
    first_index=0
    for group in groups:
        lod+=("    - serializedVersion: 2\n      m_Levels:\n      - serializedVersion: 1\n"
              f"        m_IndexStart: {first_index}\n        m_IndexCount: {group.size}\n")
        first_index+=group.size
    template=re.sub(r"  m_MeshLodInfo:.*",lod,template,flags=re.S)
    path = ASSETS / "Meshes" / (name + ".asset")
    write_text(path, template)
    meta(path, 4300000)
    STATS[name] = {"vertices": len(vertices), "triangles": len(triangles), "submeshes": len(groups),
                   "boundsMin": lo.tolist(), "boundsMax": hi.tolist()}
    return reference(path)


def read_mesh(text):
    count = int(re.search(r"m_VertexCount: (\d+)", text)[1])
    raw = bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]+)", text)[1])
    stride = len(raw)//count
    data = np.frombuffer(raw, dtype="<f4").reshape(count,stride//4).copy()
    bits = int(re.search(r"m_IndexFormat: (\d+)", text)[1])
    tris = np.frombuffer(bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]+)", text)[1]),
                         dtype="<u4" if bits else "<u2").astype(np.int64).reshape(-1,3)
    return data[:,:3].astype(float), tris


def grid_indices(nx, nz):
    ids = np.arange(nx*nz).reshape(nz,nx)
    a,b,c,d = ids[:-1,:-1].ravel(), ids[1:,:-1].ravel(), ids[:-1,1:].ravel(), ids[1:,1:].ravel()
    return np.column_stack((np.column_stack((a,b,c)),np.column_stack((c,b,d)))).reshape(-1,3)


class Scene:
    def __init__(self, source):
        self.preamble = source[:DOCUMENT.search(source).start()]
        self.order = []
        self.docs = {}
        self.headers = {m[2]: m[0] for m in DOCUMENT.finditer(source)}
        for k,i,b in documents(source):
            self.order.append(i)
            self.docs[i] = [k,b]
        self.reindex()

    def reindex(self):
        self.names = {}
        self.components = {}
        for i,(k,b) in self.docs.items():
            if k==1:
                self.names.setdefault(value(b,"m_Name"), []).append(i)
            m = re.search(r"^  m_GameObject: \{fileID: (\d+)\}", b, re.M)
            if m and m[1]!="0":
                self.components.setdefault(m[1], []).append(i)

    def obj(self, name):
        values = self.names[name]
        assert len(values)==1, (name,values)
        return values[0]

    def comp(self, obj, kind):
        return next((i for i in self.components.get(obj,[]) if self.docs[i][0]==kind), None)

    def set(self, identifier, field, replacement):
        k,b = self.docs[identifier]
        b,count = re.subn(r"^  "+re.escape(field)+r": [^\n]*", "  "+field+": "+str(replacement), b, count=1, flags=re.M)
        assert count==1, (identifier,field)
        self.docs[identifier][1] = b

    def transform(self, obj, position=None, scale=None, yaw=None):
        t = self.comp(obj,4)
        if position is not None: self.set(t, "m_LocalPosition", vector(position))
        if scale is not None: self.set(t, "m_LocalScale", vector(scale))
        if yaw is not None:
            rad=np.radians(yaw)*.5
            self.set(t, "m_LocalRotation", "{x: 0, y: %.9g, z: 0, w: %.9g}" % (np.sin(rad),np.cos(rad)))
            self.set(t, "m_LocalEulerAnglesHint", vector([0,yaw,0]))

    def material(self, obj, refs):
        renderer = self.comp(obj,23)
        if renderer is None: return
        if isinstance(refs,str): refs=[refs]
        k,b = self.docs[renderer]
        self.docs[renderer][1] = re.sub(r"  m_Materials:\n(?:  - [^\n]*\n)*",
                                        "  m_Materials:\n"+"".join("  - "+r+"\n" for r in refs), b, count=1)

    def replace_mesh(self, obj, ref):
        self.set(self.comp(obj,33),"m_Mesh",ref)
        collider=self.comp(obj,64)
        if collider: self.set(collider,"m_Mesh",ref)

    def add_doc(self, kind, identifier, body):
        identifier=str(identifier)
        assert identifier not in self.docs
        self.docs[identifier]=[kind,body]
        self.order.append(identifier)
        self.headers[identifier]=f"--- !u!{kind} &{identifier}\n"

    def stable_id(self, name):
        return str(8800000000000+int(hashlib.sha256(name.encode()).hexdigest()[:12],16)%1000000000000)

    def clone(self, source_obj, name, parent=None, component_kinds=None):
        ids=[source_obj]+self.components[source_obj]
        if component_kinds is not None:
            ids=[i for i in ids if self.docs[i][0] in ([1,4]+component_kinds)]
        mapping={old:self.stable_id(name+"/"+str(self.docs[old][0])+"/"+old) for old in ids}
        for old in ids:
            kind,body=self.docs[old]
            if kind==1:
                body=re.sub(r"  m_Component:\n(?:  - component: [^\n]*\n)*",
                            "  m_Component:\n"+"".join(f"  - component: {{fileID: {i}}}\n" for i in ids if i!=source_obj),body,count=1)
                body=re.sub(r"^  m_Name: .*$","  m_Name: "+name,body,flags=re.M)
            for orig,new in mapping.items():
                body=body.replace("{fileID: "+orig+"}","{fileID: "+new+"}")
            if kind==4:
                body=re.sub(r"  m_Children:(?: \[\]\n|\n(?:  - [^\n]*\n)*)","  m_Children: []\n",body,count=1)
                body=re.sub(r"^  m_Father: .*$",f"  m_Father: {{fileID: {parent or 0}}}",body,flags=re.M)
            self.add_doc(kind,mapping[old],body)
        if parent:
            self.child(parent,mapping[self.comp(source_obj,4)])
        self.reindex()
        return mapping[source_obj]

    def child(self,parent,transform_id):
        body=self.docs[parent][1]
        if "  m_Children: []" in body:
            body=body.replace("  m_Children: []",f"  m_Children:\n  - {{fileID: {transform_id}}}")
        else:
            body=body.replace("  m_Children:\n",f"  m_Children:\n  - {{fileID: {transform_id}}}\n",1)
        self.docs[parent][1]=body

    def attach(self,obj,kind,body,label):
        identifier=self.stable_id(label)
        self.add_doc(kind,identifier,body)
        self.docs[obj][1]=self.docs[obj][1].replace("  m_Component:\n",f"  m_Component:\n  - component: {{fileID: {identifier}}}\n",1)
        self.reindex()
        return identifier

    def text(self):
        return self.preamble+"".join(self.headers[i]+self.docs[i][1] for i in self.order)
