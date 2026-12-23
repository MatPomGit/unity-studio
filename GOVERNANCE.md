# Zarządzanie projektem — `MatPomGit/unity-studio`

Dokument określa podział odpowiedzialności, tryb podejmowania decyzji oraz rozstrzyganie sporów w repozytorium `MatPomGit/unity-studio`. Szczegółowe bramki wykonawcze zawiera [AGENTS.md](AGENTS.md), a procedurę pracy [.github/AGENT_WORKFLOW.md](.github/AGENT_WORKFLOW.md).

## Role i decyzje

* **Właściciel repozytorium** odpowiada za uprawnienia, licencję (`Apache-2.0`), politykę kosztów, decyzję o wydaniu, publikację oraz wyjątki od reguł.
* **Autorzy zmian (w tym agenty)** odpowiadają za minimalną, odwracalną implementację, regresję, spójność `.meta` i rzetelne raportowanie dowodów.
* **Recenzenci** oceniają finalny `diff`, ryzyka i dowody; nie mogą samodzielnie nadawać sobie uprawnień ani zastępować wymaganej reguły GitHuba. Wzmianka w `CITATION.cff` ani udział w kodzie nie tworzy prawa administracyjnego.

Zwykłe zmiany przechodzą przez `Issue`, gałąź roboczą, `PR` oraz kontrole wskazane w `AGENTS.md`. Zmiany publicznego API, zależności w `Packages/manifest.json`, bezpieczeństwa oraz wydania wymagają dodatkowych bramek z `AGENTS.md` i [SECURITY.md](SECURITY.md). Zasada najmniejszych uprawnień obowiązuje wszystkie tożsamości i automatyzacje.

## Zmiany architektury i decyzje

* Istotne decyzje architektoniczne i bezpieczeństwa utrwalaj w katalogu `docs/adr/` (kontekst, alternatywy, konsekwencje, status), bez duplikowania ich treści w innych dokumentach.
* Zmiana przyjętej decyzji wymaga nowego ADR z jawnym odwołaniem do poprzedniego.
* Konflikty projektowe rozstrzygaj w aktualnym `PR`; rekomendacja modelu ani automatyczny komentarz nie stanowią zgody.

## Wydania i spory

* Scalenie `PR` nie jest wydaniem, wdrożeniem ani walidacją na fizycznym urządzeniu. Zakres publikacji oraz jej skutki zatwierdza właściciel.
* Spory i kwestie organizacyjne zgłaszaj w publicznych `Issues` bez danych wrażliwych.
* Podatności i zgłoszenia bezpieczeństwa kieruj prywatnie zgodnie z [SECURITY.md](SECURITY.md).
* Nie zakładaj istnienia moderatorów, zewnętrznych kanałów komunikacji ani automatyzacji, których repozytorium nie skonfigurowało.
