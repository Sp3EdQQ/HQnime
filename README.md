# HQnime

<a href="README.md"><img src="zrzuty/jezyk/pl-wybrany.svg" alt="Polski (wybrany)" height="34"></a> <a href="README.en.md"><img src="zrzuty/jezyk/en.svg" alt="English" height="34"></a>

![Kadry z anime Haikyuu!! i Bleach: po lewej stronie żółtej linii obraz z przeglądarki, po prawej z programem. Obok okno programu z trybem Anime](zrzuty/okno.png)

Tak film wygląda na monitorze 2560×1440 (2K) w trybie **Anime**. Po lewej widać obraz rozciągnięty jak w przeglądarce, po prawej ten sam obraz z programem. Duży kadr to film 720p (HD) o proporcjach 16:9, a mniejszy 1080p (FHD) o proporcjach 4:3, jak w starszych anime. To fragmenty ekranu, a nie całe kadry.

Kadry pochodzą z anime „Haikyuu!!” i „Bleach” i należą do ich właścicieli. Służą tylko do pokazania działania programu.

## Spis treści

- [Co robi ten program](#co-robi-ten-program)
- [Jak zainstalować](#jak-zainstalować)
- [Jak używać](#jak-używać)
- [Pomoc](#pomoc)
- [Technologia](#technologia)

## Co robi ten program

Oglądasz anime na dużym monitorze i obraz jest miękki, jakby lekko nieostry? Ten program wyostrza film na żywo, kiedy go oglądasz.

Włączasz odcinek na pełnym ekranie w przeglądarce albo odtwarzaczu, na przykład w Chrome, Firefoksie lub VLC. Program sam zauważa film, odtwarza wyraźne linie i dopasowuje obraz do monitora. Na Windows umie też powiększyć pojedyncze zdjęcie 2 lub 4 razy.

Przeglądarka tylko rozciąga film na cały ekran i przez to go rozmywa. Ten program najpierw cofa to rozmycie, a dopiero potem powiększa obraz. Uczył się na anime, więc najlepiej radzi sobie z rysunkami.

## Jak zainstalować

1. Pobierz **HQnime.exe** z [najnowszego wydania](https://github.com/Sp3EdQQ/HQnime/releases/latest).
2. Przenieś plik do osobnego folderu, na przykład `Dokumenty\HQnime`. Program trzyma w nim swoje ustawienia.
3. Uruchom go. Jeśli Windows pokaże ostrzeżenie, kliknij **Więcej informacji**, a potem **Uruchom mimo to**. Pojawia się, bo program nie ma płatnego podpisu.

Potrzebny jest Windows 10 lub 11 (64-bitowy) i karta graficzna z obsługą DirectX 11. Niczego więcej nie trzeba instalować.

Jest też wersja na Maca z procesorem Apple i systemem macOS 14 lub nowszym. Trzeba ją na razie zbudować samemu, a [instrukcja dla macOS](macos/CZYTAJ.md) prowadzi krok po kroku.

## Jak używać

1. Uruchom program i poczekaj, aż pokaże **Czekam na film**. Za pierwszym razem przygotowuje się kilka sekund.
2. Włącz film na pełnym ekranie. Obraz poprawi się sam.
3. Naciśnij **Ctrl + Shift + F11**, żeby porównać: po lewej oryginał, po prawej wynik. Ten sam skrót kończy porównanie.
4. Jeśli linie są za mocne, wybierz w polu **Rodzaj obrazu** opcję **Anime, łagodnie**. Do starych odcinków z ziarnem jest **Stare anime z szumem**.

**Ctrl + Shift + F10** wyłącza i włącza poprawianie. Po zamknięciu okna program zostaje przy zegarze i czeka na następny film. Na Macu znajdziesz go na pasku menu, a skróty są te same.

Na Windows zdjęcie powiększysz przyciskiem **Powiększ zdjęcie…**. Upuść plik w oknie, wybierz **2×** lub **4×**, przesuń żółtą linię, żeby zobaczyć różnicę, i kliknij **Zapisz…**. Oryginalny plik zostaje bez zmian, jeśli zapiszesz wynik pod inną nazwą.

## Pomoc

- **Film się zacina:** wybierz **Szybka** w opcji **Dokładność sieci neuronowej**.
- **Nic się nie zmienia:** sprawdź, czy film jest na pełnym ekranie, i naciśnij **Ctrl + Shift + F10**. Tak włączysz program także w odtwarzaczu, którego sam nie rozpoznaje.
- **Program pisze, że film jest chroniony:** niektóre serwisy, na przykład Netflix, mogą blokować dostęp do obrazu. Oglądasz wtedy oryginał.
- **Obraz został na drugim monitorze:** wyjdź z pełnego ekranu i włącz go ponownie na właściwym monitorze.
- **Coś nie działa:** [opisz problem](https://github.com/Sp3EdQQ/HQnime/issues) i dołącz plik `dziennik.txt` z folderu programu. Na Macu leży on w `~/Library/Application Support/HQnime`.
- **Aktualizacja:** kliknij ikonę przy zegarze prawym przyciskiem myszy, wybierz **Zakończ HQnime** i podmień plik exe. Ustawienia zostają.
- **Usuwanie:** odznacz **Uruchamiaj razem z Windowsem**, wybierz **Zakończ HQnime** i usuń folder programu.

## Technologia

Wersja na Windows jest napisana w C# na .NET 10, z oknem w WPF. Obraz z okna filmu pobiera przez Windows.Graphics.Capture, a liczy go karta graficzna przez Direct3D 11. Wersja na Maca jest napisana w Swifcie i używa ScreenCaptureKit oraz Metal. Linie odtwarzają sieci neuronowe [Anime4K](https://github.com/bloc97/Anime4K) (© 2019–2021 bloc97, [licencja MIT](HQnime/Shaders/LICENSE-Anime4K.txt)). Obie wersje korzystają z tych samych plików sieci i nie łączą się z internetem.

### Najpierw cofa rozmycie, potem powiększa

Zwykłe wyostrzanie działa na tym, co już widać na ekranie. Film 480p jest tam rozciągnięty do rozmiaru monitora, więc wyostrza się także rozmycie dodane przez przeglądarkę.

Ten program sprawdza, z jakiej rozdzielczości i jakim filtrem rozciągnięto film. Dla każdej typowej wysokości odwraca skalowanie i powtarza je. Przy właściwej wysokości błąd spada prawie do zera. Potem odtwarza mały obraz i dopiero jego podaje sieci neuronowej.

| | Zwykłe wyostrzanie | HQnime |
|---|---|---|
| Na czym pracuje | na obrazie już rozciągniętym | na odtworzonych pikselach filmu |
| Rozmycie z przeglądarki | podkreśla | cofa |
| Linie | zwiększa kontrast | odtwarza siecią neuronową |

Rozdzielczość zmienia dopiero po dwóch zgodnych wynikach z rzędu, więc jedna nietypowa scena niczego nie przełącza.

### Film i zdjęcie traktuje inaczej

- **Film** jest zwykle miękki, więc najpierw działa sieć, która odtwarza linie, a po niej sieć, która powiększa.
- **Wyraźne zdjęcie** po takiej kolejności wygląda na przerysowane, dlatego przechodzi tylko przez sieć powiększającą.
- **Duże zdjęcie** jest dzielone na kawałki z zakładką. Mieści się wtedy w pamięci karty, a łączeń nie widać.

Poprawiony film pojawia się na nakładce, która przepuszcza kliknięcia. Odtwarzacz działa pod nią tak jak zawsze.

### Budowanie ze źródeł

**Windows:** potrzebny jest [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). W folderze `HQnime`:

```powershell
dotnet publish -c Release --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o ../HQnime-gotowy
```

Gotowy plik `HQnime.exe` (około 70 MB) pojawi się w `HQnime-gotowy`.

**macOS:** potrzebne są narzędzia Xcode (`xcode-select --install`). W głównym folderze projektu:

```bash
./macos/build.sh
```

Gotowy program `HQnime.app` pojawi się w `macos/build`.
