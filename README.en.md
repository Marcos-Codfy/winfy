<div align="center">

<sub>[Português](README.md) · **English**</sub>

<img src="docs/imagens/logo.png" width="72" alt="Winfy icon" />

# Winfy

My free app for customizing Windows 11, which I built in C#.<br />
It changes the pointer, wallpaper, icons, colors and taskbar, with a preview before applying and a way back to the original.

![Windows 11](https://img.shields.io/badge/Windows%2011-0078D4)
![C#](https://img.shields.io/badge/C%23-5-512BD4)
![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?logo=dotnet&logoColor=white)
![WebView2](https://img.shields.io/badge/WebView2-0F7C8A)
![JavaScript](https://img.shields.io/badge/JavaScript-F7DF1E?logo=javascript&logoColor=black)
![Architecture: Clean Architecture + MVVM](https://img.shields.io/badge/architecture-Clean%20Architecture%20%2B%20MVVM-7B2CBF)
![App language: Portuguese](https://img.shields.io/badge/app%20language-Portuguese-3D1466)
[![License: MIT](https://img.shields.io/badge/license-MIT-FF6B00)](LICENSE)

**[Download for Windows 11](https://github.com/Marcos-Codfy/winfy/releases/latest/download/Winfy.zip)** · [See the releases](https://github.com/Marcos-Codfy/winfy/releases)

<img src="docs/imagens/inicio.webp" width="800" alt="Winfy home screen, in Portuguese: the theme and pointer in use and, below them, three saved combinations with puzzle cube wallpapers." />

</div>

## What Winfy has

- **Wallpaper and icons:** 3D or vector artwork, with folders, programs and file types in the same style. Each program keeps its own logo.
- **Taskbar in islands:** apps and tray are separate glass shapes, with several levels of transparency, on additional monitors too.
- **Glass tray:** Wi-Fi, Bluetooth, sound, brightness, calendar and notifications in its own panel, with volume and brightness notices in the same style.
- **Wheels:** circular menus to convert files and open tools such as screen capture and a color picker.
- **Colors:** accent color, light or dark mode, and colors for Terminal, PowerShell and CMD.
- **Pointer:** styles with a fixed color or animated RGB.
- **Back to the original:** the previous state is saved before the first change, and one button brings the previous look back.

<div align="center">
<img src="docs/imagens/recursos.webp" width="800" alt="Winfy previews, in Portuguese: desktop with the taskbar in islands, glass tray panel, conversion and tool wheels, folders in File Explorer and PowerShell colors." />

<sub>Previews from the app itself, with made-up data. The app is available in Portuguese only.</sub>
</div>

## Technologies

| Part | What it uses |
|---|---|
| Program | C# 5 and .NET Framework 4.8, with the compiler that ships with Windows |
| Interface | HTML, CSS and JavaScript, displayed by WebView2, the browser embedded in Windows |
| Taskbar, tray and wheels | Custom windows drawn with the Windows API (Win32), without changing system files |
| Wallpapers and icons | three.js for the 3D images, generated during development, and SVG |
| File conversion | FFmpeg for video, audio and images, installed separately |

## How to use

Requirement: 64-bit Windows 11. It already includes .NET Framework 4.8 and WebView2.

1. [Download `Winfy.zip`](https://github.com/Marcos-Codfy/winfy/releases/latest/download/Winfy.zip) and extract it to a permanent folder, such as `Documents\Winfy`. Winfy starts with Windows from that folder, so avoid moving it.
2. Open `Winfy.exe`. The program has no paid digital signature, so Windows may show "Windows protected your PC". To continue, click **More info** and then **Run anyway**.
3. Accept the administrator prompt, used to change the default folder icon and the shortcuts shared by all users. If you decline, everything else still works.
4. Choose a section in the menu, check the preview and click **Aplicar no Windows** (Apply to Windows).

To convert video, audio and images with the wheel, install [FFmpeg](https://ffmpeg.org):

```powershell
winget install Gyan.FFmpeg.Essentials
```

The [user guide](docs/USO.md), in Portuguese, explains each feature and the known limits.

**To uninstall:** on the **Início** (Home) screen, click **Voltar ao original** (Back to the original) on both the Windows and the pointer cards. Then delete the Winfy folder and the `.winfy` folder inside your user folder. Don't delete `.winfy` while the theme is in use: it holds the copy of what you had before.

### What changes on the computer

- The changes are only visual. No Windows or program file is modified.
- With the taskbar options turned on, two lightweight processes stay open: one draws the taskbar and the other brings the Windows taskbar back if the first one fails.
- Winfy collects no data, and conversions happen on your own computer.
- I tested it on a single computer, with two monitors and Windows 11 build 26300. The taskbar relies on internal parts of Windows that may change between versions. If something doesn't work on yours, [open an issue](https://github.com/Marcos-Codfy/winfy/issues) with your Windows version.

## How to build

In PowerShell:

```powershell
git clone https://github.com/Marcos-Codfy/winfy.git
cd winfy
powershell -ExecutionPolicy Bypass -File compilar.ps1
```

This creates `Winfy.exe`. If it is in use, build it under another name: `compilar.ps1 -saida "$PWD\Winfy_novo.exe"`.

To change the interface, install [Node.js](https://nodejs.org) and Git Bash, and bundle the files in `web/` into `ui/app.js`:

```powershell
npm install
npm run build
```

## Architecture

I used Clean Architecture: the rules sit at the center and know nothing about Windows, and the parts that talk to the system stay on the outside, behind interfaces. The code is divided by subject, and each subject has the same layers. Dependencies are passed through the constructor, which makes it possible to test the rules with a simulated Windows. The web interface uses MVVM, with data, state and screen in separate files.

```
src/
  Theme/ Taskbar/ Tray/ Notice/ Wheel/ Pointer/ ...   one subject per folder
    Domain/          rules and calculations, with no access to Windows or the disk
    Application/     use cases and the interfaces they need
    Infrastructure/  registry, shortcuts, audio, network and files
    Presentation/    windows and on-screen drawing
  Program.cs, *Module.cs, *Host.cs   object creation
web/          interface: model, viewmodel, view and artwork in art
ui/           final page opened by the program
tests/        automated tests
docs/         user guide, images and component catalog
prototipos/   pages used to choose the look of the tray and the wheels
```

- **Viewing the components:** open `docs/design-system.html` in a browser.
- **Contributing:** fork the repository, keep the division into layers, include a test and open a pull request. Code names are in English; comments and screen texts are in Portuguese.

## Tests

```powershell
powershell -ExecutionPolicy Bypass -File tests/core/testar.ps1
powershell -ExecutionPolicy Bypass -File tests/tray/testar.ps1
powershell -ExecutionPolicy Bypass -File tests/wheel/testar.ps1
npm test
```

The tests cover applying and undoing the theme, the tray, the volume, the wheels and the interface, with simulated devices and without changing how Windows looks. One of them reads the code and fails if a layer depends on another in the wrong direction. The first one creates a test key in the registry and deletes it at the end; the last one opens the interface in Edge without a window.

## How it was made

The ideas, the visual choices and the validation are mine. I used AI as a programming assistant.

I used the [Manrope](https://github.com/googlefonts/manrope), [JetBrains Mono](https://github.com/JetBrains/JetBrainsMono) and [Sora](https://github.com/sora-xor/sora-font) fonts, under the OFL license, [three.js](https://threejs.org), under the MIT license, and Microsoft's WebView2 SDK. The details are in [third-party licenses](LICENCAS-DE-TERCEIROS.md). Winfy's code is under the [MIT](LICENSE) license. Windows is a trademark of Microsoft; this project is not affiliated with it.

## Contact

I'm **Marcos Vinicius Muniz Arruda**, a Software Engineering student in Palmas, Tocantins, Brazil.

[GitHub](https://github.com/Marcos-Codfy) · [LinkedIn](https://www.linkedin.com/in/marcos-vinicius-muniz-arruda) · [vinicius.codfy@gmail.com](mailto:vinicius.codfy@gmail.com)
