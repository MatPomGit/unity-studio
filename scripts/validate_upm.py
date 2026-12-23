"""Validate Studio UPM metadata without resolving or fabricating packages."""
import argparse
import json
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
PIN = re.compile(r"https://github\.com/MatPomGit/(lib-[a-z]+)\.git\?path=/Packages/(com\.matpom\.[a-z]+)#([0-9a-f]{40})")
VERSION = re.compile(r"\d+\.\d+\.\d+(?:[-+][0-9A-Za-z.-]+)?")

def validate(root, require_lock=False):
    errors, warnings = [], []
    def read(name):
        try:
            value = json.loads((root / "Packages" / name).read_text(encoding="utf-8"))
            if not isinstance(value, dict):
                raise ValueError("expected JSON object")
            return value
        except (OSError, ValueError) as exc:
            errors.append(f"{name}: {exc}")
            return {}
    manifest = read("manifest.json")
    deps = manifest.get("dependencies")
    if not isinstance(deps, dict):
        return errors + ["manifest dependencies must be an object"], warnings
    if manifest.get("enableLockFile") is not True:
        errors.append("enableLockFile must be true")
    custom = {k: v for k, v in deps.items() if k.startswith("com.matpom.")}
    if not custom:
        errors.append("No Studio packages declared")
    testables = manifest.get("testables")
    if not isinstance(testables, list) or not all(isinstance(x, str) for x in testables) or set(testables) != set(custom) or len(testables) != len(custom):
        errors.append("testables must list every Studio package exactly once")
    for name, value in custom.items():
        match = PIN.fullmatch(value) if isinstance(value, str) else None
        suffix = name.removeprefix("com.matpom.")
        repo = "lib-landskape" if suffix == "landscape" else "lib-" + suffix
        if not match or match.group(1) != repo or match.group(2) != name:
            errors.append(f"{name}: invalid pinned Git dependency")
    for name in ("com.unity.render-pipelines.universal", "com.unity.recorder"):
        value = deps.get(name)
        if not isinstance(value, str) or not VERSION.fullmatch(value):
            errors.append(f"{name}: explicit version required")
    if not (root / "Packages" / "packages-lock.json").exists():
        (errors if require_lock else warnings).append("packages-lock.json missing; resolve with Unity")
        return errors, warnings
    locked = read("packages-lock.json").get("dependencies")
    if not isinstance(locked, dict):
        return errors + ["lock dependencies must be an object"], warnings
    for name, value in deps.items():
        entry = locked.get(name)
        if not isinstance(entry, dict) or entry.get("depth") != 0 or entry.get("version") != value:
            errors.append(f"{name}: direct lock entry differs from manifest")
            continue
        if name in custom and (entry.get("source") != "git" or not isinstance(value, str) or entry.get("hash") != value.rsplit("#", 1)[-1]):
            errors.append(f"{name}: Git lock hash/source mismatch")
    for name, entry in locked.items():
        if not isinstance(entry, dict) or not isinstance(entry.get("dependencies"), dict):
            errors.append(f"{name}: invalid lock entry")
            continue
        for child in entry["dependencies"]:
            if child not in locked:
                errors.append(f"{name}: missing locked dependency {child}")
    return errors, warnings

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=ROOT)
    parser.add_argument("--require-lock", action="store_true")
    args = parser.parse_args()
    errors, warnings = validate(args.root, args.require_lock)
    print(json.dumps({"status": "FAIL" if errors else "WARN" if warnings else "PASS",
                      "errors": errors, "warnings": warnings}, indent=2))
    return int(bool(errors))

if __name__ == "__main__":
    sys.exit(main())
