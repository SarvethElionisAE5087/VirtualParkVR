"""Derive bounded LOD meshes from the downloaded tree; original source retained."""
import struct,json
from pathlib import Path
import numpy as np
from scipy.spatial import cKDTree
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
import fast_simplification
ROOT=Path(__file__).resolve().parents[1]
raw=(ROOT/'SourceDownloads/Phase6/fir-raw.bin').read_bytes();n,sub=struct.unpack_from('<ii',raw)
vertices=np.frombuffer(raw,dtype='<f4',count=n*5,offset=8).reshape(n,5)
offset=8+n*20;triangles=[]
for i in range(sub):
 count=struct.unpack_from('<i',raw,offset)[0];offset+=4
 triangles.append(np.frombuffer(raw,dtype='<i4',count=count,offset=offset).reshape(-1,3));offset+=count*4
dst=ROOT/'Assets/SerenityPeaks/Phase6/Environment/OptimizedFir';dst.mkdir(exist_ok=True)
report=[]
leaves=triangles[1]
edges=np.concatenate((leaves[:,[0,1]],leaves[:,[1,2]],leaves[:,[2,0]]))
count,labels=connected_components(coo_matrix((np.ones(len(edges),np.uint8),(edges[:,0],edges[:,1])),shape=(n,n)),directed=False)
rng=np.random.default_rng(663);rank=rng.random(count)
for lod,targets in enumerate([[2500,14000,400,1800],[900,6000,200,600],[350,2000,100,250]]):
 parts=[]
 for mat,(tris,target) in enumerate(zip(triangles,targets)):
  if mat==1:tris=tris[rank[labels[tris[:,0]]]<[.7,.3,.12][lod]]
  indices=np.unique(tris);remap=np.zeros(n,np.int32);remap[indices]=np.arange(len(indices));p=vertices[indices,:3].astype(np.float64)
  outp,outt=fast_simplification.simplify(p,remap[tris],target_count=target,agg=7)
  nearest=cKDTree(p).query(outp)[1];uv=vertices[indices[nearest],3:5]
  parts.append((outp,outt,uv))
 with open(dst/f'FirLOD{lod}.obj','w') as f:
  f.write('# CC0 Poly Haven fir_tree_01; reduced with fast-simplification; UV nearest-source transfer\n')
  vertex_offset=1
  for mat,(p,t,uv) in enumerate(parts):
   f.write(f'g part{mat}\nusemtl tree{mat}\n')
   for v in p:f.write('v %.7g %.7g %.7g\n'%tuple(v))
   for u in uv:f.write('vt %.7g %.7g\n'%tuple(u))
   for tri in t+vertex_offset:f.write('f '+' '.join(f'{i}/{i}' for i in tri)+'\n')
   vertex_offset+=len(p)
 report.append({'lod':lod,'triangles':sum(len(t) for _,t,_ in parts),'uvTransfer':'nearest source vertex; inspect leaf edges'})
(ROOT/'Reports/SerenityPeaks/Phase6/fir-reduction.json').write_text(json.dumps(report,indent=2));print(report)

