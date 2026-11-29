"""Read-only Unity YAML inventory. Does not substitute for Editor/Play Mode checks."""
from pathlib import Path
from collections import Counter
import argparse
import hashlib
import json
import re

ROOT = Path(__file__).resolve().parents[1]
DOCUMENT = re.compile(r"^--- !u!(\d+) &(-?\d+)[^\n]*\n", re.M)
REFERENCE = re.compile(r"\{fileID: (-?\d+)(?:, guid: ([0-9a-f]{32}), type: \d+)?\}")


def documents(text):
    matches = list(DOCUMENT.finditer(text))
    return [(int(m[1]), m[2], text[m.end():matches[i+1].start() if i+1 < len(matches) else len(text)])
            for i, m in enumerate(matches)]


def value(text, field):
    match = re.search(r"^  " + re.escape(field) + r": (.*)$", text, re.M)
    return match[1] if match else None


def audit():
    guid_paths = {}
    duplicates = {}
    for folder in ("Assets", "Packages", "Library/PackageCache"):
        for path in (ROOT / folder).rglob("*.meta"):
            # Unity does not import package sample/documentation folders ending in '~'.
            if any(part.endswith("~") for part in path.relative_to(ROOT / folder).parts):
                continue
            match = re.search(r"^guid: ([0-9a-f]{32})", path.read_text(encoding="utf-8-sig", errors="replace"), re.M)
            if match:
                guid = match[1]
                name = path.relative_to(ROOT).as_posix()[:-5]
                if guid in guid_paths:
                    duplicates.setdefault(guid, [guid_paths[guid]]).append(name)
                guid_paths[guid] = name
    inventory = []
    for path in sorted((ROOT / "Assets").rglob("*")):
        if path.is_file() and path.suffix != ".meta":
            inventory.append({"path": path.relative_to(ROOT).as_posix(), "bytes": path.stat().st_size,
                              "type": path.suffix, "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
    scenes = []
    unresolved_assets = []
    for item in inventory:
        path = ROOT / item["path"]
        if path.suffix not in (".unity", ".prefab", ".mat", ".asset"):
            continue
        content = path.read_text(encoding="utf-8-sig", errors="replace")
        if not content.startswith("%YAML"):
            continue
        unresolved = sorted({g for _, g in REFERENCE.findall(content)
                             if g and not g.startswith("0000000000000000") and g not in guid_paths})
        if unresolved:
            unresolved_assets.append({"path": item["path"], "unresolvedExternalGuids": unresolved})
    for path in sorted((ROOT / "Assets").rglob("*.unity")):
        text = path.read_text(encoding="utf-8-sig")
        docs = documents(text)
        ids = {i for _, i, _ in docs}
        dangling, missing = set(), set()
        for file_id, guid in REFERENCE.findall(text):
            if file_id == "0":
                continue
            if guid and not guid.startswith("0000000000000000") and guid not in guid_paths:
                missing.add(guid)
            elif not guid and file_id not in ids:
                dangling.add(file_id)
        scripts = []
        for kind, file_id, body in docs:
            if kind == 114:
                script = value(body, "m_Script")
                match = re.search(r"guid: ([0-9a-f]{32})", script or "")
                scripts.append({"fileID": file_id, "class": value(body, "m_EditorClassIdentifier"),
                                "reference": script, "path": guid_paths.get(match[1]) if match else None})
        scenes.append({"path": path.relative_to(ROOT).as_posix(), "directObjects": sum(k == 1 for k,_,_ in docs),
                       "directCameras": sum(k == 20 for k,_,_ in docs),
                       "directAudioListeners": sum(k == 81 for k,_,_ in docs),
                       "prefabGuids": re.findall(r"m_SourcePrefab: \{fileID: \d+, guid: ([0-9a-f]{32})", text),
                       "missingExternalGuids": sorted(missing), "danglingLocalIds": sorted(dangling),
                       "scripts": scripts,
                       "audioSources": [{"fileID": i, "resource": value(b, "m_Resource") or value(b, "m_audioClip"),
                                         "minDistance": value(b, "MinDistance"), "maxDistance": value(b, "MaxDistance"),
                                         "spatialBlendCurve": re.search(r"panLevelCustomCurve:.*?value: ([\d.]+)", b, re.S)[1]
                                         if "panLevelCustomCurve:" in b else None} for k,i,b in docs if k == 82]})
    return {"notice": "Static serialized-file audit only; prefab contents and runtime behavior need Unity validation.",
            "unityVersion": (ROOT / "ProjectSettings/ProjectVersion.txt").read_text().strip(),
            "packages": json.loads((ROOT / "Packages/manifest.json").read_text())["dependencies"],
            "assetCounts": dict(Counter(p["type"] for p in inventory)),
                       "duplicateGuids": duplicates, "unresolvedAssets": unresolved_assets,
                       "scenes": scenes, "assets": inventory}


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", default="Reports/SerenityPeaks/static-audit.json")
    args = parser.parse_args()
    result = audit()
    target = (ROOT / args.output).resolve()
    if not target.is_relative_to(ROOT):
        raise SystemExit("Report must be inside the project")
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_text(json.dumps(result, indent=2), encoding="utf-8")
    print(f"Inventoried {len(result['assets'])} assets. Report: {target}")
    for scene in result["scenes"]:
        print(scene["path"], "objects:", scene["directObjects"], "missing GUIDs:", scene["missingExternalGuids"],
              "dangling local IDs:", scene["danglingLocalIds"])
