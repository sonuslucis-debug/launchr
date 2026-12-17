# Third-party notices

LaunchR's source code is released under the MIT License (see [LICENSE](LICENSE)). Its
application icon, rocket artwork, house style, "Yeah!" graphic and synthesised "pop" sound are
original project assets by Sonus Lucis.

## Montserrat (bundled typeface)

LaunchR embeds selected weights of the **Montserrat** typeface (Regular, Medium, SemiBold, Bold,
ExtraBold and Black) as WPF resources for its interface, and distributes the font files in the
source repository under `src/LaunchR.App/Assets/Fonts/`.

- **Copyright:** Copyright 2024 The Montserrat.Git Project Authors
  (<https://github.com/JulietaUla/Montserrat.git>), as stated in the bundled licence file.
- **Licence:** SIL Open Font License, Version 1.1 (<https://openfontlicense.org>).
- **Full licence text:** `src/LaunchR.App/Assets/Fonts/OFL.txt` (also included as
  `OFL-Montserrat.txt` in the release ZIP bundle).

The OFL permits use, bundling and redistribution of the font software provided the copyright
notice and licence accompany it; the font software may not be sold by itself.

## Build and test dependencies (not shipped in the app)

These NuGet packages are restored only when building and testing LaunchR; none are part of the
published `LaunchR.exe`.

| Package | Licence | Used for |
| --- | --- | --- |
| xUnit (`xunit`) | Apache-2.0 | Unit and UI test framework |
| `xunit.runner.visualstudio` | Apache-2.0 | Test adapter for Visual Studio / `dotnet test` |
| `Microsoft.NET.Test.Sdk` | MIT | Test host SDK |
| FlaUI.Core / FlaUI.UIA3 | MIT | UI Automation driver for the end-to-end UI tests |
| coverlet.collector | MIT | Code-coverage collector (optional during testing) |

## Windows components

LaunchR calls standard Windows APIs, including DWM, Shell, UI Automation, `winmm` (`PlaySound`)
and per-user registry APIs. Those components are part of Windows and are governed by the
Microsoft licence for the installed operating system; LaunchR does not redistribute any Microsoft
code.

## Python (development only)

`scripts/generate-pop-sound.py` uses only the Python standard library to synthesise
`src/LaunchR.App/Assets/pop.wav`. Python is not required to build or run LaunchR.
