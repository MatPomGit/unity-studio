# Procedura pracy agenta — `MatPomGit/unity-studio`

**Zakres:** wykonanie zadań w repozytorium `MatPomGit/unity-studio` z zachowaniem [nadrzędnego kontraktu](../AGENTS.md). Dokument nie nadaje uprawnień do kont, serwerów, publikacji ani GitHub Actions.

## A. Rozpoznanie i przygotowanie (Definition of Ready, DoR)

1. Ustal gałąź bazową (`main`), jej `SHA`, bieżący `HEAD SHA` oraz stan lokalnego `git status`. Sprawdź otwarte `Issues`, `PR` (w tym drafty), aktywne lease (jeśli używa ich kontroler) i statusy CI.
2. Wyszukaj istniejące `Issue` oraz gałąź dla danego rezultatu; nie duplikuj zgłoszeń ani nie przejmuj cudzych rezerwacji.
3. Przeczytaj `AGENTS.md`, `README.md`, `ARCHITECTURE.md` (jeśli istnieje), istotne ADR w `docs/` oraz `SECURITY.md`. Zweryfikuj realnie dostępne narzędzia, licencję Unity i runner — brak dostępu traktuj jako `UNAVAILABLE`, nie zakładaj obecności SDK, GPU ani hostów.
4. W `Issue` lub `PR` zanotuj: cel, artefakt wyjściowy, bazowy `SHA`, zakres plików/modułów `.asmdef`, poziom ryzyka (`R0–R3`), wymagane zgody, plan weryfikacji i rollback.

## B. Implementacja

* Wprowadzaj najmniejszą, odwracalną zmianę zgodną z **SOLID, KISS, DRY, YAGNI i SSOT**. Czystą logikę oddzielaj od `MonoBehaviour` i utrzymuj jednokierunkowe zależności między `.asmdef`.
* Nie uciszaj asercji ani walidatorów. Zmianę publicznego interfejsu lub zależności w `Packages/manifest.json` uzasadnij i podeprzyj testem.
* Obce `PR`, forki i niezweryfikowane paczki uruchamiaj wyłącznie w izolowanym kontenerze lub jednorazowej maszynie wirtualnej (`git worktree` nie jest sandboxem).
* Aktualizuj `Issue`/`PR` po istotnym kroku; po przerwie lub niejednoznacznym wyniku ponownie odczytaj stan repozytorium przed powtórzeniem nieidempotentnych operacji.

## C. Weryfikacja i niezależny przegląd

* Dobór kontroli wynika z klasy ryzyka w `AGENTS.md`. Lokalnie używaj `studio.ps1` (akcja `EditTests`); spójność `.meta` i PlayMode sprawdzaj w odpowiednich kontrolach CI, a w CI weryfikuj `.github/workflows/ci.yml`. Testy statyczne ani `EditMode` nie dowodzą działania na fizycznym urządzeniu.
* Dla każdej kontroli zapisz: polecenie, środowisko, pełny `HEAD SHA`, identyfikator uruchomienia, wynik oraz jeden ze stanów (`PASS`, `FAIL`, `SKIPPED`, `UNAVAILABLE`, `NOT_RUN`, `NOT_APPLICABLE`). Po zmianie `HEAD SHA` powtórz dotknięte testy i recenzję.
* **Niezależny przegląd:** autor implementacji nie zatwierdza własnego `PR` jako niezależnego. Jeśli recenzję wykonuje inna sesja agenta na tym samym koncie, jawnie to oznacz. `COMMENTED` z `ACCEPT` nie zastępuje wymaganego `APPROVED` ani reguł ochrony gałęzi.

## D. Integracja, wydanie i sprzątanie

1. Przed scaleniem zaktualizuj `main`, sprawdź `checks`, komentarze, status review i finalny `diff`. Nie używaj obejść administracyjnych ani limitu WIP poza zgodą właściciela.
2. Scalaj dopiero po spełnieniu bramek i uprawnień; przy braku narzędzia wykaż `UNAVAILABLE`.
3. Po scaleniu zweryfikuj `main`, wynik CI po merge oraz obecność zmian w kodzie.
4. Wydanie (Release) i operacje na infrastrukturze wymagają osobnej zgody, przeglądu licencji, planu wycofania i dowodu runtime.
5. Zrekoncyliuj własne lease, procesy i katalogi robocze; usuwaj wyłącznie własne, zbędne gałęzie/`worktree` bez niezapisanych prac.

## E. Zakończenie (DoD), blokady i handoff

**Definition of Done (DoD):** kryteria potwierdzone dowodami, spójny kod i dokumentacja (`CHANGELOG.md` w sekcji `Unreleased`, jeśli dotyczy), wymagany przegląd, scalenie oraz ewentualny dowód runtime/urządzenia. Etapy niewymagane oznacz `NOT_APPLICABLE`, brakujące jako `NOT_RUN` lub `UNAVAILABLE`.

Raport końcowy w `Issue`/`PR`:

| Pole | Co zapisać |
| --- | --- |
| Zakres | `Issue`, `PR`, zmienione pliki/moduły, poziom `R0–R3` |
| Źródło | Base `SHA`, testowany `HEAD SHA`, wynikowy merge `SHA` |
| Dowody | Polecenia, środowisko, status i link do uruchomienia |
| Ocena | Stan recenzji, ustalenia blokujące, zgodność z ruleset |
| Efekt | Implementacja, merge, release, wdrożenie i test urządzenia osobno |
| Kontynuacja | Blokery, wymagana zgoda, kolejny bezpieczny krok |
| Sprzątanie | Zwolnione i pozostawione lease, gałęzie oraz `worktree` z powodem |

Przy blokadzie po stronie człowieka wpisz w **istniejącym** `Issue` status `WAITING_FOR_USER`, pełny `SHA`, konkretną blokadę, minimalną decyzję oraz sposób weryfikacji. Nie powtarzaj tych samych pytań; przejdź do innych dozwolonych zadań.
