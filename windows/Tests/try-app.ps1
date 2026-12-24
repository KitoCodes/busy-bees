# Uses the real app the way a person would, on a PC nobody else uses: GitHub's test machine.
# It writes made-up chats into the .claude folder of whoever runs it, so don't run it on your own PC.
param([Parameter(Mandatory)] [string] $App, [Parameter(Mandatory)] [string] $Pictures)
$ErrorActionPreference = 'Stop'
if (-not $env:CI) { throw 'This writes made-up chats into your .claude folder. It is only for the test machine.' }
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, System.Windows.Forms
Add-Type -Namespace Win -Name Api -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] public static extern void mouse_event(uint what, int x, int y, int data, System.IntPtr extra);
[DllImport("user32.dll")] public static extern System.IntPtr GetForegroundWindow();
[DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(System.IntPtr window, System.Text.StringBuilder text, int size);
'@
[void][Win.Api]::SetProcessDPIAware()
$sessions = "$HOME\.claude\sessions"
$settings = "$env:APPDATA\Busy Bees\settings.json"
New-Item -ItemType Directory -Force $sessions, $Pictures | Out-Null
$helpers = @()

function Wait-For([string] $what, [scriptblock] $test) {
    foreach ($try in 1..60) {
        $answer = & $test
        if ($answer) { Write-Host "ok    $what"; return $answer }
        Start-Sleep -Milliseconds 250
    }
    Shot 'failed'
    throw "FAIL  $what"
}
function Shot([string] $name) {
    $area = [System.Windows.Forms.SystemInformation]::VirtualScreen
    $picture = New-Object System.Drawing.Bitmap $area.Width, $area.Height
    $canvas = [System.Drawing.Graphics]::FromImage($picture)
    try { $canvas.CopyFromScreen($area.Location, [System.Drawing.Point]::Empty, $area.Size); $picture.Save("$Pictures\screen-$name.png") }
    catch { Write-Host "      no picture of the screen: $_" }
    finally { $canvas.Dispose(); $picture.Dispose() }
}
$anything = [System.Windows.Automation.Condition]::TrueCondition
function Named([string] $name) { New-Object System.Windows.Automation.PropertyCondition ([System.Windows.Automation.AutomationElement]::NameProperty), $name }
function Get-Window([string] $title) { [System.Windows.Automation.AutomationElement]::RootElement.FindFirst('Children', (Named $title)) }
function Get-Part($window, [string] $name) { if ($window) { $window.FindFirst('Descendants', (Named $name)) } }
function Get-Like($window, [string] $pattern) { if ($window) { $window.FindAll('Descendants', $anything) | Where-Object { $_.Current.Name -like $pattern } | Select-Object -First 1 } }
# The words beside a control have the same name as the control itself.
function Get-Control($window, [string] $name, [string] $type) { $window.FindAll('Descendants', (Named $name)) | Where-Object { $_.Current.ControlType.ProgrammaticName -eq "ControlType.$type" } | Select-Object -First 1 }
function Click($part) {
    if (-not $part) { throw 'FAIL  nothing there to click' }
    $box = $part.Current.BoundingRectangle
    [void][Win.Api]::SetCursorPos([int]($box.X + $box.Width / 2), [int]($box.Y + $box.Height / 2))
    Start-Sleep -Milliseconds 150
    [Win.Api]::mouse_event(2, 0, 0, 0, [IntPtr]::Zero); [Win.Api]::mouse_event(4, 0, 0, 0, [IntPtr]::Zero)
    Start-Sleep -Milliseconds 300
}
function Get-Front { $text = New-Object System.Text.StringBuilder 300; [void][Win.Api]::GetWindowText([Win.Api]::GetForegroundWindow(), $text, 300); "$text" }
function Write-Agent($process, [hashtable] $fields) {
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()
    $all = @{ pid = $process.Id; sessionId = [guid]::NewGuid().ToString(); procStart = "$($process.StartTime.ToFileTimeUtc())"; pidDomain = "win32:$env:COMPUTERNAME"; statusUpdatedAt = $now - 125000 } + $fields
    [IO.File]::WriteAllText("$sessions\$($process.Id).json", ($all | ConvertTo-Json -Compress))
}
function New-Sleeper { $made = Start-Process ping.exe '-n 900 127.0.0.1' -WindowStyle Hidden -PassThru; $script:helpers += $made; $made }

try {
    $asking = New-Sleeper
    Write-Agent $asking @{ status = 'waiting'; waitingFor = 'permission prompt'; name = 'Fix the booking page'; cwd = 'C:\Users\k\bakery-site'; hostSessionId = 'local_00000000-0000-4000-8000-000000000001' }
    Write-Agent (New-Sleeper) @{ status = 'busy'; name = 'Write the launch plan'; cwd = 'C:\Users\k\Website'; entrypoint = 'sdk-cli' }
    Write-Agent (New-Sleeper) @{ status = 'idle'; name = 'Chess trainer'; cwd = $HOME }
    $terminal = Start-Process cmd.exe '/k title Pretend terminal' -PassThru
    $helpers += $terminal
    Start-Sleep 2
    Write-Agent $terminal @{ status = 'busy'; name = 'Clean up photos'; cwd = $HOME; entrypoint = 'cli' }

    # The first time
    $bee = Start-Process $App -PassThru
    $welcome = Wait-For 'the welcome opens the first time' { Get-Window 'Welcome' }
    Start-Sleep 1; Shot 'welcome'
    Click (Get-Part $welcome 'Continue')
    [void](Wait-For 'Continue goes to the next page' { Get-Part $welcome 'Look at the bee' })
    Click (Get-Part $welcome 'Skip')
    $window = Wait-For 'the list opens after the welcome' { Get-Window 'Busy Bees' }
    [void](Wait-For 'the welcome is remembered' { (Test-Path $settings) -and (Get-Content $settings -Raw | ConvertFrom-Json).welcomeSeen })
    [void](Wait-For 'the headline' { Get-Part $window '1 agent needs you' })
    [void](Wait-For 'a waiting chat' { Get-Part $window 'Fix the booking page. Needs your OK, 2 min. Folder: bakery-site. Claude app' })
    [void](Wait-For 'a working chat' { Get-Like $window 'Write the launch plan. Working for 2 min. Folder: Website. Other' })
    [void](Wait-For 'a terminal agent' { Get-Like $window 'Clean up photos. Working for 2 min. Folder: Home folder. Terminal' })
    [void](Wait-For 'resting chats are folded' { Get-Part $window '1 resting agent, hidden' })
    Shot 'list'

    # Opening agents
    Click (Get-Like $window 'Clean up photos.*')
    [void](Wait-For 'a click brings the terminal forward' { (Get-Front) -like '*Pretend terminal*' })
    & $App --window $terminal.Id | Out-Host
    $row = Get-Like $window 'Fix the booking page.*'
    $window.SetFocus(); Click $row
    [void](Wait-For 'says so when nothing opens Claude links' { Get-Part $window "Windows can't open this chat for me. Open the Claude app yourself." })
    Shot 'notice'
    $opened = "$env:TEMP\opened.txt"
    $key = 'HKCU:\Software\Classes\claude'
    New-Item -Force "$key\shell\open\command" -Value "cmd.exe /c echo %1> `"$opened`"" | Out-Null
    New-ItemProperty $key 'URL Protocol' -Value '' | Out-Null
    $window.SetFocus(); Click $row
    [void](Wait-For 'a click opens the chat by its link' { (Test-Path $opened) -and (Get-Content $opened -Raw) -like '*claude://claude.ai/epitaxy/local_00000000-0000-4000-8000-000000000001*' })
    Remove-Item -Recurse $key

    # Clearing a row
    $window.SetFocus(); Click (Get-Part $window 'Clear Fix the booking page')
    [void](Wait-For 'a cleared question is gone' { Get-Part $window '2 agents are working' })

    # Settings
    Click (Get-Part $window 'Settings')
    $options = Wait-For 'settings open' { Get-Window 'Busy Bees Settings' }
    Click (Get-Control $options 'Detailed mode' 'CheckBox')
    [void](Wait-For 'a switch is saved' { (Get-Content $settings -Raw | ConvertFrom-Json).detailed })
    $login = Get-Control $options 'Open when I log in' 'CheckBox'
    $run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
    Click $login
    [void](Wait-For 'Windows will open it at login' { (Get-ItemProperty $run).'Busy Bees' -eq "`"$App`"" })
    Click $login
    [void](Wait-For 'and not any more' { -not (Get-ItemProperty $run).'Busy Bees' })
    Click (Get-Part $options 'Mint theme')
    [void](Wait-For 'a theme is saved' { (Get-Content $settings -Raw | ConvertFrom-Json).theme -eq 'Mint' })
    Click (Get-Control $options 'Appearance' 'ComboBox')
    Start-Sleep 1; Shot 'choice'
    [System.Windows.Forms.SendKeys]::SendWait('{DOWN}{DOWN}{ENTER}')
    [void](Wait-For 'dark is saved' { (Get-Content $settings -Raw | ConvertFrom-Json).appearance -eq 'Dark' })
    Start-Sleep 1; Shot 'settings'
    [System.Windows.Forms.SendKeys]::SendWait('{ESC}')
    [void](Wait-For 'Escape closes settings' { -not (Get-Window 'Busy Bees Settings') })

    # The small bee near the clock
    $root = [System.Windows.Automation.AutomationElement]::RootElement
    $taskbar = $root.FindFirst('Children', (New-Object System.Windows.Automation.PropertyCondition ([System.Windows.Automation.AutomationElement]::ClassNameProperty), 'Shell_TrayWnd'))
    if ($taskbar) {
        $small = Get-Like $taskbar 'Busy Bees*agents are working*'
        if (-not $small) {
            $arrow = Get-Like $taskbar '*idden icons*'
            if ($arrow) { Click $arrow; Start-Sleep 1; Shot 'hidden-icons'; $small = Get-Like $root 'Busy Bees*agents are working*' }
        }
        if ($small) {
            Write-Host "ok    the small bee says: $($small.Current.Name)"
            Click $small; Start-Sleep 1; Shot 'flyout'
            Write-Host "      in front after the click: $(Get-Front)"
            [System.Windows.Forms.SendKeys]::SendWait('{ESC}')
        } else { Write-Host '      the small bee is not in the taskbar''s list of parts' }
    } else { Write-Host '      this machine has no taskbar' }

    # One copy, and closing
    $second = Start-Process $App -PassThru
    if (-not $second.WaitForExit(10000)) { throw 'FAIL  a second copy stays open' }
    Write-Host 'ok    a second copy closes by itself'
    $pattern = (Get-Window 'Busy Bees').GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern)
    $pattern.Close()
    [void](Wait-For 'the window closes' { -not (Get-Window 'Busy Bees') })
    if ($bee.HasExited) { throw 'FAIL  closing the window ended the app' }
    $bee.Refresh(); $before = $bee.TotalProcessorTime; Start-Sleep 15; $bee.Refresh()
    Write-Host ('      out of sight for 15 seconds: {0:n0} ms of processor time, {1:n0} MB of memory' -f ($bee.TotalProcessorTime - $before).TotalMilliseconds, ($bee.PrivateMemorySize64 / 1MB))
    Start-Process $App -Wait
    $window = Wait-For 'opening it again shows the window' { Get-Window 'Busy Bees' }
    Start-Sleep 1; Shot 'dark'
    $bee.Refresh(); $before = $bee.TotalProcessorTime; Start-Sleep 15; $bee.Refresh()
    Write-Host ('      in sight for 15 seconds: {0:n0} ms of processor time' -f ($bee.TotalProcessorTime - $before).TotalMilliseconds)
    Click (Get-Part $window 'Quit')
    if (-not $bee.WaitForExit(5000)) { throw 'FAIL  Quit did not end the app' }
    if ($bee.ExitCode -ne 0) { throw "FAIL  the app ended with $($bee.ExitCode)" }
    Write-Host 'ok    Quit ends the app'
}
finally {
    foreach ($made in $helpers) { if (-not $made.HasExited) { Stop-Process $made -Force }; Remove-Item "$sessions\$($made.Id).json" -ErrorAction SilentlyContinue }
    if ($bee -and -not $bee.HasExited) { Stop-Process $bee }
}
