"""Derive bounded LOD meshes from the downloaded tree; original source retained."""
import struct,json,shutil
from pathlib import Path
import numpy as np
from scipy.spatial import cKDTree
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
import fast_simplification
ROOT=Path(__file__).resolve().parents[1]
raw=(ROOT/'SourceDownloads/Phase6/tree-raw.bin').read_bytes();n,sub=struct.unpack_from('<ii',raw)
vertices=np.frombuffer(raw,dtype='<f4',count=n*5,offset=8).reshape(n,5)
offset=8+n*20;triangles=[]
for i in range(sub):
 count=struct.unpack_from('<i',raw,offset)[0];offset+=4
 triangles.append(np.frombuffer(raw,dtype='<i4',count=count,offset=offset).reshape(-1,3));offset+=count*4
dst=ROOT/'Assets/SerenityPeaks/Phase6/Environment/OptimizedTree';dst.mkdir(exist_ok=True)
report=[]
leaves=triangles[1]
edges=np.concatenate((leaves[:,[0,1]],leaves[:,[1,2]],leaves[:,[2,0]]))
count,labels=connected_components(coo_matrix((np.ones(len(edges),np.uint8),(edges[:,0],edges[:,1])),shape=(n,n)),directed=False)
rng=np.random.default_rng(663);rank=rng.random(count)
# Fit each curved leaf to its original texture coordinates, retaining its place in
# the canopy. Two triangles replace 15-170 source triangles without deleting 88%
# of the near leaves or transferring UVs to unrelated neighbouring leaves.
vertex_ids=np.unique(leaves);order=np.argsort(labels[vertex_ids]);vertex_ids=vertex_ids[order]
groups=np.split(vertex_ids,np.flatnonzero(np.diff(labels[vertex_ids]))+1)
cards=[]
for ids in groups:
 p=vertices[ids,:3];uv=vertices[ids,3:5]
 fit=np.linalg.lstsq(np.c_[uv,np.ones(len(uv))],p,rcond=None)[0]
 lo,hi=uv.min(0),uv.max(0)
 quad=np.array([[lo[0],lo[1]],[hi[0],lo[1]],[hi[0],hi[1]],[lo[0],hi[1]]])
 cards.append((labels[ids[0]],np.c_[quad,np.ones(4)]@fit,quad))
backup=ROOT/'SourceDownloads/Phase6/TreeBeforeLeafCards';backup.mkdir(exist_ok=True)
for old in dst.glob('TreeLOD*.obj'):
 if not (backup/old.name).exists():shutil.copy2(old,backup/old.name)
for lod,targets in enumerate([[6500,0,3500],[2200,0,1200],[650,0,450]]):
 parts=[]
 for mat,(tris,target) in enumerate(zip(triangles,targets)):
  if mat==1:
   selected=[c for c in cards if rank[c[0]]<[.95,.48,.16][lod]]
   outp=np.concatenate([c[1] for c in selected]);uv=np.concatenate([c[2] for c in selected])
   outt=(np.arange(len(selected))[:,None,None]*4+np.array([[0,1,2],[0,2,3]])).reshape(-1,3)
   parts.append((outp,outt,uv));continue
  indices=np.unique(tris);remap=np.zeros(n,np.int32);remap[indices]=np.arange(len(indices));p=vertices[indices,:3].astype(np.float64)
  outp,outt=fast_simplification.simplify(p,remap[tris],target_count=target,agg=7)
  nearest=cKDTree(p).query(outp)[1];uv=vertices[indices[nearest],3:5]
  parts.append((outp,outt,uv))
 with open(dst/f'TreeLOD{lod}.obj','w') as f:
  f.write('# CC0 Poly Haven tree_small_02; source-UV leaf cards and reduced woody geometry\n')
  vertex_offset=1
  for mat,(p,t,uv) in enumerate(parts):
   f.write(f'g part{mat}\nusemtl tree{mat}\n')
   for v in p:f.write('v %.7g %.7g %.7g\n'%tuple(v))
   for u in uv:f.write('vt %.7g %.7g\n'%tuple(u))
   for tri in t+vertex_offset:f.write('f '+' '.join(f'{i}/{i}' for i in tri)+'\n')
   vertex_offset+=len(p)
 report.append({'lod':lod,'triangles':sum(len(t) for _,t,_ in parts),'leaves':len(parts[1][1])//2,'uvTransfer':'leaf plane fitted to original UV; nearest source on wood only'})
(ROOT/'Reports/SerenityPeaks/Phase6/tree-reduction.json').write_text(json.dumps(report,indent=2));print(report)
