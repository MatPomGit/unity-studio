# Komponenty sceny — `unity-studio`

Mapa powiązań uzupełniająca [ARCHITECTURE.md](../../ARCHITECTURE.md) (bez duplikowania definicji).

* **`StudioBootstrap` (`Editor`)** — przygotowanie i inicjalizacja sceny w edytorze.
* **`StudioClipAsset` (`Runtime`)** — powiązanie klipu z `PlayableDirector`.

## Zależności od bibliotek (`lib-*`)

* Nagrania i profile: `lib-cinematic`
* Adaptacja modeli: `lib-assets`
* Krajobrazy: `lib-landscape` (zweryfikuj pisownię w `Packages/manifest.json`)
* Efekty wizualne: `lib-vfx`
* Postacie: `lib-characters`
* Materiały: `lib-materials`
