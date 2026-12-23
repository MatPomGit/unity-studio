# Polityka GitHub Actions — `MatPomGit/unity-studio`

Dokument określa zasady uruchamiania CI, ochrony gałęzi `main` oraz obsługi niezaufanych `PR` w repozytorium `MatPomGit/unity-studio`. Wersjonowanym źródłem prawdy dla samych kontroli jest `.github/workflows/ci.yml`.

## 1. Runnery i zasada zero-spend

* W publicznym repozytorium dopuszcza się **GitHub-hosted runners** (np. `ubuntu-latest`) dla krótkich przebiegów `pull_request` i `push` w ramach darmowych limitów.
* Przed dodaniem lub zmianą workflow zweryfikuj limity, koszty, uprawnienia oraz izolację. Żaden dodatkowy koszt nie jest dopuszczalny bez jawnej zgody właściciela.
* Publikacja pakietów, wdrożenia oraz publikacja GitHub Pages pozostają osobnymi, jawnie zatwierdzonymi operacjami.
* Status `PASS` przysługuje wyłącznie po faktycznym wykonaniu kontroli, nie po samym istnieniu pliku YAML.

## 2. Niezaufane `PR` i izolacja

* Dla `PR` z forków i źródeł niezweryfikowanych stosuj `permissions: contents: read` oraz nie przekazuj sekretów.
* Nie używaj `pull_request_target` do wykonywania kodu z forków.
* Nie uruchamiaj niezweryfikowanych zmian na stałych, zaufanych runnerach (w tym lokalnych stacjach roboczych).
* Testy sprzętowe oraz operacje uprzywilejowane wymagają osobnego, autoryzowanego trybu; bez takiego przebiegu oznaczaj je jako `NOT_RUN`.

## 3. Reguła ochrony gałęzi `main` (ruleset)

W ustawieniach GitHuba (**Settings → Rules → Rulesets**) dla gałęzi `main` utrzymuj:

* wymagany `pull request` przed scaleniem,
* co najmniej jedno zatwierdzenie od innej tożsamości niż autor zmiany,
* blokowanie usuwania gałęzi oraz historii non-fast-forward,
* wymagane status checks zgodne z aktualnymi nazwami w `.github/workflows/ci.yml` (np. `Spójność plików .meta` oraz testy `editmode` / `playmode` po potwierdzeniu ich dostępności na gałęzi),
* brak `bypass_mode=always` dla automatyzacji.

## 4. Weryfikacja administracyjna

* Sam plik workflow, zielony przebieg ani autorecenzja nie zastępują egzekwowania ochrony przez GitHub.
* Potwierdź regułę negatywnym testem: próba scalenia `PR` bez zaliczonego CI lub bez wymaganego zatwierdzenia musi zostać odrzucona.
* Jeśli plan konta lub uprawnienia uniemożliwiają konfigurację bramki, odnotuj `GATE_UNENFORCED / HOLD` w odpowiednim `Issue` (zamiast zamykać temat jako gotowy); zmiana ustawień repozytorium nie wynika z samego commita.
