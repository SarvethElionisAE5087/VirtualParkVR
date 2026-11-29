"""Read-only preservation comparison and final authoring hashes after live Editor work."""
import hashlib
import json
from pathlib import Path
import zipfile
from serenity_audit import documents

ROOT=Path(__file__).resolve().parents[1]
REPORT=ROOT/'Reports/SerenityPeaks/Phase2'
def digest(data):return hashlib.sha256(data).hexdigest()
with zipfile.ZipFile(ROOT/'Backups/SerenityPeaks-20261011-Phase2/authoring-before.zip') as z:
    old={name:digest(z.read(name)) for name in z.namelist()}
    current={p.relative_to(ROOT).as_posix():digest(p.read_bytes()) for folder in ['Assets','Packages','ProjectSettings'] for p in (ROOT/folder).rglob('*') if p.is_file()}
    changed=[name for name in old if name in current and old[name]!=current[name]]
    missing=[name for name in old if name not in current]
    added=[name for name in current if name not in old]
    before=z.read('Assets/VirtualPark_Main.unity').decode('utf-8-sig').replace('\r\n','\n')
    after=(ROOT/'Assets/VirtualPark_Main.unity').read_text(encoding='utf-8-sig')
    old_ids={i for k,i,b in documents(before) if k==1}
    new_ids={i for k,i,b in documents(after) if k==1}
    old_packages=json.loads(z.read('Packages/manifest.json'))['dependencies']
    new_packages=json.loads((ROOT/'Packages/manifest.json').read_text())['dependencies']
    old_lock=json.loads(z.read('Packages/packages-lock.json'))['dependencies']
    new_lock=json.loads((ROOT/'Packages/packages-lock.json').read_text())['dependencies']
    result={'baseline':'Backups/SerenityPeaks-20261011-Phase2/authoring-before.zip',
            'originalGameObjects':len(old_ids),'retainedOriginalGameObjects':len(old_ids&new_ids),'currentDirectGameObjects':len(new_ids),
            'originalPackagePinsPreserved':all(new_packages.get(k)==v for k,v in old_packages.items()),
            'changedTransitiveVersions':{k:[v['version'],new_lock.get(k,{}).get('version')] for k,v in old_lock.items() if new_lock.get(k,{}).get('version')!=v['version']},
            'deletedAuthoringFiles':missing,'modifiedAuthoringFiles':changed,'addedAuthoringFiles':added,
            'originalOtherScenesUnchanged':all(old[n]==current[n] for n in old if n.endswith('.unity') and n!='Assets/VirtualPark_Main.unity'),
            'hashes':{n:current[n] for n in changed+added}}
    (REPORT/'final-authoring-manifest.json').write_text(json.dumps(result,indent=2))
    print(json.dumps({k:v for k,v in result.items() if k not in ['hashes','addedAuthoringFiles']},indent=2))
