from pathlib import Path
import zipfile,hashlib,json,difflib
root=Path(__file__).resolve().parents[1]
backup=root/'Backups/SerenityPeaks-20261024-Phase6/authoring-before.zip'
changed=[];new=[];missing=[]
with zipfile.ZipFile(backup) as z:
    names={i.filename:i for i in z.infolist() if not i.is_dir()}
    for name,info in names.items():
        p=root/name
        if not p.exists():missing.append(name);continue
        old=z.read(name);now=p.read_bytes()
        if old!=now:
            changed.append(name)
            if name.startswith(('Packages/','ProjectSettings/')) or 'OpenXR Package Settings' in name:
                print(name)
                print(''.join(difflib.unified_diff(old.decode(errors='replace').splitlines(True),now.decode(errors='replace').splitlines(True)))[:3500])
    for folder in ['Assets','Packages','ProjectSettings']:
        for p in (root/folder).rglob('*'):
            if p.is_file() and p.relative_to(root).as_posix() not in names:new.append(p.relative_to(root).as_posix())
report={'backup':str(backup),'changed':changed,'created':new,'removed':missing}
(root/'Reports/SerenityPeaks/Phase6/file-manifest.json').write_text(json.dumps(report,indent=2))
print(json.dumps({'changed':len(changed),'created':len(new),'removed':missing}))
