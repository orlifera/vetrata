. "$PSScriptRoot/kit.ps1"
Add-Type @'
using System; using System.Runtime.InteropServices; using System.Text;
public static class More {
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] static extern void keybd_event(byte k, byte s, uint f, UIntPtr e);
  [StructLayout(LayoutKind.Sequential)] struct Gui { public int Size, Flags; public IntPtr Active, Focus, Capture, Menu, Move, Caret; public int L, T, R, B; }
  [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread, ref Gui g);
  [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
  [DllImport("user32.dll")] public static extern int GetGuiResources(IntPtr process, int kind);
  [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] static extern bool Get(uint a, uint n, ref uint v, uint f);
  [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] static extern bool Set(uint a, uint n, IntPtr v, uint f);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, uint m, IntPtr w, StringBuilder l);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string s);
  [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint f);
  [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int s);
  public static bool Cloaked(IntPtr h) { int v; return DwmGetWindowAttribute(h, 14, out v, 4) == 0 && v != 0; }
  public static uint LockTimeout { get { uint v = 0; Get(0x2000, 0, ref v, 0); return v; } set { Set(0x2001, 0, new IntPtr((int)value), 0); } }
  public static bool InMenu(IntPtr h) { uint p; var g = new Gui(); g.Size = Marshal.SizeOf(g); GetGUIThreadInfo(GetWindowThreadProcessId(h, out p), ref g); return (g.Flags & 4) != 0; }
  public static bool Held(int k) { return (GetAsyncKeyState(k) & 0x8000) != 0; }
  public static string Text(IntPtr notepad) { var b = new StringBuilder(4000); SendMessage(FindWindowEx(notepad, IntPtr.Zero, "Edit", null), 0x0D, new IntPtr(4000), b); return b.ToString(); }
  public static void Post(string s) { PostMessage(new IntPtr(0xffff), RegisterWindowMessage(s), IntPtr.Zero, IntPtr.Zero); }
  public static void Down(byte k) { keybd_event(k, 0, Extended(k), UIntPtr.Zero); }
  public static void Up(byte k) { keybd_event(k, 0, 2 | Extended(k), UIntPtr.Zero); }
  static uint Extended(byte k) { return k >= 0x25 && k <= 0x28 ? 1u : 0u; }
  public static void Tap(byte k) { Down(k); System.Threading.Thread.Sleep(20); Up(k); System.Threading.Thread.Sleep(40); }
}
'@
$ALT = 0x12; $TAB = 0x09; $SHIFT = 0x10; $ESC = 0x1B
function OpenFile($path, $x, $y, $w, $h) { # Notepad with a file
  $old = [Win]::Of(0); Start-Process notepad.exe $path; $found = $null # not a zero IntPtr, which counts as true
  $end = (Get-Date).AddSeconds(20); while (-not $found -and (Get-Date) -lt $end) { Start-Sleep -Milliseconds 200; $found = [Win]::Of(0) | Where-Object { $_ -notin $old -and [Win]::Class($_) -eq 'Notepad' } | Select-Object -First 1 }
  if (-not $found) { throw 'Notepad did not open' }; [Win]::MoveWindow($found, $x, $y, $w, $h, $true) | Out-Null; Start-Sleep -Milliseconds 400; return $found
}
function Wait-Window([scriptblock]$which) { $end = (Get-Date).AddSeconds(25); while ((Get-Date) -lt $end) { $f = [Win]::Of(0) | Where-Object $which | Select-Object -First 1; if ($f) { return $f }; Start-Sleep -Milliseconds 200 }; return $null }
function FrontIs($h) { $end = (Get-Date).AddSeconds(2); while ((Get-Date) -lt $end) { if ([Win]::GetForegroundWindow() -eq $h) { return $true }; Start-Sleep -Milliseconds 15 }; return $false }
function Who { $f = [Win]::GetForegroundWindow(); "in front: $f $([Win]::Class($f)) '$([Win]::Title($f))'" }
function BoardWindow { [Win]::Of($app.Id) | Where-Object { [Win]::Title($_) -eq 'Vetrata board' -and -not [More]::Cloaked($_) } | Select-Object -First 1 }
# What the app says about its last board: where it started, the windows in order, and where their previews are.
function Board {
  Start-Sleep -Milliseconds 60; $l = Get-Content "$($app.Data)/log.txt"; $r = @($l | Select-String 'board ready in (\d+) ms, starts at (\d+): (.*)$')[-1].Matches[0]
  $b = @{ Start = [IntPtr][long]$r.Groups[2].Value; Ms = [int]$r.Groups[1].Value; Text = $r.Groups[3].Value; Order = @([regex]::Matches(($r.Groups[3].Value -replace '[^\s\[]*\[', '['), '\d+') | ForEach-Object { [IntPtr][long]$_.Value }); Tiles = @{} }
  $l | Select-String 'tile (\d+) (-?\d+) (-?\d+) (-?\d+) (-?\d+) preview (\w+)' | ForEach-Object { $g = $_.Matches[0].Groups; $b.Tiles[[long]$g[1].Value] = @{ X = ([int]$g[2].Value + [int]$g[4].Value) / 2; Y = ([int]$g[3].Value + [int]$g[5].Value) / 2; Preview = $g[6].Value -eq 'True' } }
  return $b
}
function Shown { @(Select-String -Path "$($app.Data)/log.txt" -Pattern 'board shown').Count }
function Step($b, $from, $by) { $n = $b.Order.Count; $b.Order[(([array]::IndexOf($b.Order, $from) + $by) % $n + $n) % $n] }
function Hold { [More]::Down($ALT); Start-Sleep -Milliseconds 30; [More]::Tap($TAB); Start-Sleep -Milliseconds 600 }
function Release { [More]::Up($ALT) }
function QuickTap { [More]::Down($ALT); Start-Sleep -Milliseconds 15; [More]::Down($TAB); Start-Sleep -Milliseconds 15; [More]::Up($TAB); [More]::Up($ALT) }

# Alt+Tab as people press it, answered by Windows: its own switcher is on the screen, and letting go switches. It is slow the first time, too slow for a quick press.
function WindowsOwn($what, $to, $name) {
  Hold; $own = Until 5 { [Win]::Class([Win]::GetForegroundWindow()) -eq 'XamlExplorerHostIslandWindow' }; $who = Who; if ($name) { Picture $name | Out-Null }; Release
  Check "$what Windows' own Alt+Tab opens" $own $who; Check "$what and switches" (FrontIs $to) (Who); Start-Sleep -Milliseconds 500
}
Snapshot 'panel-light' '{"parents":["C:\\Code","D:\\Clients"]}' @{ VETRATA_LOOK = 'light' }
Snapshot 'panel-dark' '{"on":false}' @{ VETRATA_LOOK = 'dark' }
Snapshot 'board-light' '{}' @{ VETRATA_LOOK = 'light'; VETRATA_SWITCHER = '1' }
Snapshot 'board-dark' '{}' @{ VETRATA_LOOK = 'dark'; VETRATA_SWITCHER = '1' }

$code = "$Out/Code"; foreach ($d in 'bakery-site', 'tide-clock/src') { New-Item -ItemType Directory -Force "$code/$d" | Out-Null }
[IO.File]::WriteAllText("$code/bakery-site list.txt", (('bread', 'rolls', 'cake') * 8 -join "`r`n")); [IO.File]::WriteAllText("$code/bakery-site hours.txt", ('open from seven to one ' * 40)); [IO.File]::WriteAllText("$code/holiday.txt", (1..30 -join "`r`n"))
$a = OpenFile "$code/bakery-site list.txt" 40 60 420 300; $b = OpenFile "$code/bakery-site hours.txt" 500 60 460 300; $c = OpenFile "$code/holiday.txt" 300 330 420 300

# Windows guards the front with a time limit. Servers can have it at zero, and then everybody may take the front and the test would prove nothing.
Front $a; "  the guard of the front was $([More]::LockTimeout) ms"; [More]::LockTimeout = 200000; Check 'Windows guards the front, as on a PC' ([More]::LockTimeout -eq 200000) ([More]::LockTimeout)
Front $b; Front $a; WindowsOwn 'before:' $b
$ask = "Add-Type 'using System; using System.Runtime.InteropServices; public static class W { [DllImport(`"user32.dll`")] public static extern bool SetForegroundWindow(IntPtr h); }'; Start-Sleep 6; [W]::SetForegroundWindow([IntPtr]$([long]$c))"
Front $a; $asker = Start-Process powershell.exe "-NoProfile -EncodedCommand $([Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($ask)))" -NoNewWindow -PassThru; Start-Sleep 4; [More]::Tap(0x24); $asker.WaitForExit(30000) | Out-Null; Start-Sleep -Milliseconds 500 # a new program may take the front until the next key
Check 'a program that just asks for the front does not get it' ([Win]::GetForegroundWindow() -eq $a) (Who)

$blink = Start-Process powershell.exe "-NoProfile -ExecutionPolicy Bypass -File `"$PSScriptRoot/blinker.ps1`" -Title Blinker -X 80 -Y 380" -PassThru -NoNewWindow; $script:Started += $blink
$red = Wait-Window { [Win]::Title($_) -eq 'Blinker' }
Start-Process explorer.exe (Resolve-Path "$code/tide-clock/src").Path.Replace('/', '\'); $folder = Wait-Window { [Win]::Class($_) -eq 'CabinetWClass' }; Start-Sleep 2
$app = StartApp 'switch' (@{ parents = @("$code".Replace('/', '\')) } | ConvertTo-Json); Start-Sleep 4

Front $c; Front $b; Front $a
$n = Shown; QuickTap; Check 'a quick press goes to the last window' (FrontIs $b) (Who); QuickTap; Check 'and back' (FrontIs $a) (Who); Start-Sleep -Milliseconds 300; Check 'without showing the board' ((Shown) -eq $n)

Hold; $p = Picture 'board-held'; $bd = Board; "  $($bd.Text)"; "  ready in $($bd.Ms) ms"
Check 'the board is on the screen' ([bool](BoardWindow)); Check 'the program in front stays in front meanwhile' ([Win]::GetForegroundWindow() -eq $a) (Who)
Check 'it starts at the last window' ($bd.Start -eq $b)
Check 'two windows are under bakery-site by their titles' ($bd.Text -match "bakery-site\[($([long]$a),$([long]$b)|$([long]$b),$([long]$a))\]") $bd.Text
Check 'the Explorer window is under tide-clock by its folder' ($bd.Text -match "tide-clock\[$([long]$folder)\]") $bd.Text
Check 'the rest comes last' ($bd.Text -match "-\[[\d,]*$([long]$c)[\d,]*\]$") $bd.Text
$t = $bd.Tiles[[long]$a]; Check 'a preview of Notepad is white where Notepad is' ((Brightness $p ([int]$t.X + 30) ([int]$t.Y + 10)) -gt 200) (Brightness $p ([int]$t.X + 30) ([int]$t.Y + 10))
$seen = @{}; $t = $bd.Tiles[[long]$red]; foreach ($i in 1..12) { $q = Picture 'live'; $x = $q.GetPixel([int]$t.X, [int]$t.Y); if ($x.R -gt 200 -and $x.B -lt 60) { $seen.red = 1 }; if ($x.B -gt 200 -and $x.R -lt 60) { $seen.blue = 1 }; $q.Dispose(); Start-Sleep -Milliseconds 170 }
Check 'the previews are live' ($seen.Count -eq 2) "$($seen.Keys)"
Release; Check 'letting go of Alt goes there' (FrontIs $b) (Who); Start-Sleep -Milliseconds 300; Check 'the board is gone' (-not (BoardWindow))

Hold; [More]::Tap($TAB); $bd = Board; $want = Step $bd $bd.Start 1; Release; Check 'Tab again goes one further' (FrontIs $want) (Who)
Front $a; Hold; [More]::Down($SHIFT); [More]::Tap($TAB); [More]::Up($SHIFT); $bd = Board; $want = Step $bd $bd.Start -1; Release; Check 'Shift goes back' (FrontIs $want) (Who)
Front $a; [More]::Down($ALT); [More]::Down($SHIFT); [More]::Tap($TAB); [More]::Up($SHIFT); Start-Sleep -Milliseconds 300; $bd = Board; Release; Check 'opened with Shift, it starts at the end' ($bd.Start -eq $bd.Order[-1] -and (FrontIs $bd.Order[-1])) (Who)
Front $a; Hold; [More]::Tap(0x27); [More]::Tap(0x27); [More]::Tap(0x25); $bd = Board; $want = Step $bd $bd.Start 1; Release; Check 'the arrow keys move' (FrontIs $want) (Who)
Front $a; Hold; [More]::Tap(0x28); Picture 'board-down' | Out-Null; [More]::Tap(0x26); $bd = Board; Release; Check 'down and up comes back' (FrontIs $bd.Start) (Who)
Front $a; Hold; [More]::Tap(0x27); $bd = Board; $want = Step $bd $bd.Start 1; [More]::Tap(0x0D); Check 'Enter goes there while Alt is held' (FrontIs $want) (Who); Release
foreach ($i in 1..15) { Front $a; [More]::Down($ALT); [More]::Tap($TAB); Start-Sleep -Milliseconds 150; [More]::Tap(0x0D); $w = (Board).Start; $ok = FrontIs $w; Release; Front $c; Start-Sleep -Milliseconds 300; if (-not $ok -or [Win]::GetForegroundWindow() -ne $c) { $taken++ } }; Check 'and never takes the front back later' (-not $taken) "$taken of 15"

Front $c; $text = [More]::Text($c); Hold; [More]::Tap(0x51); [More]::Tap($ESC); Start-Sleep -Milliseconds 200
Check 'Esc closes the board' (-not (BoardWindow)); Release; Start-Sleep -Milliseconds 500
Check 'and stays where it was' ([Win]::GetForegroundWindow() -eq $c) (Who); Check 'the menu of the program does not open' (-not [More]::InMenu($c)); Check 'keys pressed on the board do not reach it' ([More]::Text($c) -eq $text)
[More]::Tap(0x58); Start-Sleep -Milliseconds 300; Check 'the next letter does' ([More]::Text($c) -eq "x$text" -or [More]::Text($c).Length -eq $text.Length + 1) ([More]::Text($c).Length - $text.Length)
Front $b; Front $c; Hold; Release; FrontIs $b | Out-Null; Start-Sleep -Milliseconds 400; Check 'nor the menu of the window it goes to' (-not [More]::InMenu($b) -and -not [More]::InMenu($c))

Front $b; Front $a; [Win]::ShowWindow($b, 6) | Out-Null; Start-Sleep -Milliseconds 700; Front $a; Hold; $bd = Board; Picture 'board-minimised' | Out-Null; Check 'a minimised window is on the board, and not the first choice' ($bd.Order -contains $b -and $bd.Start -ne $b); "  its preview: $($bd.Tiles[[long]$b].Preview)"
$k = 0; $at = $bd.Start; while ($at -ne $b -and $k -lt 20) { [More]::Tap($TAB); $at = Step $bd $at 1; $k++ }; Release; Check 'choosing it opens it again' ((FrontIs $b) -and -not [More]::IsIconic($b)) (Who)
[Win]::ShowWindow($b, 3) | Out-Null; Start-Sleep -Milliseconds 500; [Win]::ShowWindow($b, 6) | Out-Null; Start-Sleep -Milliseconds 500; Front $a; Hold; $bd = Board; $at = $bd.Start; $k = 0; while ($at -ne $b -and $k -lt 20) { [More]::Tap($TAB); $at = Step $bd $at 1; $k++ }; Release
Check 'a maximised one comes back maximised' ((FrontIs $b) -and [More]::IsZoomed($b)) (Who); [Win]::ShowWindow($b, 9) | Out-Null; Start-Sleep -Milliseconds 400

Front $a; Hold; $bd = Board; $t = $bd.Tiles[[long]$c]; [Win]::Click([int]$t.X, [int]$t.Y); Check 'a click goes to a window' (FrontIs $c) (Who); Release; Start-Sleep -Milliseconds 400; Check 'and it stays there' ([Win]::GetForegroundWindow() -eq $c) (Who)

# A dialog: its program is on the board once, and comes back with the dialog in front.
Front $a; [Win]::Keys(0x11, 0x4F); Start-Sleep 2; $dialog = [Win]::GetForegroundWindow(); Check 'a dialog is open' ($dialog -ne $a -and [Win]::Class($dialog) -eq '#32770') (Who)
Front $c; Hold; $bd = Board; Check 'the dialog is not on the board, its program is' ($bd.Order -contains $a -and $bd.Order -notcontains $dialog) $bd.Text; Check 'and it is the last one used' ($bd.Start -eq $a); Release
Check 'the dialog comes to the front' (FrontIs $dialog) (Who); [More]::Tap($ESC); Start-Sleep -Milliseconds 500

# An app from the Store, whose windows belong to another program.
Start-Process ms-settings:; $settings = Wait-Window { [Win]::Class($_) -eq 'ApplicationFrameWindow' -and -not [More]::Cloaked($_) }; Start-Sleep 3
if ($settings) { Front $a; Hold; $bd = Board; Picture 'board-store-app' | Out-Null; Check 'a Store app is on the board once' (@($bd.Order | Where-Object { [Win]::Title($_) -eq [Win]::Title($settings) }).Count -eq 1) $bd.Text; Release; Check 'and comes to the front' (FrontIs $settings) (Who) } else { '  no Store app here' }

# Another virtual desktop.
Front $a; [Win]::Keys(0x11, 0x5B, 0x44); Start-Sleep 2
if ([More]::Cloaked($a)) {
  $d = OpenFile "$code/holiday.txt" 200 200 420 300; Hold; $bd = Board; Check 'only the windows of this desktop are on the board' ($bd.Order -contains $d -and $bd.Order -notcontains $a -and $bd.Order -notcontains $c) $bd.Text; Picture 'board-second-desktop' | Out-Null; [More]::Tap($ESC); Release
  [Win]::Keys(0x11, 0x5B, 0x73); Start-Sleep 2; Check 'back on the first desktop' (-not [More]::Cloaked($a))
} else { '  virtual desktops do not work here' }

# Many times, in every way.
$process = Get-Process -Id $app.Id; $gui = [More]::GetGuiResources($process.Handle, 1) + [More]::GetGuiResources($process.Handle, 0); $handles = $process.HandleCount
$lost = 0; Front $b; Front $a; foreach ($i in 1..100) { QuickTap; $want = if ($i % 2) { $b } else { $a }; if (-not (FrontIs $want)) { $lost++; "  lost quick $i $(Who)"; Front $want }; Start-Sleep -Milliseconds (Get-Random -Maximum 120) }
Check '100 quick presses, each to the right window' ($lost -eq 0) "$lost lost"
$lost = 0; $r = New-Object Random 5; foreach ($i in 1..60) {
  [More]::Down($ALT); Start-Sleep -Milliseconds 20; [More]::Tap($TAB); Start-Sleep -Milliseconds $r.Next(20, 400); $steps = $r.Next(0, 6); $back = $r.Next(2); if ($back) { [More]::Down($SHIFT) }; for ($k = 0; $k -lt $steps; $k++) { [More]::Tap($TAB) }; if ($back) { [More]::Up($SHIFT) }
  $bd = Board; $by = if ($back) { -$steps } else { $steps }; $want = Step $bd $bd.Start $by; Release; if (-not (FrontIs $want)) { $lost++; "  lost held $i, wanted $([Win]::Title($want)), $(Who)" } }
Check '60 held presses with random steps, each to the right window' ($lost -eq 0) "$lost lost"
Check 'no key is left pressed' (-not ([More]::Held($ALT) -or [More]::Held($TAB) -or [More]::Held($SHIFT) -or [More]::Held(0x11)))
$l = Get-Content "$($app.Data)/log.txt"; $ms = @($l | Select-String 'in front after (\d+) ms, try (\d)' | ForEach-Object { [int]$_.Matches[0].Groups[1].Value }) | Sort-Object; $ready = @($l | Select-String 'ready in (\d+) ms' | ForEach-Object { [int]$_.Matches[0].Groups[1].Value }); $shownAt = @($l | Select-String 'shown after (\d+) ms' | ForEach-Object { [int]$_.Matches[0].Groups[1].Value }) | Sort-Object
"  $($ms.Count) switches: middle $($ms[$ms.Count / 2]) ms, slowest $($ms[-1]) ms; needed a second try: $(@($l | Select-String 'try [2-9]').Count)"; "  first board ready in $($ready[0]) ms, slowest $(($ready | Measure-Object -Maximum).Maximum) ms; shown after $($shownAt[0]) to $($shownAt[-1]) ms"
Check 'the first board is as quick as the others' ($ready[0] -lt 150) $ready[0]
$process.Refresh(); $now = [More]::GetGuiResources($process.Handle, 1) + [More]::GetGuiResources($process.Handle, 0); Check 'nothing is left behind after all this' ($now -lt $gui + 40 -and $process.HandleCount -lt $handles + 150) "$gui to $now, $handles to $($process.HandleCount)"
Start-Sleep 3; $cpu = $process.TotalProcessorTime; Start-Sleep 6; $process.Refresh(); $used = ($process.TotalProcessorTime - $cpu).TotalMilliseconds; Check 'at rest it does next to nothing' ($used -lt 120) "$used ms in 6 s"

# Windows takes away a hook that is too slow. The app notices and puts it back. GitHub's machine keeps even a slow one, so the test also takes it away by itself.
$back = { @(Select-String -Path "$($app.Data)/log.txt" -Pattern 'taken the keyboard hook away').Count }
Front $b; Front $a; [More]::Post('app.vetrata.test.stall'); Start-Sleep -Milliseconds 500; foreach ($i in 1..12) { [More]::Tap(0x24); Start-Sleep -Milliseconds 1600; if ((& $back) -gt 0) { break } }
$slow = @(Select-String -Path "$($app.Data)/log.txt" -Pattern 'slow answer').Count; "  $slow slow answers in $i keys, put back $(& $back) times"; Select-String -Path "$($app.Data)/log.txt" -Pattern 'slow answer' | Select-Object -Last 1 | ForEach-Object { "  $($_.Line)" }
Start-Sleep 3; $n = & $back; [More]::Post('app.vetrata.test.lose'); Start-Sleep 2; Front $b; [More]::Tap(0x24); Start-Sleep 1; Check 'a lost hook comes back with the next key' ((& $back) -eq $n + 1) "$n to $(& $back)"
Start-Sleep 2; Front $b; Front $a; Hold; Check 'and the board opens again' ([bool](BoardWindow)); Release; Check 'and switches' (FrontIs $b) (Who)
TrayPicture $app 'tray-on'

# The end of the app, however it comes, gives Alt+Tab back to Windows.
$n = Shown; Front $b; Front $a; StopApp $app; Start-Sleep 1; WindowsOwn 'after a crash:' $b 'after-a-crash'

# Off, with the switch in the panel.
$app = StartApp 'off' '{}' @{ VETRATA_PANEL = '1'; VETRATA_KEEP = '1' }; Start-Sleep 4; Picture 'panel-on-desktop' | Out-Null
$panel = [Win]::Of($app.Id) | Where-Object { [Win]::Title($_) -eq 'Vetrata' -and [Win]::OnScreen($_, 200) } | Select-Object -First 1; Check 'the panel opens' ([bool]$panel)
$r = New-Object Win+Rect; [Win]::GetWindowRect($panel, [ref]$r) | Out-Null; [Win]::Click($r.Right - 50, $r.Top + 38); Start-Sleep 1; Picture 'panel-off' | Out-Null
Check 'the switch in the panel is saved' ((Get-Content "$($app.Data)/state.json" | ConvertFrom-Json).on -eq $false)
Front $b; Front $a; WindowsOwn 'switched off:' $b; Check 'and Vetrata stays out of it' (-not (Select-String -Path "$($app.Data)/log.txt" -Pattern 'board ready' -Quiet))
TrayPicture $app 'tray-off'; StopApp $app
LikeAPerson
Finish
