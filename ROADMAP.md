# ROADMAP

**Plan studia | 2026-12-23.** Zadania zapisujemy w jednym PR na etap; kryterium oznaczamy `[x]` wyłącznie po potwierdzeniu go: ` | evidence: https://github.com/OWNER/REPO/pull/123`. Raport: `python scripts/roadmap_progress.py`. Rzeczywista kompilacja, profile, nagrania i przywracanie podglądu wymagają osobnego odbioru.

## M0 Koncepcja

- [ ] M0.1 Uzgodniono cel, odbiorców i zakres
- [ ] M0.2 Uzgodniono kryteria akceptacji MVP

## M1 Architektura

- [ ] M1.1 Walidacja struktury przechodzi
- [ ] M1.2 Wskazano istniejące interfejsy, właściciela kontraktu oraz piny zależności LIB, jeśli są używane

## M2 MVP

- [ ] M2.1 Działa minimalny przepływ użytkownika
- [ ] M2.2 Test dymny rzeczywistego MVP przechodzi

## M3 Implementacja

- [ ] M3.1 Zaimplementowano funkcje zakresu wydania
- [ ] M3.2 Testy jednostkowe i przypadki brzegowe przechodzą

## M4 Walidacja

- [ ] M4.1 Testy integracyjne i regresyjne na deklarowanych platformach przechodzą; testy GPU i statyczne mają osobne dowody
- [ ] M4.2 Zweryfikowano bezpieczeństwo, licencje i zależności

## M5 Użyteczność

- [ ] M5.1 Instalacja i przykład działają w czystym środowisku
- [ ] M5.2 Dokumentacja odpowiada rzeczywistemu API lub interfejsowi

## M6 Stabilizacja

- [ ] M6.1 Zweryfikowano kontrakt, SemVer i migracje
- [ ] M6.2 Bramki wydania oraz niezależny review zakończone

## M7 Wydanie stabilne

- [ ] M7.1 Autoryzowane stabilne wydanie z identyfikowalnym artefaktem jest dostępne
- [ ] M7.2 Odbiorca otwiera świeży klon, nagrywa film i zdjęcie bez ręcznej konfiguracji generatora

Odbiór 0.2.0: czysty import sześciu pakietów, wygenerowanie domyślnego workspace i sprawdzenie powtórzenia, preflight obu kolejek, EditMode oraz próbna sekwencja i zdjęcie. Weryfikacja jakości, rozdzielczości i czasu w rzeczywistym Unity 6.7 na Windows. Żadne z tych kryteriów nie jest potwierdzone przez statyczny CI.
