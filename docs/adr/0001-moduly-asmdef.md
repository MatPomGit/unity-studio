# ADR 0001: Podział modułów `Assets/Studio` za pomocą plików `.asmdef`

* **Status:** Zaakceptowano
* **Data:** 2026-12-24
* **Zakres:** `Assets/Studio/` w repozytorium `MatPomGit/unity-studio`

## Kontekst

Domyślnie Unity umieszcza cały kod projektu we wspólnych zestawach (`Assembly-CSharp` i `Assembly-CSharp-Editor`). Przy rozwoju z udziałem agentów oraz rozbudowie testów automatycznych prowadzi to do trzech problemów:

* wydłużonego czasu rekompilacji po każdej zmianie w pojedynczym skrypcie,
* łatwego mieszania logiki domenowej z narzędziami edytora (`UnityEditor`), co blokuje budowanie wersji docelowej,
* braku twardych granic modułowych, które pozwalałyby kompilatorowi natychmiast wykryć błędną zależność (zgodnie z zasadą SOLID).

## Decyzja

Kod źródłowy w `Assets/Studio/` zostaje podzielony na cztery oddzielne zestawy zdefiniowane plikami Assembly Definition (`.asmdef`) o jednokierunkowym grafie zależności:

1. **`Runtime` (`UnityStudio.Runtime.asmdef`)** — kod produkcyjny aplikacji. Nie ma odwołań do pozostałych modułów `UnityStudio.*` ani do `UnityEditor`.
2. **`Editor` (`UnityStudio.Editor.asmdef`)** — narzędzia i okna edytora Unity (`includePlatforms: ["Editor"]`). Zależy wyłącznie od `Runtime`.
3. **`Tests/EditMode` (`UnityStudio.Tests.EditMode.asmdef`)** — szybkie testy jednostkowe logiki uruchamiane w trybie edytora. Zależy od `Runtime`, `Editor` oraz NUnit/TestRunner.
4. **`Tests/PlayMode` (`UnityStudio.Tests.PlayMode.asmdef`)** — testy integracyjne scen i cyklu życia Unity. Zależy od `Runtime` oraz NUnit/TestRunner, bez dostępu do `Editor`, aby testy pozostały zgodne ze środowiskiem standalone.

Oba zestawy testowe są chronione dyrektywą `UNITY_INCLUDE_TESTS`, dzięki czemu nie trafiają do finalnego buildu aplikacji.

## Uzasadnienie i zgodność z zasadami

* **SOLID i KISS:** kompilator wymusza granice odpowiedzialności bez dodatkowych skryptów walidujących ani warstw abstrakcji.
* **DRY:** czysta logika domenowa oddzielona od `MonoBehaviour` w `Runtime` jest testowana bezpośrednio w `EditMode`, bez powielania konfiguracji scen.
* **YAGNI:** nie wprowadzono dodatkowego podziału na dziesiątki małych paczek. Nowy plik `.asmdef` można wydzielić dopiero wtedy, gdy realnie pojawi się niezależny podsystem.

## Konsekwencje

* **Pozytywne:** szybsze i bardziej przewidywalne przebiegi kompilacji, natychmiastowa ochrona przed użyciem `UnityEditor` w kodzie produkcyjnym oraz jasna mapa modułów dla agentów.
* **Ograniczenia:** każdy nowy zestaw wymaga wygenerowania i śledzenia pliku `.asmdef.meta` oraz jawnego dopisania referencji, jeśli jeden moduł ma korzystać z drugiego.
* **Odrzucona alternatywa:** pozostanie przy domyślnym `Assembly-CSharp` (brak izolacji modułów i trudniejsze utrzymanie testów `PlayMode`).
