# Historia zmian

Wszystkie istotne zmiany użytkowe w repozytorium `MatPomGit/unity-studio`.

## Unreleased

* Integracja Vehicles i Imaging, generyczna scena pojazdu, optyka filmowa oraz zweryfikowany graf UPM z importu Unity. Usunięto uszkodzone lokalne zasoby URP; Unity odtwarza je podczas importu.

* Cztery profile URP z jawnym postprocessingiem, HDR i jakością cieni. Akcja ConfigureProfiles aktualizuje istniejące profile na żądanie bez ponownego generowania scen.

* Pierwszy start zapisuje nienazwany kontekst sceny w lokalnym obszarze roboczym przed generowaniem addytywnym. Nie nadpisuje scen użytkownika. Przy problemie aktywacji zapisuje i otwiera ponownie tymczasową scenę.

* Weryfikacja wersji Unity na podstawie ProjectVersion.txt zamiast dawnego 6000.7.0f1. Test porównuje dowód workspace między procesami, sprawdza lockfile oraz wymaga testów Studio i sześciu bibliotek.

### Dodano
* Wydzielenie modułów `.asmdef` w `Assets/Studio/` (`Runtime`, `Editor`, `Tests/EditMode`, `Tests/PlayMode`) o jednokierunkowym grafie zależności.
* Workflow GitHub Actions `.github/workflows/ci.yml` z kontrolą spójności plików `.meta` i uruchamianiem testów Unity (`editmode`/`playmode`) w granicach zasady *zero-spend*.
* Konfigurację `.github/dependabot.yml` dla cotygodniowych aktualizacji `github-actions` (limit 2 otwartych `PR`).
* Szablon `.github/pull_request_template.md`, plik `.editorconfig` oraz decyzje architektoniczne w `docs/adr/` (`0001-moduly-asmdef.md`, `0002-security-boundaries.md`).

### Zmieniono
* Uproszczono i ujednolicono `AGENTS.md`, `.github/AGENT_WORKFLOW.md`, `.github/ACTIONS_POLICY.md` oraz `ARCHITECTURE.md` pod kątem specyfiki `unity-studio` i zasad KISS, DRY, SOLID, SSOT oraz YAGNI.
* Dostosowano `.gitattributes` (reguły Git LFS i końców linii dla plików Unity) oraz scalono reguły `.gitignore`.

### Usunięto
* Nieaktualne odwołania szablonowe `app-*` (w tym profile innych platform, zbędne walidatory Pythona i zduplikowane pliki stanu).

## 0.3.0

### Dodano
* Pięć neutralnych ustawień referencyjnych oraz automatyczny dobór palety do nowego `workspace`.
* Lokalną adaptację tekstur.

## 0.2.0

### Dodano
* Wspólny generator `workspace` i panel `Workspace` (zachowanie lokalnych wyników bez nadpisywania).
* Przykładową scenę `GardenStudy`, paletę, prefab dekoracyjny, manekin z klipem, krajobraz, efekty oraz kolejki podgląd/film/zdjęcie.
* Integrację bibliotek `lib-*` i odpowiadające akcje: `PrepareModels`, `GenerateLandscape`, `GenerateVfx`, `PrepareCharacters` oraz `GenerateMaterials`.
* Projekt Unity 6.7 LTS z URP, przypiętą bibliotekę `lib-cinematic`, generator profili i sceny, neutralną animację kamery oraz skrypt Windows.

### Zmieniono
* Utrwalono stabilne GUID źródeł C#.

### Usunięto
* Nieużywany przykład w Pythonie oraz profile innych platform; uproszczono dokumentację i walidację.

## 0.1.0

### Dodano
* Początkową strukturę projektu.
