# Unity Studio 0.3.0

Szablon studia do przygotowywania animacji, zdjęć i filmów w Unity 6.7 LTS. URP, metry, liniowa przestrzeń barw, prosty interfejs edytora. Nie jest grą ani systemem symulacji.

## Windows

Zainstaluj w Unity Hub Editor 6000.7.0f1 oraz Git for Windows. Aktywuj własną licencję Unity. W katalogu repozytorium:

```powershell
powershell -NoProfile -File .\studio.ps1 -Action Check
powershell -NoProfile -File .\studio.ps1 -Action Open
```

`Open` przygotowuje pełny workspace i otwiera Unity ze sceną GardenStudy. Powtórzenie wykorzystuje gotowy workspace dla tej wersji receptury i przypiętych pakietów, nie nadpisuje scen, materiałów ani profili. `PrepareAll` przygotowuje cały workspace bez otwierania okna; `NewWorkspace` generuje osobny zestaw, `Initialize` tylko bazę. `Test` sprawdza import, kolejki i uruchamia testy EditMode. `EditTests` uruchamia testy NUnit EditMode sześciu bibliotek i wymaga niepustego raportu XML. `-UnityEditorPath` pozwala wskazać inną lokalizację tej samej wersji Editora. Nagrania: `renders/`; logi: `outputs/`.

## Praca w studio

Gotowy film MP4: po nagraniu zainstaluj lokalnie FFmpeg (z `libx264`), a następnie uruchom `powershell -NoProfile -File .\studio.ps1 -Action Encode -ReceiptPath <ścieżka-do-receipt.json>`. Skrypt zweryfikuje sumy SHA-256 i kolejność klatek, odczyta fps, zapisze `film.mp4` obok plików źródłowych bez nadpisywania. Zdjęcie pozostaje PNG.

W `Tools > Studio` można przygotować zasoby i otworzyć demonstrację. W `Tools > Cinematic > Studio` wybierz gotową kolejkę `Assets/Studio/Settings/DemoQueue.asset` lub własną kolejkę. Szczegóły: [procedura pracy](docs/runbook.md).

| Profil | Zastosowanie | Skala / MSAA | Cienie |
|---|---|---|---|
| Draft | płynne prototypowanie | 0,6 / 1 | 150 m |
| LookDev | światło i materiały | 1 / 2 | 500 m |
| Film | nagranie | 1 / 4 | 1500 m |
| Photo | stopklatka | 1 / 8 | 2000 m |

Scena MaterialStudy zawiera zapisany klip animacji kamery na 10 s, przydzielony do PlayableDirector; nie uruchamia się sam podczas rozgrzewania. Szablon `MaterialStudy.scenetemplate` jest gotowy do powielania. Wspólna korekcja obrazu: ACES i delikatny bloom.

Nagrywanie i narzędzia scen należą do przypiętej biblioteki [lib-cinematic](https://github.com/MatPomGit/lib-cinematic). Unity Recorder umożliwia przechwytywanie ze stałą częstotliwością klatek niezależnie od wydajności podglądu. Kolejne sceny nie wymagają kopiowania kodu.

Status: wdrożono źródła i automatyzację; kompilacja, import pakietów, czas i jakość renderu wymagają odbioru na docelowym Unity. Nie deklarujemy path tracingu ani działania akumulacji Recorder z URP. Zobacz [ROADMAP](ROADMAP.md).

Po pierwszym rzeczywistym imporcie zatwierdź przez PR plik lock, metadane `.meta` oraz potrzebne wygenerowane zasoby i ustawienia projektu. Nie zapisuj cache ani gotowych nagrań.

Modele 3D (pakiet lib-assets): umieść posiadane modele w `Assets/ModelInbox/`, zamknij Editor i uruchom `powershell -NoProfile -File .\studio.ps1 -Action PrepareModels`. Gotowe prefaby i raporty w `Assets/PreparedModels/`. Oba katalogi są lokalne. [Wspólny standard modeli 3D](https://github.com/MatPomGit/lib-assets/blob/4cab93ee2dfab9cf1e88a395de0d956f2dff4625/docs/models.md).

Krajobraz (lib-landskape): `powershell -NoProfile -File .\studio.ps1 -Action GenerateLandscape` tworzy nową scenę z domyślną konfiguracją. Opcjonalnie `-LandscapePreset Assets/Example.asset`. W Unity: Tools > Landscape > Generate Selected. Wygenerowane sceny pozostają lokalne w Assets/GeneratedLandscapes; domyślny stylizowany krajobraz 200×200 m zawiera kamerę, światło, własne materiały, drzewa, ścieżkę i wizualną wodę. Własne presety mogą mieć większy teren. [Dokumentacja](https://github.com/MatPomGit/lib-landskape).

Efekty filmowe (lib-vfx): `powershell -NoProfile -File .\studio.ps1 -Action GenerateVfx` tworzy scenę pokazową siedmiu artystycznych efektów. Prefaby nie startują samoczynnie i są przeznaczone do ręcznego sterowania w Timeline. Opcjonalnie `-VfxPreset Assets/Example.asset`; w Unity Tools > VFX > Generate Selected. Wygenerowane prefaby i scena pozostają lokalne w Assets/GeneratedVfx. [Dokumentacja](https://github.com/MatPomGit/lib-vfx).

Postacie (lib-characters): umieść własne modele i klipy w Assets/CharacterInbox, zamknij Editor i uruchom `powershell -NoProfile -File .\studio.ps1 -Action PrepareCharacters`. Raport i katalog referencji do istniejących klipów w Assets/PreparedCharacters. Narzędzie nie tworzy ani nie zgaduje szkieletu; retargeting należy zweryfikować w Animatorze. W Unity: Tools > Characters > Prepare Inbox. [Dokumentacja](https://github.com/MatPomGit/lib-characters).

Materiały (lib-materials): `powershell -NoProfile -File .\studio.ps1 -Action GenerateMaterials` tworzy paletę sześciu neutralnych materiałów URP Lit i scenę pokazową. Materiały są nieprzezroczyste; tekstury PBR możesz przypisać we własnym presecie. Opcjonalnie `-MaterialPreset Assets/Example.asset`; w Unity Tools > Materials > Generate Selected. Wygenerowane zasoby lokalne w Assets/GeneratedMaterials. [Dokumentacja](https://github.com/MatPomGit/lib-materials).

## Gotowy workspace

Panelem `Tools > Studio > Workspace` otwórz GardenStudy lub wybierz osobną scenę krajobrazu, paletę, efekty, prefab obiektu i manekina. Zestaw tworzy własne dane terenu (sculpt nie zmienia sceny przykładowej), dekoracje i przygotowaną animację 2,4 s. `PreviewQueue.asset` (12 klatek 640×360) służy do szybkiego odbioru, `FilmQueue.asset` zawiera film 4K i zdjęcie; wybierz ją w `Tools > Cinematic > Studio`. `RenderPreview` uruchamia lekką kolejkę w interaktywnym Editorze, `RenderFilm` jawnie uruchamia 4K. Samo otwarcie lub przygotowanie nie renderuje automatycznie. Workspace pozostaje lokalny w Assets/GeneratedStudio. Tworząc własne sceny, korzystaj z jego prefabów i materiałów; jeśli chcesz edytować wspólny materiał, użyj kopii. Demonstracja ma stylizowane, oryginalne zasoby; nie jest dowodem fotorealizmu.

## Neutralna paleta i import z lokalnego projektu

Domyślny GardenStudy korzysta z pięciu neutralnych ustawień referencyjnych barwy, metaliczności i gładkości. Import własnych tekstur zastępuje dostępną paletę domyślną.

`studio.ps1 -Action ImportVisuals -ReferenceProject "C:\ścieżka\do\projektu"` odczytuje wybrane neutralne ustawienia materiałów oraz kopiuje i optymalizuje wybrane tekstury wyłącznie lokalnie. Oryginały nie są zmieniane, nie pobieramy danych z sieci. Po imporcie powstaje nowy workspace, który używa dostępnych materiałów terenu i dekoracji; poprzednie wersje pozostają nienaruszone. Brak plików lub wskaźnik Git LFS nie daje materiału do użycia. Używaj tylko zasobów z prawami do wykorzystania.

## Tworzenie nowych bibliotek UPM

W PowerShell, z katalogu Unity Studio i lokalną kopią kanonicznego [repo-template-lib](https://github.com/MatPomGit/repo-template-lib):

```powershell
py scripts/create_library.py lighting --destination .. --description "Cinematic lighting tools" --template ../repo-template-lib
````

Generator tworzy lokalne `lib-lighting/Packages/com.matpom.lighting`, adaptuje kontrakty, cytowanie i stan projektu, zachowuje polityki oraz CI szablonu. Nie nadpisuje istniejących bibliotek, nie publikuje repozytorium i nie rejestruje zależności w Studio. Bez `--template` tworzy jedynie minimalny szkielet UPM.

CI Studio sprawdza generowanie z przypiętej rewizji szablonu i uruchamia jego walidatory. Przed integracją wykonaj rzeczywisty import Unity, testy EditMode i zatwierdź metadane .meta; następnie zarejestruj bibliotekę w Packages/studio-libraries.json oraz przypnij zweryfikowany commit w Packages/manifest.json. Nie traktuj statycznej walidacji jako dowodu kompilacji Unity.

### Planowanie rejestracji biblioteki

Po utworzeniu i zweryfikowaniu biblioteki można przygotować plan rejestracji:

```powershell
py scripts/register_library.py com.matpom.lighting --repository lib-lighting --sha <pelny-40-znakowy-SHA>
````

Polecenie wypisuje JSON z proponowanymi wersjami `studio-libraries.json` i `manifest.json`, w tym wpisem w `testables`. Nie zapisuje plików. Nowy komponent jest opcjonalny; istniejące wpisy nie są nadpisywane. Podaj rzeczywisty SHA po niezależnej weryfikacji pakietu. Aktualna implementacja sprawdza format SHA, nie jego istnienie na GitHub.

Przed zastosowaniem planu sprawdź nazwę i kompatybilność package.json, zakres zmian oraz prawa do dystrybucji. Zmiany wprowadź przez PR, wykonaj import Unity, wygeneruj rzeczywisty lockfile i uruchom `py scripts/validate_upm.py --require-lock` oraz testy EditMode. Nie generuj lockfile ręcznie. Automatyczny zapis i zdalna weryfikacja pozostają odrębnymi etapami rozwoju narzędzia.
