# A window that changes colour twice a second, to see whether previews are live. Closes itself after ten minutes.
param([string]$Title, [int]$X, [int]$Y)
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$f = New-Object System.Windows.Forms.Form; $f.Text = $Title; $f.StartPosition = 'Manual'; $f.Location = New-Object System.Drawing.Point $X, $Y; $f.Size = New-Object System.Drawing.Size 420, 300; $f.BackColor = 'Red'
$t = New-Object System.Windows.Forms.Timer; $t.Interval = 500; $script:n = 0; $t.Add_Tick({ $script:n++; $f.BackColor = if ($script:n % 2) { 'Blue' } else { 'Red' }; if ($script:n -gt 1200) { $f.Close() } }); $t.Start()
[System.Windows.Forms.Application]::Run($f)
