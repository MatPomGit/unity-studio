# Instalacja

Unity Hub, Editor 6000.7.1f1, Git for Windows, Python (py.exe), aktywna licencja Unity oraz zgodny sterownik GPU. Zobacz [README](../README.md) i [runbook](runbook.md). `studio.ps1` automatyzuje lokalny import i weryfikuje kod wyjścia; nie pobiera ani nie kupuje licencji/SDK bez decyzji użytkownika. Niestandardowa instalacja: `-UnityEditorPath C:\...\Unity.exe`. Pierwszy import wymaga dostępu do oficjalnych pakietów Unity i GitHub. Zapisany przez Editor `Packages/packages-lock.json` jest już w repozytorium; sprawdź po czystym imporcie, zatwierdź przez PR tylko uzasadnioną różnicę.

Po pierwszym rzeczywistym imporcie zatwierdź przez PR plik lock, metadane `.meta` oraz potrzebne wygenerowane zasoby i ustawienia projektu. Nie zapisuj cache ani gotowych nagrań.
