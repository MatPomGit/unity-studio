# Praca w studio

1. `powershell -NoProfile -File .\studio.ps1 -Action Open`.
2. Otwórz scenę MaterialStudy, sprawdź profil Draft i kadr. Utwórz nową scenę lub zapisz kopię przykładu pod inną nazwą; nie modyfikuj animacji demonstracyjnej podczas nagrywania własnej Timeline.
3. Pracuj w Draft, potem LookDev. Dla krajobrazu włącz natywne LOD Group, Terrain i testuj cienie oraz clipping na docelowych ujęciach; nie zwiększaj zasięgu cieni do zasięgu kamery bez pomiaru GPU.
4. W oknie `Tools > Cinematic > Studio` wskaż gotową kolejkę `Assets/Studio/Settings/DemoQueue.asset` lub utwórz własną. Film: np. 3840 × 2160, 30 fps. Photo: pojedyncza klatka w wyższej rozdzielczości. Zapisuj lokalnie, preferuj sekwencje PNG i składaj film po nagraniu. Recorder wymaga aktywnej sceny/play mode. Nie nagrywaj w trybie `-nographics`.
5. Porównaj pliki z zakresem klatek, sprawdź obraz, ewentualne braki i czas. Przełącz z powrotem do Draft przed edycją. Materiały sceny pozostają wspólne. PNG jest jedynym automatycznym formatem sekwencji obecnego MVP.

`-Action Test` uruchamia import i weryfikację zasobów bez modyfikacji istniejących. Kiedy Unity nie startuje, otwórz log z `outputs/`, sprawdź wersję Editora, licencję i rozwiązywanie pakietów. Nie wyłączaj zabezpieczeń pakietów. Wszelkie dodatkowe integracje wymagają osobnego odbioru.

Film MP4: `studio.ps1 -Action Encode -ReceiptPath <ścieżka-do-receipt.json>` korzysta z lokalnego FFmpeg (PATH lub `-FFmpegPath`), sprawdza dowód integralności i nie nadpisuje plików. Jest to kodowanie bez dźwięku H.264; sekwencja PNG pozostaje materiałem źródłowym.

## Ustawienia grafiki

`ConfigureProfiles` (lub menu Apply Recommended Profiles) ustawia postprocessing URP, HDR, Forward/Forward+, wygładzanie, kaskady, atlas cieni i LUT wg tabeli w README. Wygenerowane sceny używają HDR i MSAA z Pipeline Asset. Nie włączaj równocześnie TAA i MSAA. Nie skaluj automatycznie rozdzielczości Film/Photo. Zachowaj Render Graph, Terrain Shaders, Exposure, Inverse Squared i Reflection Probe Rotation; opcjonalne Bicubic Lightmap Sampling ma sens po wypieczeniu lightmap. Nie włączaj globalnego VRS ani kosztownych dodatkowych efektów bez pomiarów. Dla ręcznego malowania terenu użyj Add/Enable TerrainCollider w Inspectorze; nie jest wymagany do nagrywania. Odbiór ustawień na RTX 4080 i 4K pozostaje osobny. [URP asset](https://docs.unity.com/en-us/engine/6000.7/manual/render-pipelines/universal-render-pipeline/urp-reference/universalrp-asset).

## Dodatkowe techniki URP (nie są automatycznie skonfigurowane)

1. `Tools > Studio > Film Renderer Settings` lub `Photo Renderer Settings` otwiera odpowiedni Universal Renderer. Dodaj Screen Space Ambient Occlusion (jeśli w danej wersji dostępne, wybierz GTAO), Screen Space Reflection. Dostosuj Volume Override SSR. Nie dodawaj ich do Draft.
2. Surface Cache GI wymaga wyłączenia Static Batching, ustawienia Default Mesh Buffer Target na Raw w Graphics, dodania Renderer Feature oraz Global Volume Override Surface Cache Global Illumination. Na DX12 używa sprzętowego śledzenia promieni, jeśli sprzęt i konfiguracja to wspierają; nie jest to path tracing. Nie łącz tej techniki z baked GI. Ustaw ją dla konkretnej produkcji dopiero po ocenie jakości i pamięci GPU.
3. W filmie zwiększ rozgrzewanie klatek dla technik temporalnych, porównuj cienie i odbicia na klatkach testowych, zapisuj wyniki. Zobacz instrukcje Unity 6.7: [SSR](https://docs.unity.com/en-us/engine/6000.7/manual/lighting-overview/lighting/reflection-probes/ssr/ssr-enable), [Surface Cache GI](https://docs.unity.com/en-us/engine/6000.7/manual/lighting-overview/lighting/surface-cache-gi/set-up).

Modele z lib-assets: skopiuj pliki wraz z teksturami do Assets/ModelInbox, uruchom `studio.ps1 -Action PrepareModels` przy zamkniętym Editorze. W GUI użyj Tools > Assets > Prepare Selection/Inbox. Sprawdź każdy intake.json, skalę i materiały. Model źródłowy pozostaje nietknięty. Używaj wyłącznie materiałów z prawami do wykorzystania; oba katalogi lokalne.

Krajobraz: przy zamkniętym Unity uruchom `studio.ps1 -Action GenerateLandscape`. Jeżeli masz własny LandscapePreset, wskaż go przez `-LandscapePreset Assets/Example.asset`. Wygenerowany katalog i ścieżka sceny pojawią się w logu Editor. Dostosuj kadr, materiały i roślinność; nie zastępuj rzeczywistego odbioru jakości samym wynikiem generowania.

Efekty filmowe: przy zamkniętym Unity uruchom `studio.ps1 -Action GenerateVfx` z opcjonalnym `-VfxPreset Assets/Example.asset`. Otwórz scenę wskazaną w logu, ustaw własne ujęcie i zweryfikuj jakość. Zasoby służą wyłącznie dekoracjom artystycznym; nie modelują zdarzeń fizycznych.

Postacie: skopiuj posiadane modele i animacje do Assets/CharacterInbox, zamknij Editor, uruchom `studio.ps1 -Action PrepareCharacters`. Raport kwalifikuje Avatar i istniejące klipy; nie zmienia importera i nie zgaduje kości. Prefaby przygotowuj przez lib-assets; animacje komponuj w Timeline.

Materiały: przy zamkniętym Unity uruchom `studio.ps1 -Action GenerateMaterials` z opcjonalnym `-MaterialPreset Assets/Example.asset`. Otwórz scenę wskazaną w logu; użyj utworzonych materiałów w istniejących scenach i zweryfikuj wygląd. Źródłowe tekstury nie są zmieniane.

## Pierwsze otwarcie pełnego studia

1. Zainstaluj Unity Editor 6000.7.1f1 i Git oraz Python (`py.exe`), aktywuj licencję. Opcjonalnie FFmpeg do MP4.
2. Uruchom `studio.ps1 -Action Check`, następnie `studio.ps1 -Action Open`. Domyślny workspace jest generowany raz dla wersji receptury oraz przypiętej konfiguracji pakietów i lockfile. Każdy nowy zestaw ma osobny katalog.
3. W Tools > Studio > Workspace wybierz sceny i zasoby. Wygenerowane prefabrykaty i materiały wykorzystuj we własnej scenie. GardenStudy jest przykładem z własnym TerrainData i wspólnymi materiałami.
4. Uruchom `studio.ps1 -Action RenderPreview` przy zamkniętym Unity lub kliknij Render quick preview w panelu Workspace. Alternatywnie wybierz Preview queue, otwórz Tools > Cinematic > Studio i wskaż asset. Check queue, potem Render / resume. Sprawdź 12 klatek 640×360 i receipt.json. Film queue generuje właściwy klip i zdjęcie 4K po jawnym `-Action RenderFilm`; nie jest uruchamiana automatycznie.
5. Odbiór lokalny: `studio.ps1 -Action Test` (preflight i EditMode) lub powtórzenie samych testów przez `-Action EditTests`; rzeczywisty render ocenić osobno. Zobacz logi w outputs. `NewWorkspace` zachowuje poprzednie wersje.

Nie usuwa się istniejących wygenerowanych scen. Po błędzie częściowy katalog pozostaje do wglądu; kolejne przygotowanie tworzy nowy, jeśli nie ma kompletnego zestawu. Pakiety Timeline i Cinemachine są częścią dystrybucji 6.7; jeśli ich nie włączono, użyj Package Manager.

Paleta pięciu neutralnych materiałów domyślnych powstaje automatycznie. Import neutralnych materiałów: przygotuj lokalny projekt źródłowy z rzeczywistymi plikami tekstur (nie wskaźnikami Git LFS), uruchom `studio.ps1 -Action ImportVisuals -ReferenceProject "C:\ścieżka\do\projektu"`. Odbierz report.txt w nowym katalogu Reference-*, a następnie otwórz studio. Nowy workspace uwzględnia paletę, jeśli kompletna; wcześniejsze sceny i pliki źródłowe pozostają nienaruszone. Importowane obrazy pozostają lokalne; publikuj wyłącznie własne lub odpowiednio licencjonowane zasoby.
