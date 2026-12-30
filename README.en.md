# HQnime

<a href="README.md"><img src="zrzuty/jezyk/pl.svg" alt="Polski" height="34"></a> <a href="README.en.md"><img src="zrzuty/jezyk/en-wybrany.svg" alt="English (selected)" height="34"></a>

![Frames from the anime Haikyuu!! and Bleach: the browser picture to the left of the yellow line, the app to the right. Next to them, the app window with the Anime mode](zrzuty/okno.png)

This is how video looks on a 2560×1440 (2K) monitor in the **Anime** mode. The left side is stretched the way a browser does it, the right side is the same picture with the app. The large frame is a 720p (HD) video in 16:9, and the smaller one is 1080p (FHD) in 4:3, as in older anime. These are parts of the screen, not whole frames.

The frames come from the anime "Haikyuu!!" and "Bleach" and belong to their owners. They are here only to show how the app works.

## Contents

- [What it does](#what-it-does)
- [How to install](#how-to-install)
- [How to use](#how-to-use)
- [Help](#help)
- [Technology](#technology)

## What it does

Do you watch anime on a large monitor and find the picture soft, as if slightly out of focus? This app sharpens the video live, while you watch.

Play an episode full screen in a browser or a player, such as Chrome, Firefox or VLC. The app notices the video by itself, restores crisp lines and fits the picture to your monitor. On Windows it can also enlarge a single photo 2 or 4 times.

A browser only stretches the video to fill the screen, which blurs it. This app undoes that blur first and only then enlarges the picture. It learned from anime, so drawings come out best.

The app itself is in Polish, so the steps below give each button's Polish name with a translation.

## How to install

1. Download **HQnime.exe** from the [latest release](https://github.com/Sp3EdQQ/HQnime/releases/latest).
2. Move the file to a folder of its own, such as `Documents\HQnime`. The app keeps its settings there.
3. Run it. If Windows shows a warning, click **More info**, then **Run anyway**. It appears because the app has no paid signature.

You need Windows 10 or 11 (64-bit) and a graphics card that supports DirectX 11. There is nothing else to install.

There is also a version for Macs with an Apple processor and macOS 14 or newer. For now you have to build it yourself, and the [macOS guide](macos/CZYTAJ.md) (in Polish) takes you through it.

## How to use

1. Start the app and wait until it says **Czekam na film** (Waiting for a video). The first time, it needs a few seconds to get ready.
2. Play a video full screen. The picture improves by itself.
3. Press **Ctrl + Shift + F11** to compare: the original is on the left, the result on the right. The same shortcut ends the comparison.
4. If the lines look too strong, choose **Anime, łagodnie** (Anime, gentle) under **Rodzaj obrazu** (Picture type). For old, grainy episodes there is **Stare anime z szumem** (Old anime with noise).

**Ctrl + Shift + F10** turns the effect off and on. When you close the window, the app stays next to the clock and waits for the next video. On a Mac it is in the menu bar, and the shortcuts are the same.

To enlarge a photo on Windows, click **Powiększ zdjęcie…** (Enlarge a photo). Drop a file into the window, choose **2×** or **4×**, drag the yellow line to see the difference and click **Zapisz…** (Save). Your original file stays untouched as long as you save the result under a different name.

## Help

- **The video stutters:** choose **Szybka** (Fast) under **Dokładność sieci neuronowej** (Neural network accuracy).
- **Nothing changes:** check that the video is full screen, then press **Ctrl + Shift + F10**. This also turns the app on in a player it doesn't recognize.
- **The app says the video is protected:** some services, such as Netflix, may block access to the picture. You then see the original.
- **The picture stayed on the other monitor:** leave full screen and turn it on again on the right monitor.
- **Something doesn't work:** [describe the problem](https://github.com/Sp3EdQQ/HQnime/issues) and attach `dziennik.txt` from the app's folder. On a Mac it is in `~/Library/Application Support/HQnime`.
- **Updating:** right-click the icon next to the clock, choose **Zakończ HQnime** (Quit) and replace the exe. Your settings stay.
- **Removing:** untick **Uruchamiaj razem z Windowsem** (Start with Windows), choose **Zakończ HQnime** (Quit) and delete the app's folder.

## Technology

The Windows version is written in C# on .NET 10, with a WPF window. It reads the video window through Windows.Graphics.Capture and processes it on the graphics card with Direct3D 11. The Mac version is written in Swift and uses ScreenCaptureKit and Metal. The lines are restored by the [Anime4K](https://github.com/bloc97/Anime4K) neural networks (© 2019–2021 bloc97, [MIT license](HQnime/Shaders/LICENSE-Anime4K.txt)). Both versions use the same network files and never connect to the internet.

### It undoes the blur first, then enlarges

Ordinary sharpening works on what is already on the screen. A 480p video has been stretched to the size of the monitor by then, so the blur added by the browser gets sharpened too.

This app works out which resolution the video was stretched from, and with which filter. For each common height it reverses the scaling and repeats it. At the right height the error drops almost to zero. It then recreates the small picture and gives that to the neural network.

| | Ordinary sharpening | HQnime |
|---|---|---|
| What it works on | the picture already stretched | the recreated pixels of the video |
| Blur from the browser | emphasizes it | undoes it |
| Lines | raises contrast | restores them with a neural network |

It changes the resolution only after two matching results in a row, so one unusual scene doesn't switch anything.

### It treats videos and photos differently

- **A video** is usually soft, so a network that restores lines runs first, followed by one that enlarges.
- **A sharp photo** looks overdrawn after that order, so it goes only through the enlarging network.
- **A large photo** is split into overlapping tiles. It then fits in the card's memory, and no seams are visible.

The improved video appears on an overlay that lets clicks through. The player underneath works as always.

### Building from source

**Windows:** you need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). In the `HQnime` folder:

```powershell
dotnet publish -c Release --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o ../HQnime-gotowy
```

The finished `HQnime.exe` (about 70 MB) appears in `HQnime-gotowy`.

**macOS:** you need the Xcode tools (`xcode-select --install`). In the project's main folder:

```bash
./macos/build.sh
```

The finished `HQnime.app` appears in `macos/build`.
