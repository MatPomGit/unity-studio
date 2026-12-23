"""Plan explicit registration of a pinned Studio library without writing files."""
import argparse
import copy
import json
from pathlib import Path
import re

from validate_upm import ROOT, PIN, unique_object


def plan(root, name, repository, sha):
    url = f"https://github.com/MatPomGit/{repository}.git?path=/Packages/{name}#{sha}"
    if not PIN.fullmatch(url):
        raise ValueError("Expected MatPom package, library repository and full lowercase commit SHA")
    def read(filename):
        return json.loads((root / "Packages" / filename).read_text(encoding="utf-8"),
                          object_pairs_hook=unique_object)
    catalog = copy.deepcopy(read("studio-libraries.json"))
    manifest = copy.deepcopy(read("manifest.json"))
    libraries = catalog["libraries"]
    deps = manifest["dependencies"]
    testables = manifest["testables"]
    if name in libraries or name in deps or name in testables:
        raise ValueError("Package already registered; updates require a separate operation")
    if any(spec["repository"] == repository for spec in libraries.values()):
        raise ValueError("Repository already registered")
    libraries[name] = {"repository": repository, "required": False}
    deps[name] = url
    testables.append(name)
    return {"studio-libraries.json": catalog, "manifest.json": manifest}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("name")
    parser.add_argument("--repository", required=True)
    parser.add_argument("--sha", required=True)
    parser.add_argument("--root", type=Path, default=ROOT)
    args = parser.parse_args()
    try:
        result = plan(args.root, args.name, args.repository, args.sha)
    except (ValueError, OSError, KeyError, TypeError) as exc:
        parser.exit(1, str(exc) + "\n")
    print(json.dumps(result, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
