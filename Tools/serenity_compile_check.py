"""Compile against cached Unity references without modifying Unity's compiled assemblies.

This is a C# compile check, not an Editor import, Play Mode test, or player build.
"""
from pathlib import Path
import json
import subprocess
import sys
from serenity_audit import ROOT

EDITOR = Path("C:/Program Files/Unity/Hub/Editor/6000.5.10f1/Editor/Data")
OUTPUT = ROOT / "Reports/SerenityPeaks/Compile"


def compile_assembly(name, extra_sources):
    candidates = list((ROOT / "Library/Bee/artifacts").glob(f"*.dag/{name}.rsp"))
    if not candidates:
        raise RuntimeError(f"No cached Unity response file for {name}; compile in the Editor instead.")
    original = max(candidates, key=lambda p: p.stat().st_mtime)
    lines = original.read_text(encoding="utf-8-sig").splitlines()
    result = []
    for line in lines:
        if line.startswith(("-out:", "-refout:")):
            continue
        if name.endswith("-Editor") and line.startswith('-r:') and line.endswith('/Assembly-CSharp.ref.dll"'):
            line = f'-r:"{OUTPUT.as_posix()}/Assembly-CSharp.ref.dll"'
        result.append(line)
    for path in extra_sources:
        entry = f'"{path.relative_to(ROOT).as_posix()}"'
        if entry not in result:
            result.append(entry)
    result += [f'-out:"{OUTPUT.as_posix()}/{name}.dll"', f'-refout:"{OUTPUT.as_posix()}/{name}.ref.dll"']
    rsp = OUTPUT / (name + ".rsp")
    rsp.write_text("\n".join(result), encoding="utf-8")
    command = [str(EDITOR / "NetCoreRuntime/dotnet.exe"),
               str(EDITOR / "DotNetSdk/sdk/8.0.318/Roslyn/bincore/csc.dll"), "@" + str(rsp)]
    proc = subprocess.run(command, cwd=ROOT, text=True, capture_output=True, timeout=120)
    log = proc.stdout + proc.stderr
    (OUTPUT / (name + ".log")).write_text(log, encoding="utf-8")
    print(name, "exit", proc.returncode, log[:5000])
    return {"assembly": name, "exitCode": proc.returncode, "cachedResponse": str(original.relative_to(ROOT)),
            "log": str((OUTPUT / (name + ".log")).relative_to(ROOT))}


if __name__ == "__main__":
    OUTPUT.mkdir(parents=True, exist_ok=True)
    checks = [compile_assembly("Assembly-CSharp", sorted((ROOT / "Assets/Scripts").rglob("*.cs")))]
    if checks[0]["exitCode"] == 0:
        checks.append(compile_assembly("Assembly-CSharp-Editor", sorted((ROOT / "Assets/Editor").rglob("*.cs"))))
    (OUTPUT / "result.json").write_text(json.dumps({"kind": "cached-reference C# compilation only", "checks": checks}, indent=2))
    sys.exit(1 if any(c["exitCode"] for c in checks) else 0)
