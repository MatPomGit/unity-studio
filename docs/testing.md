# Testy

`python -m pip install -r requirements-ci.txt` w lokalnym venv, `python scripts/validate_repository.py --phase scaffold`, `python -m unittest discover -s tests -v`. Studio quality sprawdza statyczną strukturę, politykę, manifest i dokumentację. Odrębny CI [51492852111](https://github.com/MatPomGit/unity-studio/actions/runs/51492852111) wykonał 40/40 EditMode oraz 1/1 PlayMode w Unity 6000.7.1f1 na Linux/llvmpipe; to nie GPU ani odbiór Windows. `powershell -NoProfile -File .\studio.ps1 -Action Test` zapisuje dowód pierwszego przygotowania w `outputs/workspace-<id>.txt`. W drugiej instancji Editor porównuje tożsamość, SHA-256 i mtime manifestu, sceny i kolejek przed ponowieniem oraz po nim i weryfikacji. Sprawdza lockfile i EditMode. Odczyt logów nie zastępuje testu GPU. Odbiór GPU: otwórz GardenStudy, sprawdź cztery profile i domyślne Preview/Film/Photo wg ROADMAP. Sprawdź liczbę, format, wymiary, hashe; po przywróceniu bazowego stanu wybierz Draft jawnie. Docelowy Windows/Recorder/GPU: NOT_RUN.

`powershell -NoProfile -File .\studio.ps1 -Action EditTests` uruchamia testy EditMode Studio i sześciu bibliotek; wymaga raportu NUnit XML z co najmniej jednym zaliczonym testem w każdym zestawie, bez błędów i pominiętych testów. Bazowe API Editor: PASS w Linux; odbiór Windows: NOT_RUN.

PrepareModels: weryfikacja rzeczywistego importu prostego OBJ lub FBX oraz powtórzenie bez naruszenia źródła, ze sprawdzeniem intake.json i skali. Windows/GPU: NOT_RUN.

GenerateLandscape: odbiór obejmuje rzeczywiste utworzenie sceny z domyślnym presetem oraz własnym assetem, sprawdzenie rezultatów i braku nadpisania. Windows/GPU: NOT_RUN.

GenerateVfx: odbiór obejmuje czysty import, odtwarzanie efektów i zapis próbnych obrazów w URP z domyślną i własną konfiguracją. Windows/GPU: NOT_RUN.

PrepareCharacters: import rzeczywistego humanoidalnego modelu i klipu, kontrola stanu Avatar, katalogu i ponownego przygotowania. Windows/GPU: NOT_RUN.

GenerateMaterials: odbiór obejmuje czysty import, domyślną paletę i własny preset z teksturami, weryfikację materiałów oraz renderowanej sceny. Windows/GPU: NOT_RUN.

Na świeżym klonie inicjalizacja zapisuje nienazwaną scenę w lokalnym ignorowanym `Assets/GeneratedStudio/BootstrapContext*.unity`; nie nadpisuje istniejących scen. W trybie interaktywnym niezapisane zmiany wymagają zapisu przez autora. Weryfikacja MaterialStudy używa sceny podglądu. Jeśli nowa scena nie może zostać aktywowana, Bootstrap zapisuje i ponownie otwiera tymczasowy plik lokalny przed generowaniem; usuwa wyłącznie swój plik roboczy po zamknięciu.

Test zintegrowanego workspace: PrepareAll, powtórzenie bez nowego katalogu, Test (VerifyWorkspace i EditTests), RenderPreview, rzeczywiste 12 PNG i receipt, ponowienie kolejki oraz próbna kontrola uszkodzenia klatki. Film 4K osobno; test GPU i odbiór wizualny na Windows: NOT_RUN. Nie utożsamiać statycznego CI z kompilacją C#.

ImportVisuals: odbiór obejmuje lokalną paletę, rzeczywiste PNG/JPEG, pominięcie niepoprawnych plików, kontrolę mipmap/kompresji, oryginałów i nowego workspace. Windows/GPU: NOT_RUN.

Test czterech profili sprawdza realne zasoby URP postprocessingu, tryb renderera, HDR/LUT, MSAA, skalę oraz cienie. Nie jest testem wyglądu; po ConfigureProfiles porównaj Preview, Film i Photo na GPU.
