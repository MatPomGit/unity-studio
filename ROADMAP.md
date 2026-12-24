# ROADMAP

Plan wspólny Unity Studio i jego bibliotek, 2026-12-24. Cel: lokalne studio filmowe, jedno środowisko edycji i rejestracji, bez konieczności pracy w czasie rzeczywistym podczas finalnego renderu. Zachowaj KISS, URP i standard metrów; brak nowego renderera, serwera czy rozbudowy bibliotek na zapas.

Stan bazowy: Studio 0.3.0, Editor 6000.7.1f1 z ProjectVersion.txt, URP 17.7.0, Recorder 5.1.8. Sześć pakietów przypiętych do commitów. Dwa piny równe main, cztery wcześniejsze piny mają identyczne drzewa. CI Studio 40/40 EditMode i 1/1 PlayMode na Linux/llvmpipe. Windows/RTX 4080 i rejestracja Recorder na rzeczywistym GPU: NOT_RUN. Nie utożsamiaj testów z jakością finalnego obrazu.

Zadania w Issues, wersje w Milestones, jeden PR na spójny etap. Odhaczaj tylko potwierdzone kryteria z dowodem. Postęp: `python scripts/roadmap_progress.py` mierzy udział spełnionych kryteriów, nie nakład ani jakość.

## Kolejność rozwoju

| Wydanie robocze | Rezultat | Szacunkowy nakład |
| --- | --- | --- |
| 0.4.0 | M0–M2: odbiór istniejących kolejek i rozszerzony smoke na Andromedzie | 1–2 sesje |
| 0.5.0 | M3: integracja istniejącego UI i scen oraz sześciu pakietów | 3–5 sesji |
| 0.6.0 | M4–M5: wizualny odbiór, benchmark Draft/Film i gotowe sceny | 3–5 sesji |
| 1.0.0 | M6–M7: pełny odbiór RC, autoryzowane wydanie i ponowna instalacja | 2–3 sesje |

Przejście do kolejnej wersji dopiero po zaliczeniu przypisanych kryteriów; nie wydawaj automatycznie. Są to propozycje, nie potwierdzone terminy. Najpierw zbadaj rzeczywiste blokery i popraw je w minimalnym zakresie. SemVer bibliotek jest niezależny od numeru Studio.

## M0 Koncepcja

- [x] M0.1 Cel, role bibliotek i przepływ autorski opisane w architekturze oraz README. | evidence: https://github.com/MatPomGit/unity-studio/commit/94146d7ab3c514a38d0ae61c5bbe2078af247449
- [ ] M0.2 Zatwierdź cel MVP: świeży klon, jedno polecenie PrepareAll/Open, neutralna scena, test istniejących kolejek i zdjęcia; rozszerzony test 1080p i finalny film 4K jako osobne bramki.

## M1 Architektura

- [x] M1.1 Walidacja struktury, metadanych, dokumentacji i spójności plików przechodzi na bazowym main. | evidence: https://github.com/MatPomGit/unity-studio/actions/runs/51492852137
- [x] M1.2 Kontrakty sześciu bibliotek, zakresy ich odpowiedzialności i aktualne piny określone w manifestach i architekturze. | evidence: https://github.com/MatPomGit/unity-studio/commit/94146d7ab3c514a38d0ae61c5bbe2078af247449
- [ ] M1.3 Ujednolić Editor 6000.7.1f1 z ProjectVersion.txt, root `studio.ps1`, wymagania aktywnej licencji, Git i Python (`py.exe`). Istniejący lockfile sprawdzić w czystym imporcie, odtworzyć tylko jeśli Unity zgłosi różnicę.

## M2 MVP

- [ ] M2.1 Na Andromedzie uruchom Check, PrepareAll/Open, ponowienie i Test. Zachowaj istniejący workspace oraz wyniki z tym samym fingerprintem.
- [ ] M2.2 Odbierz domyślne Preview: 12 klatek 640 × 360 @30 FPS (lub mniej wg klipu), Film 4K @30 FPS o długości gestu (~72 klatki) i Photo 4K. Osobno kopia kolejki: 24 klatki 1080p @24 FPS. Preflight, liczby, wymiary, hashe PASS.
- [ ] M2.3 Przerwij kolejkę ≥2 ujęć po pierwszym zapieczętowanym; niezmienione receipt/hash/mtime ukończonego, osobna pełna próba nieukończonego, odrzucony uszkodzony receipt. Wejścia i układ scen bez zmian; bazowe renderery/pipeline przywrócone. Draft włącz ponownie jawnie.

## M3 Implementacja

- [x] M3.1 Bazowe 40 testów EditMode wszystkich pakietów i 1 test PlayMode działają na Linux/llvmpipe (nie GPU). | evidence: https://github.com/MatPomGit/unity-studio/actions/runs/51492852111
- [ ] M3.2 Jedno okno robocze Study/Workspace wywołuje panel kolejki należący do lib-cinematic. Kamera MainCamera i opcjonalny PlayableDirector ze sceny, zakres wynika z frames/FPS od t=0. StudioClipAsset to obecny autorski klip; ręczny Timeline Track weryfikuj osobno, bez drugiego runtime.
- [ ] M3.3 Odbierz prawnie dopuszczone modele, palety, fikcyjne krajobrazy, neutralne gesty i pasywne efekty. Przed M4 przygotuj trzy sceny referencyjne: GardenStudy, szeroki krajobraz, scena postaci z efektami. Przypinaj tylko zaakceptowane rewizje.

- [ ] M3.4 Konsumencki import Vehicles, Cinematic 0.2.0 i Imaging; pełne testy Unity na pinach, lockfile z Unity; osobne neutralne VehicleStudy i pochodna PNG.

## M4 Walidacja

- [ ] M4.1 Benchmark GardenStudy: Windows/RTX 4080, 1920 × 1080 Draft, identyczna kamera, klip, assety, ustawienia, rozgrzewka i zapisany przebieg. Cel p95 ≤33,3 ms tylko dla tego benchmarku; zapisz medianę, p95, VRAM, czas importu i warunki.
- [ ] M4.2 Przygotuj osobne neutralne ujęcie ≥10 s z faktyczną animacją (nie hold krótkiego gestu). Zapisz 240 klatek 4K @24 FPS i zdjęcie 4K, PNG/receipt, opcjonalny MP4; kontrola cieni, tekstur, LOD, migotania, timingu.
- [ ] M4.3 Sprawdź Draft/LookDev/Film/Photo, awarie, wznowienie, przywrócenie zapisanego układu scen i bazowego pipeline/rendererów. Porównuj jawne presety VFX osobno od profilu Studio. Audyt przechodnich zależności, licencji i kosztów.

## M5 Użyteczność

- [ ] M5.1 Świeży klon na Windows z zainstalowaną licencjonowaną wersją Unity uruchamia pełny workspace bez ręcznej konfiguracji generatora.
- [ ] M5.2 Udostępnij trzy wcześniej przygotowane i odebrane sceny referencyjne z M3.3–M4; jeden proces, zapisane przykłady, bez drugiego panelu renderowania.

## M6 Stabilizacja

- [ ] M6.1 Czysta instalacja RC na dokładnych pinach i lockfile, pełne testy 6× assembly EditMode oraz PlayMode, regresje integracji, SemVer/kompatybilność i niezależny review. Udokumentuj SHA, środowisko, polecenia i dowody.
- [ ] M6.2 Powtórz odbiór Windows/GPU na dokładnym RC, integralność obrazów, audyt praw i zależności przechodnich, hash artefaktu; zatwierdzenie wydania osobno.

## M7 Wydanie stabilne

- [ ] M7.1 Po osobnej zgodzie autoryzowane 1.0.0 jest faktycznie dostępne z identyfikowalnym artefaktem, instrukcją instalacji i sumami.
- [ ] M7.2 Odbiorca otwiera świeży klon, przygotowuje neutralną scenę, nagrywa film i zdjęcie bez ręcznej konfiguracji generatora.

## Roadmapy bibliotek

| Pakiet | Odpowiedzialność i priorytet |
| --- | --- |
| [lib-cinematic](https://github.com/MatPomGit/lib-cinematic/blob/main/ROADMAP.md) | P0: profile, optyka, Timeline, Recorder i receipt |
| [lib-vehicles](https://github.com/MatPomGit/lib-vehicles/blob/main/ROADMAP.md) | P1: choreografia, klip i kamera |
| [lib-imaging](https://github.com/MatPomGit/lib-imaging/blob/main/ROADMAP.md) | P2: postprodukcja, modele lokalne |
| [lib-assets](https://github.com/MatPomGit/lib-assets/blob/main/ROADMAP.md) | P1: bezpieczne przygotowanie modeli i prefabów |
| [lib-materials](https://github.com/MatPomGit/lib-materials/blob/main/ROADMAP.md) | P1: palety URP Lit, tekstury i kontrola praw |
| [lib-landscape](https://github.com/MatPomGit/lib-landscape/blob/main/ROADMAP.md) | P2: fikcyjne krajobrazy, dekoracje i roślinność |
| [lib-characters](https://github.com/MatPomGit/lib-characters/blob/main/ROADMAP.md) | P2: katalog, neutralne klipy i retargeting |
| [lib-vfx](https://github.com/MatPomGit/lib-vfx/blob/main/ROADMAP.md) | P2: pasywne efekty artystyczne i jakość obrazu |

P0 odblokowuje odbiór narzędzia; P1 dostarcza zasoby, P2 wzbogaca kompozycję. Bez nowych bibliotek przed wynikiem pomiarów. Każdy pakiet posiada własny zestaw kryteriów; Studio integruje, nie duplikuje.

## Kierunek po 1.0

Eksperymentuj z jakością oświetlenia, stabilnością czasową, wysoką rozdzielczością i materiałami tylko na mierzalnych porównaniach. Ray tracing, path tracing, akumulacja próbek, EXR lub inne dodatkowe formaty są opcjonalne wyłącznie po potwierdzeniu wsparcia przez bieżący URP i Recorder. Nie stanowią wymagania wydania 1.0. Sceny i efekty pozostają artystyczne, bez symulacji operacyjnej i automatycznych zachowań.

Szacunkowo 10–16 dalszych spójnych PR do stabilnego odbioru, zależnie od rzeczywistych usterek na Windows/GPU; nie twórz mikro-PR tylko dla statystyki.
