# Testy

`python -m pip install -r requirements-ci.txt` w lokalnym venv, `python scripts/validate_repository.py --phase scaffold`, `python -m unittest discover -s tests -v`. CI sprawdza strukturę, politykę, manifest i dokumentację, nie kompiluje Unity i nie publikuje. `powershell -NoProfile -File .\studio.ps1 -Action Test` uruchamia dwukrotny import i weryfikację zasobów przy pomocy zainstalowanego Editora. Odbiór GPU: otwórz MaterialStudy, sprawdź cztery profile, nagraj 30 klatek i pojedyncze zdjęcie, sprawdź ich liczby/format/rozmiary, przywróć Draft. Realne testy Editor i Recorder: NOT_RUN do czasu dostępu do odpowiedniego środowiska.

`powershell -NoProfile -File .\studio.ps1 -Action EditTests` uruchamia testy EditMode sześciu bibliotek i wymaga rzeczywistego raportu NUnit XML z co najmniej jednym zaliczonym testem, bez błędów i pominiętych testów. Testy Windows i API Editor wciąż NOT_RUN.

PrepareModels: weryfikacja rzeczywistego importu prostego OBJ lub FBX oraz powtórzenie bez naruszenia źródła, ze sprawdzeniem intake.json i skali. NOT_RUN.

GenerateLandscape: odbiór obejmuje rzeczywiste utworzenie sceny z domyślnym presetem oraz własnym assetem, sprawdzenie rezultatów i braku nadpisania. NOT_RUN.

GenerateVfx: odbiór obejmuje czysty import, odtwarzanie efektów i zapis próbnych obrazów w URP z domyślną i własną konfiguracją. NOT_RUN.

PrepareCharacters: import rzeczywistego humanoidalnego modelu i klipu, kontrola stanu Avatar, katalogu i ponownego przygotowania. NOT_RUN.

GenerateMaterials: odbiór obejmuje czysty import, domyślną paletę i własny preset z teksturami, weryfikację materiałów oraz renderowanej sceny. NOT_RUN.

Test zintegrowanego workspace: PrepareAll, powtórzenie bez nowego katalogu, Test (VerifyWorkspace i EditTests), RenderPreview, rzeczywiste 12 PNG i receipt, ponowienie kolejki oraz próbna kontrola uszkodzenia klatki. Film 4K osobno; test GPU i odbiór wizualny nadal NOT_RUN. Nie utożsamiać statycznego CI z kompilacją C#.

ImportVisuals: odbiór obejmuje lokalną paletę, rzeczywiste PNG/JPEG, pominięcie niepoprawnych plików, kontrolę mipmap/kompresji, oryginałów i nowego workspace. NOT_RUN.
