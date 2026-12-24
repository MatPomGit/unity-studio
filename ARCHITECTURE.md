# Architektura — `MatPomGit/unity-studio`

`unity-studio` działa wyłącznie w Unity Editorze — nie wymaga serwera, konta chmurowego ani samodzielnej aplikacji wykonywalnej. Katalogi `renders/` oraz `outputs/` pozostają lokalne.

## 1. Struktura i granice repozytorium

* **`Assets/Studio/Editor`:** generuje zasoby przez API Unity (bez ręcznego tworzenia YAML) oraz udostępnia akcje integrujące biblioteki `lib-*`.
* **`Assets/Studio/Runtime`:** zawiera wyłącznie powiązanie zapisanego klipu z `PlayableDirector` w neutralnym przykładzie (`StudioClipAsset`).
* **`Packages/manifest.json`:** deklaracja wersji pakietów (w tym przypiętych commitów); `packages-lock.json` jest już zapisany przez Unity; sprawdź go w czystym imporcie.
* **`ProjectSettings/ProjectVersion.txt`:** wymagana wersja instalacji Unity Editor.
* **`studio.ps1`:** lokalna instalacja, test importu oraz uruchamianie testów w trybie `-batchmode`.

## 2. Odpowiedzialność bibliotek (`lib-*`)

`unity-studio` nie duplikuje algorytmów, importerów ani generatorów z bibliotek — wywołuje ich publiczne API:

| Biblioteka | Zakres odpowiedzialności | Wywołanie ze Studio | Zasoby lokalne / wynik |
| --- | --- | --- | --- |
| `lib-cinematic` | Mechanizm profili i nagrań | profile / Recorder | `renders/`, `outputs/` |
| `lib-vehicles` | Pasywna choreografia filmowa | prefab / klip | `Assets/GeneratedVehicles/` |
| `lib-imaging` | Obróbka po nagraniu | SDR / lokalny ONNX | `renders/` |
| `lib-assets` | `ModelIntake` i ogólny import modeli | `PrepareModels` | `Assets/PreparedModels/` |
| `lib-landscape` | Fikcyjne krajobrazy dekoracyjne i zapis scen | `GenerateLandscape` | sceny lokalne |
| `lib-vfx` | Niezależne prefaby efektów i scena pokazowa | `GenerateVfx` | przypięty commit pakietu |
| `lib-characters` | Kwalifikacja humanoidalnych Avatarów i klipów | `PrepareCharacters` | niezależnie od `lib-assets` |
| `lib-materials` | Wspólne dekoracyjne materiały URP Lit (bez parametrów fizycznych) | `GenerateMaterials`, `ImportVisuals` | paleta materiałów |

## 3. Orkiestracja i przepływ danych (`StudioWorkspace`)

1. **`StudioWorkspace`** integruje sześć powyższych API poprzez polecenia `BuildScene` oraz `BuildQueues`.
2. Każda biblioteka pozostaje właścicielem swoich zasobów. Workspace kopiuje wyłącznie scenę i `TerrainData` do odrębnego lokalnego katalogu, zachowując wspólne materiały jako referencje.
3. **`workspace.json`** jest zapisywany po kroku `preflight`. Kolejne uruchomienie ponownie wykorzystuje istniejący komplet dla tej samej konfiguracji pakietów.
4. **Paleta materiałów (`ImportVisuals`):** `lib-materials` pobiera wybrane neutralne materiały z lokalnego źródła bez jego modyfikacji. Workspace preferuje ukończoną paletę importowaną; w razie jej braku generuje domyślną paletę pięciu ustawień. `fingerprint` obejmuje wybraną paletę i nakłada jej materiały ścieżki, drzew oraz parametry terenu na kopię sceny.

## 4. Sceny i renderowanie URP

* Studio jest właścicielem parametrów czterech zasobów URP oraz treści własnych scen.
* Generator tworzy `MaterialStudy.scenetemplate` przez `SceneTemplateService`; sceny można duplikować lub tworzyć z wykorzystaniem Unity Scene Templates.
* Kamera demonstracyjna ma daleką płaszczyznę `8000 m` (1 jednostka Unity = 1 metr).
* Własne sceny korzystają z `LOD Group`, wypiekanych lub wspieranych przez URP technik GI, `Terrain` oraz standardowych materiałów PBR.
* Projekt nie narzuca niestandardowego renderera; funkcje eksperymentalne i sprzętowe wymagają osobnej weryfikacji.
