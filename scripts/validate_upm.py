"""Validate Studio UPM metadata without resolving or fabricating packages."""
import argparse
import json
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
PIN = re.compile(r"https://github\.com/MatPomGit/(lib-[a-z0-9-]+)\.git\?path=/Packages/(com\.matpom\.[a-z0-9.-]+)#([0-9a-f]{40})")
VERSION = re.compile(r"\d+\.\d+\.\d+(?:[-+][0-9A-Za-z.-]+)?")
# Unity's Linux build-support module adds these implicit roots to the lock.
# The editor may omit the entire cluster on Windows. Do not accept arbitrary
# extra root packages or extra edges from this platform-specific cluster.
LINUX_ROOTS = {
    "com.unity.sdk.linux-arm64", "com.unity.sdk.linux-x86_64",
    "com.unity.toolchain.linux-x86_64-linux",
}
LINUX_SYSROOT = "com.unity.sysroot.base"


def implicit_linux_roots(locked, deps):
    names = LINUX_ROOTS | {LINUX_SYSROOT}
    present = names & locked.keys()
    if not present or names & deps.keys():
        return set()
    if present != names:
        return set()
    base = locked[LINUX_SYSROOT]
    if not isinstance(base, dict):
        return set()
    version = base.get("version")
    if not isinstance(version, str) or not VERSION.fullmatch(version):
        return set()
    for name in names:
        entry = locked[name]
        expected = {} if name == LINUX_SYSROOT else {LINUX_SYSROOT: version}
        depth = 1 if name == LINUX_SYSROOT else 0
        if (not isinstance(entry, dict)
                or entry.get("source") != "registry"
                or entry.get("url") != "https://packages.unity.com"
                or entry.get("version") != version
                or entry.get("depth") != depth
                or entry.get("dependencies") != expected):
            return set()
    return LINUX_ROOTS


def unique_object(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f"duplicate JSON key: {key}")
        result[key] = value
    return result


def validate(root, require_lock=False, manifest_only=False):
    errors, warnings = [], []
    def read(name):
        try:
            value = json.loads((root / "Packages" / name).read_text(encoding="utf-8"), object_pairs_hook=unique_object)
            if not isinstance(value, dict):
                raise ValueError("expected JSON object")
            return value
        except (OSError, ValueError) as exc:
            errors.append(f"{name}: {exc}")
            return {}
    catalog = read("studio-libraries.json")
    libraries = catalog.get("libraries")
    if catalog.get("schema_version") != 1 or not isinstance(libraries, dict) or not libraries:
        return errors + ["invalid Studio library catalog"], warnings
    for name, spec in libraries.items():
        if not name.startswith("com.matpom.") or not isinstance(spec, dict) or not isinstance(spec.get("repository"), str) or type(spec.get("required")) is not bool:
            return errors + [f"{name}: invalid catalog entry"], warnings
    required = {name for name, spec in libraries.items() if spec["required"]}
    manifest = read("manifest.json")
    deps = manifest.get("dependencies")
    if not isinstance(deps, dict):
        return errors + ["manifest dependencies must be an object"], warnings
    if manifest.get("enableLockFile") is not True:
        errors.append("enableLockFile must be true")
    custom = {k: v for k, v in deps.items() if k.startswith("com.matpom.")}
    for name in sorted(required - custom.keys()):
        errors.append(f"{name}: required Studio package missing")
    testables = manifest.get("testables")
    if not isinstance(testables, list) or not all(isinstance(x, str) for x in testables) or set(testables) != set(custom) or len(testables) != len(custom):
        errors.append("testables must list every Studio package exactly once")
    for name, value in custom.items():
        match = PIN.fullmatch(value) if isinstance(value, str) else None
        if name not in libraries:
            errors.append(f"{name}: unregistered Studio package")
            continue
        repo = libraries[name]["repository"]
        if not match or match.group(1) != repo or match.group(2) != name:
            errors.append(f"{name}: invalid pinned Git dependency")
    for name in ("com.unity.render-pipelines.universal", "com.unity.recorder"):
        value = deps.get(name)
        if not isinstance(value, str) or not VERSION.fullmatch(value):
            errors.append(f"{name}: explicit version required")
    if manifest_only:
        warnings.append("Lockfile validation deferred until Unity resolves dependencies")
        return errors, warnings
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
        depth = entry.get("depth")
        if type(depth) is not int or depth < 0:
            errors.append(f"{name}: invalid lock depth")
        if not isinstance(entry.get("version"), str) or not entry["version"]:
            errors.append(f"{name}: invalid lock version")
        for child, requested in entry["dependencies"].items():
            if not isinstance(requested, str) or not requested:
                errors.append(f"{name}: invalid dependency version for {child}")
            target = locked.get(child)
            if not isinstance(target, dict):
                errors.append(f"{name}: missing locked dependency {child}")
                continue
            child_depth = target.get("depth")
            if type(depth) is int and type(child_depth) is int and child_depth > depth + 1:
                errors.append(f"{name}: inconsistent depth for {child}")
    reachable = set()
    pending = list(deps.keys() | implicit_linux_roots(locked, deps))
    while pending:
        name = pending.pop()
        if name in reachable:
            continue
        reachable.add(name)
        entry = locked.get(name)
        if isinstance(entry, dict) and isinstance(entry.get("dependencies"), dict):
            pending.extend(entry["dependencies"])
    for name in sorted(locked.keys() - reachable):
        errors.append(f"{name}: unreachable lock entry")
    return errors, warnings

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=ROOT)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--require-lock", action="store_true")
    mode.add_argument("--manifest-only", action="store_true")
    args = parser.parse_args()
    errors, warnings = validate(args.root, args.require_lock, args.manifest_only)
    print(json.dumps({"status": "FAIL" if errors else "WARN" if warnings else "PASS",
                      "errors": errors, "warnings": warnings}, indent=2))
    return int(bool(errors))

if __name__ == "__main__":
    sys.exit(main())
