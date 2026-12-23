# Architektura

`Assets/Studio/Editor` generuje zasoby z API Unity, bez ręcznie tworzonego YAML. `Assets/Studio/Runtime` zawiera wyłącznie powiązanie zapisanego klipu z PlayableDirector neutralnego przykładu. Użytkownik tworzy sceny i materiały w `Assets/Studio`. `Packages/manifest.json` to deklaracja wersji pakietów; Unity sam zapisuje `packages-lock.json`. `ProjectSettings/ProjectVersion.txt` określa wersję wymaganej instalacji. `studio.ps1` prowadzi instalację lokalną i test importu.

`lib-cinematic` jest właścicielem mechanizmu profili i nagrań. Studio jest właścicielem parametrów czterech zasobów URP i treści scen; nie duplikuje algorytmów biblioteki. Nie potrzebuje serwera, konta chmurowego ani aplikacji wykonywalnej poza Editorem. `renders/` i `outputs/` są lokalne.

Generator tworzy `MaterialStudy.scenetemplate` przez SceneTemplateService. Sceny można duplikować lub tworzyć przez Scene Templates Unity. Kamera demonstracyjna ma daleką płaszczyznę 8000 m; jednostka Unity odpowiada metrowi. Własne sceny korzystają z LOD Group, wypiekanych lub wspieranych przez URP technik GI, terrain i typowych materiałów PBR. Funkcje eksperymentalne i sprzętowe wymagają oddzielnej weryfikacji. Nie narzucamy niestandardowego renderera.

ModelIntake należy do lib-assets; Studio przygotowuje modele poleceniem PrepareModels i przechowuje wyniki lokalnie w Assets/PreparedModels. Nie duplikuje importera ani standardu.

Lib-landskape odpowiada za fikcyjne krajobrazy dekoracyjne i zapis nowych scen. Studio uruchamia jego polecenie GenerateLandscape, bez kopiowania generatora.

Lib-vfx generuje niezależne, artystyczne prefaby efektów i scenę pokazową. Studio włącza pakiet przez dokładny commit i wywołuje GenerateVfx bez kopiowania kodu.

Lib-characters kwalifikuje humanoidalne Avatary i klipy; oddzielnie od ogólnego importu modeli lib-assets. Studio integruje jego polecenie PrepareCharacters bez kopiowania kodu.

Lib-materials odpowiada za wspólne dekoracyjne materiały URP Lit, nie za parametry fizyczne. Studio uruchamia akcję GenerateMaterials i korzysta z przygotowanej palety.

StudioWorkspace integruje sześć publicznych API przez BuildScene i BuildQueues. Każda biblioteka jest właścicielem swoich zasobów, Workspace kopiuje wyłącznie scenę i TerrainData do odrębnego lokalnego katalogu (wspólne materiały pozostają referencjami). Manifest workspace.json zapisany po preflight; kolejne uruchomienie wykorzystuje istniejący komplet dla tej samej konfiguracji pakietów.

ImportVisuals korzysta z lib-materials, który odbiera wybrane neutralne materiały z lokalnego źródła. Workspace preferuje ukończoną paletę importowaną, a przy jej braku generuje domyślną paletę pięciu ustawień. Fingerprint obejmuje wybraną paletę; jej materiały ścieżki, drzew i parametry terenu stosuje do kopii sceny. Nie modyfikuje źródeł.
