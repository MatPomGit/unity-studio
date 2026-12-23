# Praca w studio

1. `powershell -NoProfile -File .\studio.ps1 -Action Open`.
2. Otwórz scenę MaterialStudy, sprawdź profil Draft i kadr. Utwórz nową scenę lub zapisz kopię przykładu pod inną nazwą; nie modyfikuj animacji demonstracyjnej podczas nagrywania własnej Timeline.
3. Pracuj w Draft, potem LookDev. Dla krajobrazu włącz natywne LOD Group, Terrain i testuj cienie oraz clipping na docelowych ujęciach; nie zwiększaj zasięgu cieni do zasięgu kamery bez pomiaru GPU.
4. W oknie `Tools > Cinematic > Studio` wskaż gotową kolejkę `Assets/Studio/Settings/DemoQueue.asset` lub utwórz własną. Film: np. 3840 × 2160, 30 fps. Photo: pojedyncza klatka w wyższej rozdzielczości. Zapisuj lokalnie, preferuj sekwencje PNG/EXR i składaj film po nagraniu. Recorder wymaga aktywnej sceny/play mode. Nie nagrywaj w trybie `-nographics`.
5. Porównaj pliki z zakresem klatek, sprawdź obraz, ewentualne braki i czas. Przełącz z powrotem do Draft przed edycją. Materiały sceny pozostają wspólne.

`-Action Test` uruchamia import i weryfikację zasobów bez modyfikacji istniejących. Kiedy Unity nie startuje, otwórz log z `outputs/`, sprawdź wersję Editora, licencję i rozwiązywanie pakietów. Nie wyłączaj zabezpieczeń pakietów. Wszelkie dodatkowe integracje wymagają osobnego odbioru.

Film MP4: `studio.ps1 -Action Encode -ReceiptPath <ścieżka-do-receipt.json>` korzysta z lokalnego FFmpeg (PATH lub `-FFmpegPath`), sprawdza dowód integralności i nie nadpisuje plików. Jest to kodowanie bez dźwięku H.264; sekwencja PNG pozostaje materiałem źródłowym.
