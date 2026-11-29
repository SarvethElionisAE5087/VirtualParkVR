"""Selected CC0 Poly Haven assets; retain hashes and upstream manifests, limit maps to 1K."""
import concurrent.futures,hashlib,json,urllib.request,time
from pathlib import Path
from PIL import Image
ROOT=Path(__file__).resolve().parents[1]
SRC=ROOT/'SourceDownloads/Phase6'
DST=ROOT/'Assets/SerenityPeaks/Phase6/Environment'
NAMES=['tree_small_02','fern_02','grass_medium_01','shrub_01','dandelion_01','flower_heliophila','grass_ground','leafy_grass','fir_tree_01']
def get(url):
 for i in range(3):
  try:
   with urllib.request.urlopen(urllib.request.Request(url,headers={'User-Agent':'VirtualParkVR educational environment / CC0 asset integration'}),timeout=90) as r:return r.read()
  except Exception:
   if i==2:raise
   time.sleep(1)
def main():
 jobs=[]
 for n in NAMES:
  mp=SRC/(n+'.files.json')
  if not mp.exists():mp.write_bytes(get('https://api.polyhaven.com/files/'+n))
  d=json.loads(mp.read_text());dest=DST/n;dest.mkdir(parents=True,exist_ok=True)
  if 'fbx' in d:
   f=d['fbx']['1k']['fbx'];jobs.append((n,dest/(n+'.fbx'),f))
   # Select the actual exporter dependencies; no displacement needed in VR.
   for path,v in f['include'].items():
    if any(s in path for s in ['_diff_','_nor_gl_','_rough_','_alpha_']):jobs.append((n,dest/Path(path).name,v))
   for k,v in d.items():
    if 'alpha' in k.lower() and '1k' in v:
     f=v['1k'].get('png',next(iter(v['1k'].values())))
     if not any(j[2]['url']==f['url'] for j in jobs):jobs.append((n,dest/Path(f['url']).name,f))
  else:
   for kind in ['diff','nor_gl','rough']:
    k=next(k for k in d if k.lower()==kind or k.endswith('_'+kind) or (kind=='diff' and k=='Diffuse'))
    f=d[k]['1k'].get('jpg',next(iter(d[k]['1k'].values())));jobs.append((n,dest/Path(f['url']).name,f))
 def download(job):
  n,p,v=job
  if not p.exists():p.write_bytes(get(v['url']))
  raw=p.read_bytes();digest=hashlib.md5(raw).hexdigest()
  if digest!=v['md5']:raise ValueError('Upstream MD5 mismatch: '+str(p))
  return {'asset':n,'path':p.relative_to(ROOT).as_posix(),'source':v['url'],'bytes':len(raw),'sha256':hashlib.sha256(raw).hexdigest()}
 with concurrent.futures.ThreadPoolExecutor(max_workers=3) as pool:files=list(pool.map(download,jobs))
 report={'license':'CC0','licenseUrl':'https://polyhaven.com/license','sources':['https://polyhaven.com/a/'+n for n in NAMES],'files':files}
 (SRC/'environment-provenance.json').write_text(json.dumps(report,indent=2))
 print(json.dumps({'files':len(files),'MB':sum(f['bytes'] for f in files)/1e6}))
if __name__=='__main__':main()

