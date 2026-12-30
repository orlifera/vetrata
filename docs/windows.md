# Vetrata for Windows

The Windows version, in beta. It needs Windows 11.

**What has been tested:** on every change, GitHub's Windows machine (Windows Server 2025, one display at 100%) builds it, opens Notepad, Explorer and Settings windows, presses the keys and clicks, and looks at which window is in front. It makes 160 switches in a row, quick ones and held ones with random steps, and all of them must reach the right window. It also checks Shift, the arrow keys, Enter, Esc, the mouse, minimised and maximised windows, a program with a dialog open, a second virtual desktop, that the previews are live, that no key stays pressed, and that Windows' own Alt+Tab is back when Vetrata is switched off or killed.

**What hasn't:** nobody has used it on a real PC, or with a real keyboard. Several displays, scaling above 100%, the glass of the board, full screen games, programs that run as administrator, and the Arm build are untested.

## Install

1. Download [x64 or Arm64](https://github.com/orlifera/vetrata/releases), from the newest release named *Vetrata for Windows*, and unzip it where you want to keep it.
2. Open `Vetrata.exe`. It isn't signed, so Windows may warn: **More info**, then **Run anyway**.
3. The two windows are next to the clock, perhaps behind the **^**. Click them to add the folder where you keep your projects.

To remove it, switch off *Open when I sign in*, quit it, and delete its folder and `%APPDATA%\Vetrata`.

## How it differs from the Mac app

| Mac | Windows |
|---|---|
| Command-Tab | Alt+Tab. The other keys are the same. Ctrl+Alt+Tab and Win+Tab stay with Windows |
| Permissions for the keyboard and the previews | None needed |
| Previews are pictures, taken again and again | Windows draws them itself, always live. Their corners are square |
| Minimised windows are not listed | They are on the board, after the others, and open again when chosen |
| An app without a window has its icon on the board | Only windows are on the board |
| The windows of this Space | The windows of this virtual desktop |
| A window's document tells its project | Windows doesn't say which document a window shows. For Explorer windows the folder decides, for all others the title |

Browser tabs are not listed one by one, as Windows can do with Edge.

## Limits

While a program that runs as administrator is in front, Windows hides the keyboard from other programs, and you get Windows' own Alt+Tab. The same happens on the screen that asks for permission.

Windows takes the keyboard away from a program that answers too slowly, without telling it. Vetrata notices at the next key you press and takes it back. The test takes the keyboard away on purpose to check this, because GitHub's machine never did it by itself. If anything goes wrong, switch Vetrata off or quit it: Windows' own Alt+Tab is back at once, also after a crash.

Vetrata acts on Alt+Tab, and on other keys only while the board is open. It keeps nothing of what you type and never goes online. Settings are in `%APPDATA%\Vetrata\state.json`, and problems are written to `log.txt` next to it.

## Build it

Needs the .NET 10 SDK, on Windows, macOS or Linux.

    dotnet test windows/tests/Core.Tests
    scripts/build-windows.sh            # or: scripts/build-windows.sh win-arm64

`windows/src/Core` has the logic, `windows/src/App` the app, and `windows/src/Kit` what it shares with my other apps for Windows. `windows/tests/live/live.ps1` is the test on a real desktop. A tag like `windows-v0.1.0` makes a pre-release.
