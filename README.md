# Unity Studio 0.3.0

[![CI](https://github.com/MatPomGit/unity-studio/actions/workflows/ci.yml/badge.svg)](https://github.com/MatPomGit/unity-studio/actions/workflows/ci.yml)
[![Unity 6.7 LTS](https://img.shields.io/badge/Unity-6000.7.1f1-000000?logo=unity&logoColor=white)](https://unity.com/)
[![URP](https://img.shields.io/badge/Render_Pipeline-URP-blue)](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@latest)
[![Platform](https://img.shields.io/badge/Platform-Windows-0078D6?logo=windows&logoColor=white)](#szybki-start-windows)
[![License: Apache 2.0](https://img.shields.io/badge/License-Apache_2.0-green.svg)](LICENSE)
[![GitHub Release](https://img.shields.io/github/v/release/MatPomGit/unity-studio?include_prereleases&label=Release)](https://github.com/MatPomGit/unity-studio/releases)
[![Last Commit](https://img.shields.io/github/last-commit/MatPomGit/unity-studio)](https://github.com/MatPomGit/unity-studio/commits/main)
[![Issues](https://img.shields.io/github/issues/MatPomGit/unity-studio)](https://github.com/MatPomGit/unity-studio/issues)
[![Status](https://img.shields.io/badge/Status-W_trakcie_odbioru_Unity_6.7-yellow)](https://github.com/MatPomGit/unity-studio/milestones)

Szablon studia do przygotowywania animacji, zdjęć i filmów w **Unity 6.7 LTS** (`6000.7.1f1`). Projekt wykorzystuje URP, metry, liniową przestrzeń barw oraz prosty interfejs edytora. Nie jest grą ani systemem symulacji.

> **Status:** bazowe 40/40 EditMode i 1/1 PlayMode na Unity 6000.7.1f1 w Linux/llvmpipe ([CI](https://github.com/MatPomGit/unity-studio/actions/runs/51492852111)). Fizyczny GPU i docelowy Windows, Recorder oraz jakość renderu nieodebrane.

## Szybki start (Windows)

1. Zainstaluj w Unity Hub **Editor `6000.7.1f1`** oraz **Git for Windows** i Python (launcher `py.exe`), a następnie aktywuj własną licencję Unity.
2. W katalogu repozytorium uruchom:

```powershell
powershell -NoProfile -File .\studio.ps1 -Action Check
powershell -NoProfile -File .\studio.ps1 -Action Open
```

* `Open` — przygotowuje pełny workspace i otwiera scenę `GardenStudy` (ponowne uruchomienie korzysta z gotowego zestawu dla tej samej konfiguracji bez nadpisywania scen, materiałów i profili).
* `PrepareAll` — przygotowuje cały workspace bez otwierania okna edytora.
* `NewWorkspace` — generuje osobny zestaw; `Initialize` — inicjalizuje wyłącznie bazę.
* `Test` — przygotowuje workspace, zapisuje lokalny dowód pierwszego przygotowania i sprawdza jego zgodność przed i po ponowieniu, weryfikuje lockfile i uruchamia testy `EditMode`. GPU/Recorder odbieraj osobno.
* `EditTests` — uruchamia testy NUnit `EditMode` Studio i przypiętych bibliotek i wymaga niepustego raportu XML.
* `-UnityEditorPath` — pozwala wskazać inną lokalizację tej samej wersji Editora.
* Artefakty lokalne: nagrania w `renders/`, logi w `outputs/`.

Po pierwszym rzeczywistym imporcie zatwierdź przez `PR` plik lock (`Packages/packages-lock.json`), metadane `.meta` oraz niezbędne ustawienia projektu. Nie commituj katalogów cache (`Library/`, `Temp/`) ani gotowych nagrań.

## Praca w studio

* **Menu edytora:** `Tools > Studio` (przygotowanie zasobów i demonstracja), `Tools > Studio > Workspace` (wybór sceny, palety, efektów, obiektu i manekina), `Tools > Cinematic > Studio` (wybór kolejki, np. `Assets/Studio/Settings/DemoQueue.asset`, `PreviewQueue.asset` lub `FilmQueue.asset`).
* **Kolejki:** `RenderPreview` uruchamia lekką kolejkę w interaktywnym Editorze (np. `PreviewQueue.asset`: 12 klatek `640×360`); `RenderFilm` jawnie uruchamia kolejkę 4K i zdjęcie (`FilmQueue.asset`). Samo otwarcie lub przygotowanie nie renderuje automatycznie.
* **Scena i korekcja:** `MaterialStudy` zawiera zapisany 10-sekundowy klip kamery przypięty do `PlayableDirector` (bez autostartu przy rozgrzewaniu), a `MaterialStudy.scenetemplate` służy do powielania. Wspólna korekcja obrazu: ACES i delikatny bloom.
* **Kodowanie MP4:** po nagraniu zainstaluj lokalnie FFmpeg (`libx264`) i uruchom:

```powershell
powershell -NoProfile -File .\studio.ps1 -Action Encode -ReceiptPath <ścieżka-do-receipt.json>
```

Skrypt weryfikuje sumy SHA-256, kolejność klatek oraz `fps`, po czym zapisuje `film.mp4` obok źródeł bez nadpisywania. Zdjęcia pozostają w formacie PNG.

Szczegółowa procedura operacyjna: [docs/runbook.md](docs/runbook.md).

### Profile renderowania

| Profil | Renderer | Skala / MSAA | HDR / LUT | Cienie (atlas, kaskady, zasięg) |
| --- | --- | --- | --- | --- |
| Draft | Forward | 0,6 / 1 | 32 bit / 32 | 1024, 1, 150 m |
| LookDev | Forward+ | 1 / 2 | 32 bit / 32 | 2048, 2, 400 m |
| Film | Forward+ | 1 / 4 | 64 bit / 64 | 4096, 4, 800 m |
| Photo | Forward+ | 1 / 8 | 64 bit / 64 | 8192, 4, 1200 m |

Wszystkie profile mają zasoby postprocessingu i HDR grading (ACES w scenie). Film/Photo renderują natywnie. Draft ogranicza koszt przez skalę, prostsze cienie i brak kopii głębi/koloru. Zastosuj ustawienia do istniejących profili poleceniem `studio.ps1 -Action ConfigureProfiles` przy zamkniętym Unity lub menu `Tools > Studio > Apply Recommended Profiles`. Operacja zmienia tylko wskazane właściwości czterech profili Studio; zwykłe Initialize zachowuje własne ustawienia. [Szczegóły](docs/runbook.md).

## Integracja bibliotek `lib-*`

Nagrywanie i narzędzia scen należą do przypiętej biblioteki [lib-cinematic](https://github.com/MatPomGit/lib-cinematic) (stała częstotliwość przechwytywania przez Unity Recorder, bez kopiowania kodu do kolejnych scen).

| Biblioteka | Akcja `studio.ps1` / menu | Katalogi lokalne (niecommitowane) | Uwagi |
| --- | --- | --- | --- |
| [lib-assets](https://github.com/MatPomGit/lib-assets) | `PrepareModels` | `Assets/ModelInbox/`, `Assets/PreparedModels/` | [Standard modeli 3D](https://github.com/MatPomGit/lib-assets/blob/4cab93ee2dfab9cf1e88a395de0d956f2dff4625/docs/models.md) |
| [lib-landscape](https://github.com/MatPomGit/lib-landscape) | `GenerateLandscape` / `Tools > Landscape > Generate Selected` | `Assets/GeneratedLandscapes/` | Domyślny teren `200×200 m` |
| [lib-vfx](https://github.com/MatPomGit/lib-vfx) | `GenerateVfx` / `Tools > VFX > Generate Selected` | `Assets/GeneratedVfx/` | 7 efektów sterowanych w Timeline |
| [lib-characters](https://github.com/MatPomGit/lib-characters) | `PrepareCharacters` / `Tools > Characters > Prepare Inbox` | `Assets/CharacterInbox/`, `Assets/PreparedCharacters/` | Wymaga weryfikacji retargetingu w Animatorze |
| [lib-materials](https://github.com/MatPomGit/lib-materials) | `GenerateMaterials` / `Tools > Materials > Generate Selected` | `Assets/GeneratedMaterials/` | Paleta 6 nieprzezroczystych materiałów URP Lit |
| [lib-vehicles](https://github.com/MatPomGit/lib-vehicles) | `PrepareVehicles` / `Tools > Studio > Create Vehicle Study` | `Assets/GeneratedVehicles/` | Neutralny prefab, autorski klip, podążająca kamera i kolejka |
| [lib-imaging](https://github.com/MatPomGit/lib-imaging) | `Tools > Imaging > Finish PNG Sequence` | `renders/`, `Assets/LocalModels/` | Opcjonalna obróbka SDR i lokalny ONNX |

Optyka: `Tools > Cinematic > Studio > Camera optics`. Odczytaj i modyfikuj wygenerowaną kopię VolumeProfile. `PrepareVehicles` tworzy osobny VehicleStudy i VehicleQueue, bez nadpisywania GardenStudy. Kamera jest przypięta do wizualnego CameraAnchor.

## Paleta i lokalny import tekstur

Domyślny `GardenStudy` korzysta z pięciu neutralnych ustawień referencyjnych (barwa, metaliczność, gładkość). Polecenie:

```powershell
powershell -NoProfile -File .\studio.ps1 -Action ImportVisuals -ReferenceProject "C:\ścieżka\do\projektu"
```

odczytuje wybrane ustawienia i kopiuje oraz optymalizuje tekstury wyłącznie lokalnie do nowego `workspace` (`Assets/GeneratedStudio/`), bez modyfikacji źródeł i bez pobierania z sieci. Wskaźnik Git LFS nie zastępuje pliku zasobu; używaj wyłącznie materiałów z prawami do wykorzystania.

## Tworzenie i rejestracja nowych bibliotek UPM

Z katalogu `unity-studio`, mając lokalną kopię kanonicznego [repo-template-lib](https://github.com/MatPomGit/repo-template-lib):

```powershell
py scripts/create_library.py lighting --destination .. --description "Cinematic lighting tools" --template ../repo-template-lib
```

Generator tworzy lokalne `lib-lighting/Packages/com.matpom.lighting` bez nadpisywania istniejących bibliotek, publikacji ani rejestracji w Studio. Przed integracją wykonaj import Unity, testy `EditMode` oraz zatwierdź `.meta`.

Aby przygotować plan rejestracji (wypisuje JSON bez zapisywania plików):

```powershell
py scripts/register_library.py com.matpom.lighting --repository lib-lighting --sha <pelny-40-znakowy-SHA>
```

Po czystym imporcie sprawdź istniejący lockfile. Zmianę wygenerowaną przez Unity zgłoś przez `PR` tylko wtedy, gdy jest uzasadniona. Uruchom `py scripts/validate_upm.py --require-lock` oraz testy `EditMode`. Statyczna walidacja nie zastępuje kompilacji Unity.

## Dokumentacja i zasady

* **Architektura:** [ARCHITECTURE.md](ARCHITECTURE.md)
* **Kontrakt dla agentów:** [AGENTS.md](AGENTS.md)
* **Procedura pracy:** [.github/AGENT_WORKFLOW.md](.github/AGENT_WORKFLOW.md)
* **Bezpieczeństwo:** [SECURITY.md](SECURITY.md)
* **Zarządzanie:** [GOVERNANCE.md](GOVERNANCE.md)
* **Historia zmian:** [CHANGELOG.md](CHANGELOG.md)
* **Decyzje architektoniczne:** [docs/adr/](docs/adr/)
