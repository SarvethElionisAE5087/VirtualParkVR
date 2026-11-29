"""Fetch a bounded, pinned selection of MIT Rocketbox assets and CC0 audio previews."""
from pathlib import Path
import concurrent.futures, hashlib, json, re, urllib.request
from PIL import Image

ROOT=Path(__file__).resolve().parents[1]
REPORT=ROOT/'Reports/SerenityPeaks/Phase4'
DEST=ROOT/'Assets/SerenityPeaks/Phase4'
CACHE=ROOT/'SourceDownloads/Phase4'
SHA='0943055db6ec570bcef9f2c8b41c9e5467c808f9'
BASE=f'https://raw.githubusercontent.com/microsoft/Microsoft-Rocketbox/{SHA}/'
TREE=json.loads((REPORT/'rocketbox-tree.json').read_text())['tree']
MODELS=['Female_Adult_01','Female_Adult_06','Male_Adult_01','Male_Adult_07']
CLIPS=['m_idle_breathe_01','m_idle_look_around_01','m_gestic_talk_neutral_01','m_sit_chair_breathe_01','m_wave_01','m_walk_slow_01','f_idle_breathe_01','f_walk_slow_01']

def fetch(url,path):
    path.parent.mkdir(parents=True,exist_ok=True)
    if not path.exists():
        data=urllib.request.urlopen(urllib.request.Request(url,headers={'User-Agent':'VirtualParkVR-academic-asset-import'}),timeout=45).read()
        path.write_bytes(data)
    return path.read_bytes()

def asset(item):
    path=item['path']; name=Path(path).name
    original=CACHE/'Rocketbox'/path
    data=fetch(BASE+path,original)
    if len(data)!=item['size']:raise ValueError('Size mismatch: '+path)
    if path.endswith('.tga'):
        model=path.split('/')[3]; target=DEST/'Characters'/model/'Textures'/Path(name).with_suffix('.png')
        target.parent.mkdir(parents=True,exist_ok=True)
        with Image.open(original) as im:
            im.thumbnail((1024,1024),Image.Resampling.LANCZOS);im.save(target)
    else:
        target=DEST/('Animations' if '/Animations/' in path else 'Characters/'+path.split('/')[3])/name
        target.parent.mkdir(parents=True,exist_ok=True);target.write_bytes(data)
    return {'source':BASE+path,'license':'MIT','originalBytes':len(data),'originalSHA256':hashlib.sha256(data).hexdigest(),'path':target.relative_to(ROOT).as_posix(),'sha256':hashlib.sha256(target.read_bytes()).hexdigest()}

selected=[]
for item in TREE:
    p=item['path'];n=Path(p).name
    if any(p.startswith('Assets/Avatars/Adults/'+m+'/') for m in MODELS):
        if n in [m+'.fbx' for m in MODELS] or n.endswith(('_body_color.tga','_head_color.tga','_opacity_color.tga','_body_normal.tga','_head_normal.tga')):selected.append(item)
    if '/Animations/' in p and any(n==c+'.max.fbx' for c in CLIPS):selected.append(item)
if __name__=='__main__':
    provenance=list(concurrent.futures.ThreadPoolExecutor(max_workers=3).map(asset,selected))
    license_path=DEST/'Licenses/Rocketbox-MIT.txt';fetch(BASE+'LICENSE.md',license_path)
    audio=json.loads((REPORT/'audio-source-review.json').read_text())
    url='https://freesound.org/people/13anicholson/sounds/263051/'
    s=fetch(url,REPORT/'conversation-source.html').decode()
    audio.append({'name':'conversation','url':url,'licenseCC0':'creativecommons.org/publicdomain/zero' in s,'audio':re.findall(r'https://cdn[^\s"<>]+-hq\.mp3',s)})
    for a in audio:
        if not a['licenseCC0']:raise ValueError('Unverified audio license')
        url=next(u for u in a['audio'] if u.startswith('https://cdn.') and u.endswith('-hq.mp3'))
        target=CACHE/'Audio'/(a['name']+'.mp3');data=fetch(url,target)
        provenance.append({'source':a['url'],'download':url,'license':'CC0-1.0','note':'Public high-quality MP3 preview, not the lossless original.','path':target.relative_to(ROOT).as_posix(),'bytes':len(data),'sha256':hashlib.sha256(data).hexdigest()})
    (REPORT/'asset-provenance.json').write_text(json.dumps(provenance,indent=2))
    print(f'Fetched {len(selected)} selected model/texture/animation files and {len(audio)} audio previews; provenance recorded.')
