# Hook SessionStart: resumen compacto de los GitHub Issues abiertos, agrupados por milestone.
# Si gh no esta instalado/autenticado o no hay red, sale en silencio para no molestar al arrancar.
$ErrorActionPreference = "SilentlyContinue"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$gh = (Get-Command gh -ErrorAction SilentlyContinue).Source
if (-not $gh) { $gh = "C:\Program Files\GitHub CLI\gh.exe" }
if (-not (Test-Path $gh)) { exit 0 }

$raw = & $gh issue list --repo davidolivasaunon/Punk-Slayer --state open --limit 100 --json number,title,milestone
if ($LASTEXITCODE -ne 0 -or -not $raw) { exit 0 }

$issues = @($raw | ConvertFrom-Json)

if ($issues.Count -eq 0) {
    $msg = "Tablon de issues: 0 abiertos. Todo tachado."
} else {
    $groups = $issues | Group-Object { if ($_.milestone) { $_.milestone.title } else { "Sin milestone" } }
    # Orden: versiones (v0.XX) primero, luego Backlog, luego sin milestone
    $sorted = $groups | Sort-Object { $n = $_.Name; if ($n -like "v*") { "0-$n" } elseif ($n -eq "Backlog") { "1" } else { "2" } }
    $lines = New-Object System.Collections.Generic.List[string]
    foreach ($g in $sorted) {
        $lines.Add("$($g.Name) ($($g.Count)):")
        foreach ($i in ($g.Group | Sort-Object number)) {
            $lines.Add("  #$($i.number) $($i.title)")
        }
    }
    $msg = "Tablon de issues abiertos ($($issues.Count)):`n" + ($lines -join "`n")
}

$out = @{
    systemMessage      = $msg
    hookSpecificOutput = @{ hookEventName = "SessionStart"; additionalContext = $msg }
}
$out | ConvertTo-Json -Depth 4 -Compress
