"""Bounded selection of actual child models from the same pinned MIT Rocketbox source."""
from pathlib import Path
import concurrent.futures, json
import phase4_fetch_assets as shared

shared.DEST=shared.ROOT/'Assets/SerenityPeaks/Phase5'
shared.CACHE=shared.ROOT/'SourceDownloads/Phase5'
models=['Female_Child_01','Male_Child_01']
selected=[]
for item in shared.TREE:
    p=item['path'];n=Path(p).name
    if any(p.startswith('Assets/Avatars/Children/'+m+'/') for m in models):
        if n in [m+'.fbx' for m in models] or n.endswith(('_body_color.tga','_head_color.tga','_opacity_color.tga','_body_normal.tga','_head_normal.tga')): selected.append(item)
    if '/Animations/' in p and n in ['m_run_slow_01.max.fbx','f_run_slow_01.max.fbx']:selected.append(item)
provenance=list(concurrent.futures.ThreadPoolExecutor(max_workers=2).map(shared.asset,selected))
shared.fetch(shared.BASE+'LICENSE.md',shared.DEST/'Licenses/Rocketbox-MIT.txt')
report=shared.ROOT/'Reports/SerenityPeaks/Phase5';report.mkdir(parents=True,exist_ok=True)
(report/'asset-provenance.json').write_text(json.dumps(provenance,indent=2))
print(f'Imported {len(selected)} pinned model/texture/animation source files; manifest recorded.')
