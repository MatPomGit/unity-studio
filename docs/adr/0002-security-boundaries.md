# ADR-0002: Granice zaufania i zabezpieczenia w `unity-studio`

* **Status:** Zaakceptowano
* **Data:** 2026-12-24
* **Kategoria:** security, privacy, architecture

## Kontekst

`unity-studio` jest projektem Unity (`Assets/Studio`), który może przetwarzać lokalne pliki, zasoby zewnętrzne, komunikację sieciową lub sygnały z aparatury. Ogólne sformułowania z szablonu `app-*` nie określają granic właściwych dla tego repozytorium, a wskazane w nich dokumenty nie stanowią jedynego źródła prawdy.

## Decyzja

1. **Granice zaufania:** każde wejście zewnętrzne (pliki importowane, paczki/AssetBundles, odpowiedzi sieciowe, dane z czujników, zawartość `Issues`/`PR`) traktujemy jako niezaufane do czasu jawnej walidacji.
2. **Sekrety i prywatność:** klucze API, poświadczenia, dane osobowe, dane zdrowotne oraz surowe logi uczestników/studentów nie mogą trafiać do repozytorium, artefaktów CI ani `site/`.
3. **Izolacja wykonania:** kod z nieufnych forków i `PR` nie uruchamia się na stałych runnerach ani na hostach z dostępem do sekretów lub produkcji.
4. **Minimalne uprawnienia:** workflow i skrypty zachowują najmniejsze wymagane uprawnienia (np. `contents: read` w standardowym CI).

## Alternatywy

* **Tryb w pełni offline** (brak sieci i telemetrii) — najmniejsza powierzchnia ataku; stosowany domyślnie, dopóki funkcja jawnie nie wymaga łączności.
* **Integracja sieciowa / sprzętowa** — wymaga doprecyzowania transportu, autoryzacji i wyjątków w `SECURITY.md` oraz weryfikacji testem na konkretnym `HEAD SHA` przed obsługą realnych danych.

## Konsekwencje

* **Pozytywne:** jeden czytelny punkt odniesienia dla agentów bez mnożenia pustych plików `threat-model.md` czy `data-flow.md`.
* **Ograniczenia:** każda nowa integracja sieciowa lub sprzętowa wymaga aktualizacji `SECURITY.md` oraz dołączenia dowodu weryfikacji w `PR`.
