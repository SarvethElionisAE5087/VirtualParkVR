"""Preserve authoring files outside Assets before the Phase 1 migration."""
from pathlib import Path
import hashlib
import json
import zipfile

ROOT = Path(__file__).resolve().parents[1]
DEST = ROOT / "Backups" / "SerenityPeaks-20261011-Phase1"


def main():
    DEST.mkdir(parents=True, exist_ok=True)
    archive = DEST / "authoring-before.zip"
    if archive.exists():
        raise SystemExit("Snapshot already exists; refusing to overwrite it.")
    manifest = {}
    with zipfile.ZipFile(archive, "x", zipfile.ZIP_DEFLATED) as backup:
        for folder in ("Assets", "Packages", "ProjectSettings", "UserSettings"):
            for path in sorted((ROOT / folder).rglob("*")):
                if path.is_file():
                    name = path.relative_to(ROOT).as_posix()
                    data = path.read_bytes()
                    manifest[name] = {"bytes": len(data), "sha256": hashlib.sha256(data).hexdigest()}
                    backup.writestr(name, data)
    (DEST / "manifest.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    with zipfile.ZipFile(archive) as backup:
        assert backup.testzip() is None, "Backup failed CRC verification"
    print(f"Backed up and CRC-verified {len(manifest)} files: {archive}")


if __name__ == "__main__":
    main()
