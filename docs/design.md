# Vetrata: design

**Goal:** Command-Tab that shows windows instead of apps, large enough to recognise, and sorted by the project they belong to.

**Constraints:** macOS 26 or later, Swift only, no network, and the keyboard must never get stuck.

**Approaches considered:** a shortcut of its own (safe, but the habit is Command-Tab), switching off the system's switcher with a private call (it stays off if the app crashes), listening to the keys and keeping Command-Tab (chosen; when Vetrata stops, the system's switcher is back at once).

**Decisions**
- `Sources/Core` holds the rules without any system calls: which project, which place on the board, what a key means. The tests cover them.
- A window belongs to a project if its document is inside the project's folder. Otherwise the title decides: it must contain the folder's name as a word of its own, and names of one or two letters do not count. The longest name wins.
- The starting choice is the window used before this one, wherever it is on the board.
- The board appears after 0.12 seconds, so a quick press does not flash.
- To switch, the app is activated first and the window raised second. The other way round, the window can stay behind those of other apps.
- The permission is checked every second. If it is taken away, the listener is removed, because a listener without permission can hold up the keyboard.
- If the release of Command is missed, the board notices that the key is up and closes.
- Previews: all windows once, then the chosen one again and again and the others in turn. They are dropped when the board closes.
- Windows on other Spaces and minimised windows are not listed one by one. If an app has no window here, its icon stands for it.

**Private call:** `_AXUIElementGetWindow` tells which Accessibility window is which on screen. There is no public way. If Apple removes it, this needs a new solution.
