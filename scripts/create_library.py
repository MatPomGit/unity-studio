"""Generate a local, unpublished Unity library package."""
import argparse
from datetime import date
import json
from pathlib import Path
import re
import shutil
import tempfile

ROOT = Path(__file__).resolve().parents[1]


def generate(slug, destination, description, studio=ROOT, template=None):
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
        if template is not None:
            template = Path(template).resolve()
            contract = json.loads((template / "config/component.json").read_text(encoding="utf-8"))
            if contract.get("type") != "lib" or contract.get("schema_version") != 1:
                raise ValueError("Invalid library template")
            if not (template / ".github/workflows/ci.yml").is_file():
                raise ValueError("Template CI missing")
            shutil.copytree(template, staging, ignore=shutil.ignore_patterns(
                ".git", "__pycache__", "build", ".venv"))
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
        write(staging / ".gitignore", "Library/\nTemp/\nObj/\nLogs/\nUserSettings/\nBuild/\n[Bb]uilds/\n*.csproj\n*.sln\n__pycache__/\n")
        write(staging / "CHANGELOG.md", "# Changelog\n\n## 0.1.0\n\n- Initial UPM scaffold.\n")
        write(staging / "ROADMAP.md", "# Roadmap\n\n- [ ] E0: Kontrakt i zakres biblioteki\n- [ ] E1: Implementacja\n- [ ] E2: Testy Unity i integracja\n- [ ] E3: Odbiór i wydanie\n")
        write(staging / "ARCHITECTURE.md", "# Architektura\n\nRuntime: kod niezależny od UnityEditor.\n\nEditor: narzędzia edytora.\n\nTests/Editor: testy EditMode.\n")
        write(staging / "TEMPLATE_SETUP.md", "# Przygotowanie repozytorium\n\n"
              "Szkielet lokalny nie jest pełnym repozytorium zgodnym ze standardem MatPomGit. "
              "Przed publikacją zastosuj aktualny wspólny standard konfiguracji, CI, polityk "
              "i dokumentacji; nie kopiuj metadanych innego komponentu bez adaptacji.\n")
        if template is not None:
            url = "https://github.com/MatPomGit/" + target.name
            contract.update(component_id=target.name, display_name="MatPom " + title,
                            version="0.1.0", release_status="scaffold", owner="MatPomGit",
                            language="C#", distribution_kind="upm", package_identifier=name,
                            source_paths=["Packages/" + name],
                            peer_dependencies=[{"name": "Unity", "version": match.group(1)}],
                            repository_url=url, documentation_url=url + "/tree/main/docs")
            write_json(staging / "config/component.json", contract)
            api_path = staging / "config/api.json"
            api = json.loads(api_path.read_text(encoding="utf-8"))
            api.update(name=name, api_version="0.1.0")
            write_json(api_path, api)
            citation_path = staging / "CITATION.cff"
            citation = citation_path.read_text(encoding="utf-8")
            if 'title: "REPLACE_LIB_TITLE"' not in citation:
                raise ValueError("Unexpected citation template")
            write(citation_path, citation.replace('title: "REPLACE_LIB_TITLE"',
                                                  "title: " + json.dumps("MatPom " + title)))
            state_path = staging / "PROJECT_STATE.yaml"
            state = state_path.read_text(encoding="utf-8")
            replacements = {
                "component_id: REPLACE_COMPONENT_ID": "component_id: " + target.name,
                "owner: REPLACE_OWNER": "owner: MatPomGit",
                "updated: null": "updated: " + date.today().isoformat(),
            }
            for old, new in replacements.items():
                if old not in state:
                    raise ValueError("Unexpected project state template: " + old)
                state = state.replace(old, new)
            write(state_path, state)
            readme = (template / "README.md").read_text(encoding="utf-8")
            write(staging / "README.md", readme.replace("REPLACE_LIB_TITLE", "MatPom " + title))
            mkdocs = (template / "mkdocs.yml").read_text(encoding="utf-8")
            write(staging / "mkdocs.yml", mkdocs.replace('site_name: "Biblioteka"',
                                                        "site_name: " + json.dumps("MatPom " + title)))
            # Keep security contact and release evidence unconfigured until verified.
            # Preserve the canonical roadmap and repository policies.
            for relative in (".gitignore", "ROADMAP.md", "TEMPLATE_SETUP.md", "ARCHITECTURE.md", "CHANGELOG.md"):
                source = template / relative
                if source.is_file():
                    shutil.copyfile(source, staging / relative)
        if template is not None:
            profiles = staging / "docs/profiles"
            if profiles.is_dir():
                for profile in profiles.iterdir():
                    if profile.is_dir() and profile.name != "unity":
                        shutil.rmtree(profile)
            # Audit only identity metadata; policy examples and the unconfigured
            # security contact intentionally retain their template markers.
            for relative in ("config/component.json", "config/api.json",
                             "CITATION.cff", "PROJECT_STATE.yaml", "README.md"):
                data = (staging / relative).read_text(encoding="utf-8")
                if re.search(r"\bREPLACE_[A-Z][A-Z0-9_]*\b", data):
                    raise ValueError("Unresolved identity placeholder: " + relative)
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
    parser.add_argument("--template", type=Path, help="Local checkout of repo-template-lib")
    args = parser.parse_args()
    try:
        print(generate(args.slug, args.destination, args.description, template=args.template))
    except (ValueError, OSError) as exc:
        parser.exit(1, str(exc) + "\n")


if __name__ == "__main__":
    main()
