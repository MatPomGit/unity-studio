# ROADMAP

Plan wspólny Unity Studio i sześciu bibliotek, 2026-12-24. Cel: lokalne studio filmowe, jedno środowisko edycji i rejestracji, bez konieczności pracy w czasie rzeczywistym podczas finalnego renderu. Zachowaj KISS, URP i standard metrów; brak nowego renderera, serwera czy rozbudowy bibliotek na zapas.

Stan bazowy: Studio 0.3.0, Editor 6000.7.1f1 z ProjectVersion.txt, URP 17.7.0, Recorder 5.1.8. Sześć pakietów przypiętych do commitów. Dwa piny równe main, cztery wcześniejsze piny mają identyczne drzewa. CI Studio 40/40 EditMode i 1/1 PlayMode na Linux/llvmpipe. Windows/RTX 4080 i rejestracja Recorder na rzeczywistym GPU: NOT_RUN. Nie utożsamiaj testów z jakością finalnego obrazu.

Zadania w Issues, wersje w Milestones, jeden PR na spójny etap. Odhaczaj tylko potwierdzone kryteria z dowodem. Postęp: `python scripts/roadmap_progress.py`.

## Kolejność rozwoju

| Wydanie robocze | Rezultat | Szacunkowy nakład |
| --- | --- | --- |
| 0.4.0 | Odbiór istniejącego przepływu na Andromedzie; profile i kolejki, film oraz zdjęcie | 1–2 sesje |
| 0.5.0 | Wygodny model pracy nad ujęciami; import rekwizytów, materiałów, postaci i dekoracji | 3–5 sesji |
| 0.6.0 | Wizualna jakość kompozycji, roślinności, oświetlenia i pasywnych VFX; pomiary Draft/Film | 3–5 sesji |
| 1.0.0 | Stabilny, powtarzalny pakiet z odbiorem, dokumentacją i licencjami | 2–3 sesje |

Są to propozycje kolejnych wersji i prac, nie potwierdzone terminy. Najpierw zbadaj rzeczywiste blokery i popraw je w minimalnym zakresie. SemVer bibliotek jest niezależny od numeru Studio.

## M0 Koncepcja

- [x] M0.1 Cel, role bibliotek i przepływ autorski opisane w architekturze oraz README. | evidence: https://github.com/MatPomGit/unity-studio/commit/94146d7ab3c514a38d0ae61c5bbe2078af247449
- [ ] M0.2 Zatwierdź cel MVP: świeży klon, jedno polecenie PrepareAll/Open, neutralna scena, testowy film 1080p i zdjęcie; następnie finalne 4K.

## M1 Architektura

- [x] M1.1 Walidacja struktury, metadanych, dokumentacji i spójności plików przechodzi na bazowym main. | evidence: https://github.com/MatPomGit/unity-studio/actions/runs/51492852137
- [x] M1.2 Kontrakty sześciu bibliotek, zakresy ich odpowiedzialności i aktualne piny określone w manifestach i architekturze. | evidence: https://github.com/MatPomGit/unity-studio/commit/94146d7ab3c514a38d0ae61c5bbe2078af247449
- [ ] M1.3 Ujednolić oznaczenia wersji Editor w dokumentacji z ProjectVersion.txt; wygenerować i zweryfikować lock przez rzeczywisty import.

## M2 MVP

- [ ] M2.1 Na Andromedzie uruchom Check, PrepareAll/Open, ponowienie i Test. Zachowaj istniejący workspace oraz wyniki z tym samym fingerprintem.
- [ ] M2.2 Wygeneruj neutralny test 24 klatek 1920 × 1080 przy 24 FPS i jedno zdjęcie; preflight, liczba klatek, rozmiary i hashe mają przejść.
- [ ] M2.3 Przerwij render i wznów tylko niedokończone ujęcia; brak mutacji wejściowych assetów i odtworzenie profilu edycji.

## M3 Implementacja

- [x] M3.1 Bazowe 40 testów EditMode wszystkich pakietów i 1 test PlayMode działają na Linux/llvmpipe (nie GPU). | evidence: https://github.com/MatPomGit/unity-studio/actions/runs/51492852111
- [ ] M3.2 Jedno okno robocze scen i ujęć: kamery, Timeline, zakres czasu, profil, kolejka i status. Wykorzystaj istniejące API, zamiast nowej konfiguracji.
- [ ] M3.3 Odbierz w osobnych etapach import modeli, paletę, fikcyjny krajobraz, neutralne gesty i pasywne efekty. Przypinaj tylko zaakceptowane rewizje.

## M4 Walidacja

- [ ] M4.1 Pomiary na Andromedzie: 1080p Draft, cel p95 czasu klatki do 33,3 ms w referencyjnej scenie; zapis warunków, mediany, p95, VRAM i czasu importu.
- [ ] M4.2 Film: 240 klatek 3840 × 2160 przy 24 FPS oraz zdjęcie 4K; weryfikacja PNG, opcjonalny lokalny MP4, kontrola wizualna cieni, tekstur, LOD, migotania i akcji Timeline.
- [ ] M4.3 Odbiór przełączania Draft/LookDev/Film/Photo, awarii, wznowienia i powrotu do podglądu. Audyt licencji, kosztów i zależności.

## M5 Użyteczność

- [ ] M5.1 Świeży klon na Windows z zainstalowaną licencjonowaną wersją Unity uruchamia pełny workspace bez ręcznej konfiguracji generatora.
- [ ] M5.2 Trzy krótkie neutralne sceny referencyjne: ogród, szeroki krajobraz i scena postaci z efektami. Zapisane przykłady oraz instrukcja jednego procesu.

## M6 Stabilizacja

- [ ] M6.1 Zamknij rzeczywiste regresje; sprawdź lockfile, SemVer i kompatybilność wszystkich sześciu bibliotek, czysty import i niezależny review.
- [ ] M6.2 Zabezpiecz integralność renderów, praw do zasobów i dokumentacji. Powtórz odbiór w Windows na dokładnej rewizji kandydata.

## M7 Wydanie stabilne

- [ ] M7.1 Po odrębnej zgodzie wydaj stabilne 1.0.0 z identyfikowalnym artefaktem, instrukcją instalacji i sumami.
- [ ] M7.2 Odbiorca otwiera świeży klon, przygotowuje neutralną scenę, nagrywa film i zdjęcie bez ręcznej konfiguracji generatora.

## Roadmapy bibliotek

| Pakiet | Odpowiedzialność i priorytet |
| --- | --- |
| [lib-cinematic](https://github.com/MatPomGit/lib-cinematic/blob/main/ROADMAP.md) | P0: profile, Timeline, Recorder, kontrola i wznawianie |
| [lib-assets](https://github.com/MatPomGit/lib-assets/blob/main/ROADMAP.md) | P1: bezpieczne przygotowanie modeli i prefabów |
| [lib-materials](https://github.com/MatPomGit/lib-materials/blob/main/ROADMAP.md) | P1: palety URP Lit, tekstury i kontrola praw |
| [lib-landskape](https://github.com/MatPomGit/lib-landskape/blob/main/ROADMAP.md) | P2: fikcyjne krajobrazy, dekoracje i roślinność |
| [lib-characters](https://github.com/MatPomGit/lib-characters/blob/main/ROADMAP.md) | P2: katalog, neutralne klipy i retargeting |
| [lib-vfx](https://github.com/MatPomGit/lib-vfx/blob/main/ROADMAP.md) | P2: pasywne efekty artystyczne i jakość obrazu |

P0 odblokowuje odbiór narzędzia; P1 dostarcza zasoby, P2 wzbogaca kompozycję. Bez nowych bibliotek przed wynikiem pomiarów. Każdy pakiet posiada własny zestaw kryteriów; Studio integruje, nie duplikuje.

## Kierunek po 1.0

Eksperymentuj z jakością oświetlenia, stabilnością czasową, wysoką rozdzielczością i materiałami tylko na mierzalnych porównaniach. Ray tracing, path tracing, akumulacja próbek, EXR lub inne dodatkowe formaty są opcjonalne wyłącznie po potwierdzeniu wsparcia przez bieżący URP i Recorder. Nie stanowią wymagania wydania 1.0. Sceny i efekty pozostają artystyczne, bez symulacji operacyjnej i automatycznych zachowań.

Szacunkowo 10–16 dalszych spójnych PR do stabilnego odbioru, zależnie od rzeczywistych usterek na Windows/GPU; nie twórz mikro-PR tylko dla statystyki.
