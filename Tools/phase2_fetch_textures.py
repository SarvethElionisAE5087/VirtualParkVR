"""Acquire selected CC0 Poly Haven PBR maps, retaining source URLs and hashes.

Only images are downloaded. Existing files are reused. Unity configures importers separately.
"""
import concurrent.futures
import hashlib
import io
import json
from pathlib import Path
import urllib.request
from PIL import Image
import numpy as np

ROOT=Path(__file__).resolve().parents[1]
DEST=ROOT/'Assets/SerenityPeaks/Phase2/ScannedTextures'
SETS=['wood_planks_grey','rock_boulder_dry','gravel_floor_02','rocky_terrain_02','sparse_grass']

def fetch(item):
    name,kind=item
    url=f'https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/{name}/{name}_{kind}_1k.jpg'
    target=DEST/f'{name}_{kind}.jpg'
    if not target.exists():
        with urllib.request.urlopen(url,timeout=45) as response:
            data=response.read()
        img=Image.open(io.BytesIO(data)); img.verify()
        target.write_bytes(data)
    return {'file':target.relative_to(ROOT).as_posix(),'url':url,'sha256':hashlib.sha256(target.read_bytes()).hexdigest()}

def main():
    DEST.mkdir(parents=True,exist_ok=True)
    with concurrent.futures.ThreadPoolExecutor(max_workers=3) as pool:
        files=list(pool.map(fetch,[(s,k) for s in SETS for k in ['diff','nor_gl','rough']]))
    for name in SETS:
        rough=np.asarray(Image.open(DEST/f'{name}_rough.jpg').convert('L'))
        packed=np.zeros((*rough.shape,4),dtype=np.uint8)
        packed[:,:,3]=255-rough
        Image.fromarray(packed).save(DEST/f'{name}_metallic_smoothness.png')
    report={'license':'CC0','licenseUrl':'https://polyhaven.com/license',
            'sources':[f'https://polyhaven.com/a/{s}' for s in SETS],
            'files':files,'derived':'Metallic R=0; alpha=1-roughness. Original GL normal map retained.'}
    (ROOT/'Reports/SerenityPeaks/Phase2/texture-provenance.json').write_text(json.dumps(report,indent=2))
    print(json.dumps({'sets':len(SETS),'downloadedMaps':len(files),'bytes':sum((ROOT/f['file']).stat().st_size for f in files)}))

if __name__=='__main__':main()
