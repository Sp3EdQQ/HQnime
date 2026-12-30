# Ostrzej

Wyostrza i powiększa filmy do rozdzielczości monitora na żywo, w każdej przeglądarce i odtwarzaczu. Powiększa też zdjęcia.

## Wymagania

Windows 10 lub 11 (64-bit) i karta graficzna z obsługą DirectX 11. Niczego nie trzeba instalować.
Na słabszej karcie wybierz „Szybka” w opcji „Dokładność sieci neuronowej”.

Program nie ma podpisu cyfrowego, więc przy pierwszym uruchomieniu Windows może pokazać ostrzeżenie SmartScreen.
Przycisk „Uruchom mimo to” pojawia się po kliknięciu „Więcej informacji”.

## Jak używać

1. Uruchom `Ostrzej.exe`. Za pierwszym razem przez kilka sekund przygotowuje sieć neuronową.
2. Włącz film na pełnym ekranie. Program sam go wykryje i rozpozna rozdzielczość.
3. Zamknięcie okna chowa program do zasobnika obok zegara. Kończysz go prawym przyciskiem na ikonie.

| Skrót | Działanie |
| --- | --- |
| Ctrl + Shift + F10 | Włącz lub wyłącz (działa też w programach spoza listy) |
| Ctrl + Shift + F11 | Porównaj: po lewej oryginał, po prawej wynik |
| Ctrl + Shift + F12 | Następny rodzaj obrazu |

## Zdjęcia

1. Kliknij „Powiększ zdjęcie…” w oknie programu albo przeciągnij plik na ikonę `Ostrzej.exe`.
2. Wybierz powiększenie 2× lub 4× i to, jakie jest zdjęcie. Wynik zmienia się od razu.
3. Przybliż kółkiem myszy i przesuń żółtą linię, żeby porównać. Potem zapisz jako PNG lub JPEG.

| Jakie jest zdjęcie | Kiedy wybrać |
| --- | --- |
| Wyraźne | Czyste rysunki, zrzuty ekranu i ostre zdjęcia |
| Z kompresją lub szumem | Zdjęcia z internetu i komunikatorów |
| Rozmyte | Miękkie kadry z anime |
| Bez sieci neuronowej | Gdy liście, włosy lub skóra wyglądają jak namalowane |

Sieć uczyła się na anime, więc najlepiej wychodzą rysunki. Prawdziwe zdjęcia wyglądają dobrze przy 2×, a przy 4× drobna faktura
może się rozmazać. Wynik zapisuje się jako nowy plik i nie są do niego przepisywane data i miejsce wykonania.

## Jak to działa

1. **Przechwycenie** okna z filmem (Windows.Graphics.Capture).
2. **Rozpoznanie źródła**: przeglądarka już rozciągnęła film do ekranu i go rozmyła. Program sprawdza, z jakiej
   rozdzielczości i jakim filtrem, a potem odwraca to działanie i odzyskuje oryginalne piksele.
3. **Sieć neuronowa** Anime4K na karcie graficznej odtwarza linie i powiększa obraz dwukrotnie.
4. **Dopasowanie** do monitora, lekkie wyostrzenie i wyświetlenie na nakładce, która przepuszcza kliknięcia.

## Ograniczenia

- Filmy chronione (DRM), na przykład Netflix, mogą oddawać czarny obraz. Program wtedy się chowa i zostaje oryginał.
- Rodzaj „Film i serial (NVIDIA RTX)” wymaga włączonej opcji RTX Video Super Resolution w NVIDIA App.

## Pliki obok programu

- `ustawienia.json`: ustawienia i lista programów (`Programs`), przy których Ostrzej włącza się sam.
- `dziennik.txt`: co program wykrył. Przydaje się, gdy coś nie działa.
- `cache`: przygotowana sieć. Można usunąć, odtworzy się sama.

Sieć neuronowa: Anime4K, © 2019–2021 bloc97, licencja MIT (`LICENSE-Anime4K.txt`).
