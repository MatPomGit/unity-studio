"""Generate a local, unpublished Unity library package."""
import argparse
import json
from pathlib import Path
import re
import shutil
import tempfile

ROOT = Path(__file__).resolve().parents[1]


def generate(slug, destination, description, studio=ROOT):
    if not re.fullmatch(r"[a-z][a-z0-9]*(?:-[a-z0-9]+)*", slug):
        raise ValueError("Use a lowercase library slug, e.g. future-tools")
    if not description.strip():
        raise ValueError("Description is required")
    name = "com.matpom." + slug
    destination = Path(destination).resolve()
    target = destination / ("lib-" + slug)
    if target.exists() or target.is_symlink():
        raise FileExistsError(target)
    version_text = (studio / "ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8")
    match = re.search(r"^m_EditorVersion: (\d+\.\d+)\.", version_text, re.M)
    if not match:
        raise ValueError("Cannot determine Unity version")
    destination.mkdir(parents=True, exist_ok=True)
    title = "".join(part.title() for part in slug.split("-"))
    namespace = "MatPom." + title
    with tempfile.TemporaryDirectory(dir=destination) as temp:
        staging = Path(temp) / target.name
        package = staging / "Packages" / name
        package.mkdir(parents=True)
        def write(path, data):
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(data, encoding="utf-8")
        def write_json(path, data):
            write(path, json.dumps(data, indent=2) + "\n")
        write_json(package / "package.json", {
            "name": name, "version": "0.1.0", "displayName": "MatPom " + title,
            "description": description, "unity": match.group(1),
            "license": "Apache-2.0", "author": {"name": "Mateusz Pomianek"},
            "dependencies": {}
        })
        write_json(package / "Runtime" / (namespace + ".asmdef"),
                   {"name": namespace, "rootNamespace": namespace})
        write_json(package / "Editor" / (namespace + ".Editor.asmdef"),
                   {"name": namespace + ".Editor", "references": [namespace],
                    "includePlatforms": ["Editor"]})
        write_json(package / "Tests/Editor" / (namespace + ".Tests.asmdef"),
                   {"name": namespace + ".Tests", "references": [namespace],
                    "includePlatforms": ["Editor"], "optionalUnityReferences": ["TestAssemblies"]})
        write(package / "Tests/Editor/PackageSmokeTests.cs",
              "using NUnit.Framework;\n\nnamespace " + namespace +
              ".Tests\n{\n    public class PackageSmokeTests\n    {\n"
              "        [Test]\n        public void AssemblyLoads()\n"
              "        {\n            Assert.That(typeof(PackageSmokeTests).Assembly, Is.Not.Null);\n"
              "        }\n    }\n}\n")
        write(staging / "README.md", "# MatPom " + title + "\n\n" +
              "Lokalny szkielet biblioteki UPM. Przed publikacją wykonaj import Unity, "
              "uzupełnij dokumentację i zatwierdź pliki .meta.\n")
        shutil.copyfile(studio / "LICENSE", staging / "LICENSE")
        shutil.copyfile(studio / "LICENSE", package / "LICENSE.md")
        if target.exists() or target.is_symlink():
            raise FileExistsError(target)
        staging.rename(target)
    return target


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("slug")
    parser.add_argument("--destination", type=Path, required=True)
    parser.add_argument("--description", required=True)
    args = parser.parse_args()
    try:
        print(generate(args.slug, args.destination, args.description))
    except (ValueError, OSError) as exc:
        parser.exit(1, str(exc) + "\n")


if __name__ == "__main__":
    main()
