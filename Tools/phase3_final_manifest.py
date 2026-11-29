"""Compare final authoring files against the verified pre-Phase-3 snapshot."""
import hashlib
import json
from pathlib import Path
import zipfile
from serenity_audit import documents

ROOT = Path(__file__).resolve().parents[1]
REPORT = ROOT / 'Reports/SerenityPeaks/Phase3'
BASELINE = 'Backups/SerenityPeaks-20261013-Phase3/authoring-before.zip'
FOLDERS = ('Assets', 'Packages', 'ProjectSettings')

def digest(data):
    return hashlib.sha256(data).hexdigest()

with zipfile.ZipFile(ROOT / BASELINE) as archive:
    old = {n: digest(archive.read(n)) for n in archive.namelist() if n.split('/')[0] in FOLDERS}
    current = {p.relative_to(ROOT).as_posix(): digest(p.read_bytes())
               for folder in FOLDERS for p in (ROOT / folder).rglob('*') if p.is_file()}
    changed = sorted(n for n in old.keys() & current.keys() if old[n] != current[n])
    added = sorted(current.keys() - old.keys())
    before = archive.read('Assets/VirtualPark_Main.unity').decode('utf-8-sig').replace('\r\n', '\n')
    after = (ROOT / 'Assets/VirtualPark_Main.unity').read_text(encoding='utf-8-sig')
    old_ids = {i for k, i, b in documents(before) if k == 1}
    new_ids = {i for k, i, b in documents(after) if k == 1}
    result = {
        'baseline': BASELINE,
        'originalGameObjects': len(old_ids),
        'retainedOriginalGameObjects': len(old_ids & new_ids),
        'currentDirectGameObjects': len(new_ids),
        'packagesUnchanged': all(old[n] == current.get(n) for n in old if n.startswith('Packages/')),
        'projectSettingsUnchanged': all(old[n] == current.get(n) for n in old if n.startswith('ProjectSettings/')),
        'originalOtherScenesUnchanged': all(old[n] == current.get(n) for n in old if n.endswith('.unity') and n != 'Assets/VirtualPark_Main.unity'),
        'deletedAuthoringFiles': sorted(old.keys() - current.keys()),
        'modifiedAuthoringFiles': changed,
        'addedAuthoringFiles': added,
        'hashes': {n: current[n] for n in changed + added},
    }
    REPORT.mkdir(parents=True, exist_ok=True)
    (REPORT / 'final-authoring-manifest.json').write_text(json.dumps(result, indent=2), encoding='utf-8')
    print(json.dumps({k: v for k, v in result.items() if k not in ('hashes', 'addedAuthoringFiles')}, indent=2))
