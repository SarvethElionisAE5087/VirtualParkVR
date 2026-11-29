import json,re,hashlib
from pathlib import Path
from phase4_fetch_assets import fetch,ROOT
report=ROOT/'Reports/SerenityPeaks/Phase5';cache=ROOT/'SourceDownloads/Phase5/Audio';dest=ROOT/'Assets/SerenityPeaks/Phase5/AudioSources'
sources={'ball-impact':'https://freesound.org/people/Blankened/sounds/505628/','swing-creak':'https://freesound.org/people/DanielVega/sounds/610413/'}
items=[]
for name,url in sources.items():
    html=fetch(url,report/(name+'-source.html')).decode()
    if 'creativecommons.org/publicdomain/zero' not in html:raise RuntimeError('CC0 license not verified')
    preview=next(u for u in re.findall(r'https://cdn[^\s"<>]+-hq\.mp3',html) if u.startswith('https://cdn.'))
    data=fetch(preview,cache/(name+'.mp3'));dest.mkdir(parents=True,exist_ok=True);(dest/(name+'.mp3')).write_bytes(data)
    items.append({'name':name,'source':url,'license':'CC0-1.0','download':preview,'sha256':hashlib.sha256(data).hexdigest(),'note':'Public MP3 preview; source preserved outside Assets. Swing source is artificial foley, not a field recording.'})
(report/'audio-provenance.json').write_text(json.dumps(items,indent=2));print('Two CC0 audio sources downloaded with license evidence.')
