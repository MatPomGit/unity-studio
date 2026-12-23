## Powiązane zadanie i zakres

* **Issue:** `Closes #` / `Refs #` (usuń niewłaściwe)
* **HEAD SHA (testowany):** `<pełny lub 7-znakowy SHA>`
* **Opis zmiany:** krótko opisz, co i dlaczego zostało zmienione.

## Wyniki weryfikacji

Dozwolone statusy: `PASS`, `FAIL`, `SKIPPED`, `UNAVAILABLE`, `NOT_RUN`, `NOT_APPLICABLE`.

| Kontrola | Polecenie / środowisko | Status | Uwagi |
| --- | --- | --- | --- |
| Testy EditMode | `tools/studio.ps1` (Unity batchmode) | `NOT_RUN` | |
| Testy PlayMode | `tools/studio.ps1` (Unity batchmode) | `NOT_RUN` | |
| Spójność plików `.meta` | kontrola lokalna lub CI | `NOT_RUN` | brak osieroconych lub brakujących par |
| GitHub Actions (`ci.yml`) | runner CI | `NOT_RUN` | |

## Lista kontrolna Unity i architektury

- [ ] **Spójność `.meta`:** nie usunięto ani nie zmieniono plików `.meta` ręcznie bez odpowiadającego zasobu; nowe pliki w `Assets/Studio/` mają poprawne pary `.meta`.
- [ ] **Granice `.asmdef`:** zachowano jednokierunkowe zależności (`Runtime`, `Editor`, `Tests/EditMode`, `Tests/PlayMode`).
- [ ] **Higiena repozytorium:** brak artefaktów `Library/`, `Temp/`, `Logs/`, `Build/` oraz duplikatów stanu (`TODO.md`, `ROADMAP.md`, itp.).
- [ ] **Zero-spend i prywatność:** brak płatnych pakietów, sekretów i danych wrażliwych; ewentualne zmiany w `Packages/manifest.json` zostały uzasadnione.
- [ ] **Dokumentacja:** zaktualizowano `CHANGELOG.md` (`Unreleased`) lub `README.md`, jeśli zmiana ma wpływ na użytkownika.

## Uwagi dla recenzenta

<!-- Wpisz ryzyka, ograniczenia testowe (np. brak walidacji na fizycznym urządzeniu) lub warunek wznowienia w przypadku draftu. -->
