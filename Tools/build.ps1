# Setup -> scene -> stills -> Windows build. -Test also lets the bot play the build, with no window and no sound.
param([switch]$Test, [string[]]$Only = @('Setup', 'Make', 'Stills', 'Build'), [string]$Unity = 'C:\Program Files\Unity 6000.3.12f1\Editor\Unity.exe')
$ErrorActionPreference = 'Stop'
$Only = $Only -split ','   # 'powershell -File' hands over "A,B" as one string
$root = Split-Path $PSScriptRoot -Parent; $logs = Join-Path $root 'Logs'; New-Item -ItemType Directory -Force $logs | Out-Null
# A short drive letter keeps package paths under the Windows path limit.
$letter = 'S','T','U','V','W' | Where-Object { -not (Test-Path "${_}:\") } | Select-Object -First 1
subst "${letter}:" $root
try {
    foreach ($step in $Only) {
        $log = Join-Path $logs "$step.log"; $t = Get-Date
        $p = Start-Process $Unity -PassThru -WindowStyle Hidden -ArgumentList '-batchmode', '-quit', '-projectPath', "${letter}:\", '-executeMethod', "Street.EditorTools.Builder.$step", '-logFile', "`"$log`""
        $null = $p.Handle; $p.WaitForExit()   # -Wait would also wait for Unity's helper processes
        "{0}: exit {1}, {2:n0} s" -f $step, $p.ExitCode, ((Get-Date) - $t).TotalSeconds
        if ($p.ExitCode -ne 0) { Select-String -Path $log -Pattern 'error CS', 'Exception', 'No valid Unity', 'license', 'Aborting' | Select-Object -First 15 -ExpandProperty Line; exit $p.ExitCode }
    }
} finally { subst "${letter}:" /d }
if ($Test) { $out = Join-Path $root 'AutoTest'; $g = Start-Process (Join-Path $root 'Build\Sakurahama.exe') -PassThru -ArgumentList '-batchmode', '-autotest', "`"$out`"", '420'; $null = $g.Handle; $g.WaitForExit(); "game: exit $($g.ExitCode)"; Get-Content (Join-Path $out 'bot.log') -Tail 12 }
