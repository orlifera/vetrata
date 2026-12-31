<div align="center">

<img src="docs/images/icon.png" width="112" alt="">

# Vetrata

[![Tests](https://raw.githubusercontent.com/orlifera/vetrata/badges/tests.svg)](https://github.com/orlifera/vetrata/actions/workflows/tests.yml) [![Core coverage](https://raw.githubusercontent.com/orlifera/vetrata/badges/coverage.svg)](#tests) [![Version](https://raw.githubusercontent.com/orlifera/vetrata/badges/version.svg)](https://github.com/orlifera/vetrata/releases/latest)

**Command-Tab with large live previews, grouped by project.**

Native Swift, for macOS 26 and later on Apple silicon. There is a [version for Windows 11](docs/windows.md) too, in beta.

<img src="docs/images/board.webp" width="860" alt="The board: three windows under bakery-site, two under tide-clock, one under Everything else">

*The real board, with sample windows over a print by Hokusai.*

</div>

*Vetrata* is Italian for a *wall of glass*, or a *stained-glass window*.

| Key | |
|---|---|
| <kbd>⌘</kbd> <kbd>Tab</kbd> | Open, then move on. With <kbd>⇧</kbd>, back |
| Arrow keys | Move in any direction |
| Release <kbd>⌘</kbd>, <kbd>Return</kbd> or click | Go to the window |
| <kbd>Esc</kbd> | Stay where you are |

A quick press goes back to the last window without showing the board.

## Projects

Click Vetrata in the menu bar and add the folder where you keep your projects. Every folder inside it is a project. A window belongs to one if

1. its document is in that folder, for apps that say which document they show, or
2. its title contains the folder's name as a word of its own.

Everything else comes last.

## Permissions

- **Accessibility**, to answer Command-Tab and bring windows to the front. It acts on Command-Tab, and on other keys only while the board is open.
- **Screen Recording**, for previews and titles. Without it you see app icons and names.

Pictures stay in memory and are dropped when the board closes. Vetrata never goes online. Settings are in `~/Library/Application Support/Vetrata`.

## Limits

Windows on other Spaces and minimised windows have no preview; if an app has no window on this Space, its icon stands for it. While a password field is in use, macOS hides the keyboard from other apps, and you get the usual switcher.

Tested so far on one display, with simulated key presses and small test windows. Several displays and full screen apps have not been tried. If anything goes wrong with the keyboard, switch Vetrata off in the menu bar or quit it, and the system's own switcher is back.

## Install

    brew install xcodegen
    ./scripts/install.sh         # build, sign with your own certificate if you have one, install

Without a certificate, macOS may ask for the permissions again after each build.

For Windows, see [Vetrata for Windows](docs/windows.md).

## Work on it

    ./scripts/test.sh
    xcodegen && open Vetrata.xcodeproj

Set `VETRATA_DATA=/some/folder` to run with other settings than your own. The reasons behind it all are in [docs/design.md](docs/design.md).

Push a tag like `v1.0.0` and GitHub builds a release. `scripts/deploy-site.sh` then publishes `site/` with it. A build from `install.sh` contains the name on your certificate, so don't share it.

## Tests

GitHub runs the tests on every push. Core coverage is the share of lines in `Sources/Core`, the app's logic, that they run. Windows and calls to macOS are left out of that number. The run fails if it drops below 100%.

GitHub also draws the main screens with invented data and compares them, pixel by pixel, with the pictures in `Tests/Screens`. After a change you want, let GitHub draw the new ones, take them with `swift -O scripts/screens.swift accept`, look at them and commit them.

## License

[MIT](LICENSE).
