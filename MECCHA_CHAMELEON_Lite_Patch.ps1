[CmdletBinding()]
param(
    [ValidateSet('Menu', 'Apply', 'Restore', 'Status')]
    [string]$Action = 'Menu'
)

$ErrorActionPreference = 'Stop'
$PatchVersion = '1.0'
$GameProcessNames = @('PenguinHotel', 'PenguinHotel-Win64-Shipping')
$ConfigDir = Join-Path $env:LOCALAPPDATA 'Chameleon\Saved\Config\Windows'
$GameUserSettingsPath = Join-Path $ConfigDir 'GameUserSettings.ini'
$EngineIniPath = Join-Path $ConfigDir 'Engine.ini'
$PatchDataDir = Join-Path $env:LOCALAPPDATA 'Chameleon\MecchaLitePatch'
$BackupRoot = Join-Path $PatchDataDir 'Backups'
$StatePath = Join-Path $PatchDataDir 'current.json'
$RenderScale = 67

function Write-Info([string]$Message) {
    Write-Host "[MECCHA Lite] $Message"
}

function Assert-GameClosed {
    $running = Get-Process -ErrorAction SilentlyContinue | Where-Object {
        $GameProcessNames -contains $_.ProcessName
    }
    if ($running) {
        throw 'O jogo esta aberto. Fecha o MECCHA CHAMELEON antes de aplicar ou restaurar.'
    }
}

function Read-TextFile([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { return '' }
    return [System.IO.File]::ReadAllText($Path)
}

function Write-TextFileAtomic([string]$Path, [string]$Text) {
    $parent = Split-Path -Parent $Path
    [System.IO.Directory]::CreateDirectory($parent) | Out-Null
    $temp = "$Path.meccha-lite.tmp"
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($temp, $Text, $utf8NoBom)
    Move-Item -LiteralPath $temp -Destination $Path -Force
}

function Set-IniSection {
    param(
        [string]$Text,
        [string]$Section,
        [System.Collections.IDictionary]$Values
    )

    $newline = if ($Text.Contains("`r`n")) { "`r`n" } else { "`n" }
    $lines = if ($Text.Length -eq 0) { @() } else { @($Text -split "`r?`n", -1) }
    $header = "[$Section]"
    $start = -1
    $end = $lines.Count

    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i].Trim() -ieq $header) {
            $start = $i
            for ($j = $i + 1; $j -lt $lines.Count; $j++) {
                if ($lines[$j].Trim() -match '^\[.+\]$') {
                    $end = $j
                    break
                }
            }
            break
        }
    }

    if ($start -lt 0) {
        $prefix = $Text.TrimEnd("`r", "`n")
        if ($prefix.Length -gt 0) { $prefix += $newline + $newline }
        $body = @($header)
        foreach ($key in $Values.Keys) { $body += "$key=$($Values[$key])" }
        return $prefix + ($body -join $newline) + $newline
    }

    $result = New-Object System.Collections.Generic.List[string]
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($i -eq $start) {
            $result.Add($lines[$i])
            $seen = @{}
            for ($j = $start + 1; $j -lt $end; $j++) {
                $line = $lines[$j]
                if ($line -match '^\s*([^;#][^=]*?)\s*=') {
                    $key = $Matches[1].Trim()
                    $matchKey = $Values.Keys | Where-Object { $_ -ieq $key } | Select-Object -First 1
                    if ($null -ne $matchKey) {
                        if (-not $seen.ContainsKey($matchKey)) {
                            $result.Add("$matchKey=$($Values[$matchKey])")
                            $seen[$matchKey] = $true
                        }
                        continue
                    }
                }
                $result.Add($line)
            }
            foreach ($key in $Values.Keys) {
                if (-not $seen.ContainsKey($key)) { $result.Add("$key=$($Values[$key])") }
            }
            $i = $end - 1
            continue
        }
        $result.Add($lines[$i])
    }

    return ($result -join $newline)
}

function New-Backup {
    [System.IO.Directory]::CreateDirectory($BackupRoot) | Out-Null
    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
    $backupDir = Join-Path $BackupRoot $stamp
    [System.IO.Directory]::CreateDirectory($backupDir) | Out-Null

    $files = @()
    foreach ($path in @($GameUserSettingsPath, $EngineIniPath)) {
        $exists = Test-Path -LiteralPath $path
        $entry = [ordered]@{
            Path = $path
            Existed = $exists
            BackupName = [System.IO.Path]::GetFileName($path)
            OriginalSha256 = $null
        }
        if ($exists) {
            Copy-Item -LiteralPath $path -Destination (Join-Path $backupDir $entry.BackupName) -Force
            $entry.OriginalSha256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
        }
        $files += [pscustomobject]$entry
    }

    $state = [ordered]@{
        PatchVersion = $PatchVersion
        AppliedAt = (Get-Date).ToString('o')
        BackupDirectory = $backupDir
        Files = $files
    }
    [System.IO.Directory]::CreateDirectory($PatchDataDir) | Out-Null
    Write-TextFileAtomic -Path $StatePath -Text (($state | ConvertTo-Json -Depth 5) + "`r`n")
    return $state
}

function Apply-LitePatch {
    Assert-GameClosed
    if (Test-Path -LiteralPath $StatePath) {
        Write-Info 'O modo Lite ja esta aplicado. Usa Restaurar antes de voltar a aplicar.'
        return
    }
    if (-not (Test-Path -LiteralPath $GameUserSettingsPath)) {
        throw "GameUserSettings.ini nao encontrado em: $GameUserSettingsPath. Abre e fecha o jogo uma vez."
    }

    $state = New-Backup
    Write-Info "Backup criado: $($state.BackupDirectory)"

    $scalability = [ordered]@{
        'sg.ResolutionQuality' = $RenderScale
        'sg.ViewDistanceQuality' = 1
        'sg.AntiAliasingQuality' = 0
        'sg.ShadowQuality' = 0
        'sg.GlobalIlluminationQuality' = 0
        'sg.ReflectionQuality' = 0
        'sg.PostProcessQuality' = 0
        'sg.TextureQuality' = 0
        'sg.EffectsQuality' = 0
        'sg.FoliageQuality' = 0
        'sg.ShadingQuality' = 0
        'sg.LandscapeQuality' = 0
    }
    $userSettings = [ordered]@{
        'bUseDynamicResolution' = 'False'
    }
    $gus = Read-TextFile $GameUserSettingsPath
    $gus = Set-IniSection -Text $gus -Section 'ScalabilityGroups' -Values $scalability
    $gus = Set-IniSection -Text $gus -Section '/Script/Engine.GameUserSettings' -Values $userSettings
    Write-TextFileAtomic -Path $GameUserSettingsPath -Text $gus

    $systemSettings = [ordered]@{
        'r.ScreenPercentage' = $RenderScale
        'r.DynamicRes.OperationMode' = 0
        'r.TextureStreaming' = 1
        'r.Streaming.MipBias' = '2.5'
        'r.Streaming.PoolSize' = 200
        'r.MaxAnisotropy' = 0
        'r.AntiAliasingMethod' = 0
        'r.PostProcessAAQuality' = 0
        'r.MSAACount' = 1
        'r.ShadowQuality' = 0
        'r.Shadow.MaxResolution' = 64
        'r.Shadow.CSM.MaxCascades' = 1
        'r.ContactShadows' = 0
        'r.DistanceFieldShadowing' = 0
        'r.BloomQuality' = 0
        'r.DefaultFeature.Bloom' = 0
        'r.MotionBlurQuality' = 0
        'r.DefaultFeature.MotionBlur' = 0
        'r.MotionBlur.Amount' = 0
        'r.AmbientOcclusionLevels' = 0
        'r.AmbientOcclusion.Method' = 0
        'r.GTAO.Quality' = 0
        'r.DefaultFeature.AmbientOcclusion' = 0
        'r.SSR' = 0
        'r.SSR.Quality' = 0
        'r.ReflectionEnvironment' = 0
        'r.Lumen.Reflections.Allow' = 0
        'r.DepthOfFieldQuality' = 0
        'r.LensFlareQuality' = 0
        'r.LightShaftQuality' = 0
        'r.VolumetricFog' = 0
        'r.MaterialQualityLevel' = 0
        'r.DetailMode' = 0
        'r.ViewDistanceScale' = '0.7'
    }
    $engine = Read-TextFile $EngineIniPath
    $engine = Set-IniSection -Text $engine -Section 'SystemSettings' -Values $systemSettings
    Write-TextFileAtomic -Path $EngineIniPath -Text $engine

    Write-Info 'Modo Lite aplicado.'
    Write-Info "Render scale: $RenderScale%; texturas Low + mip bias 2.5; AA, sombras, bloom, motion blur, AO e reflexos desligados."
    Write-Info 'Os ficheiros do jogo e os pacotes PAK/UCAS/UTOC nao foram alterados.'
}

function Restore-Originals {
    Assert-GameClosed
    if (-not (Test-Path -LiteralPath $StatePath)) {
        Write-Info 'Nao existe um estado aplicado para restaurar.'
        return
    }

    $state = Get-Content -LiteralPath $StatePath -Raw | ConvertFrom-Json
    foreach ($file in $state.Files) {
        if ($file.Existed) {
            $source = Join-Path $state.BackupDirectory $file.BackupName
            if (-not (Test-Path -LiteralPath $source)) {
                throw "Backup em falta: $source"
            }
            Copy-Item -LiteralPath $source -Destination $file.Path -Force
        }
        elseif (Test-Path -LiteralPath $file.Path) {
            Remove-Item -LiteralPath $file.Path -Force
        }
    }
    Remove-Item -LiteralPath $StatePath -Force
    Write-Info 'Ficheiros originais restaurados.'
    Write-Info "O historico do backup foi mantido em: $($state.BackupDirectory)"
}

function Show-Status {
    Write-Info "Config: $ConfigDir"
    if (Test-Path -LiteralPath $StatePath) {
        $state = Get-Content -LiteralPath $StatePath -Raw | ConvertFrom-Json
        Write-Info "Estado: LITE APLICADO (desde $($state.AppliedAt))"
        Write-Info "Backup: $($state.BackupDirectory)"
    }
    else {
        Write-Info 'Estado: original / patch nao aplicado'
    }
    if (Test-Path -LiteralPath $GameUserSettingsPath) {
        $lines = Get-Content -LiteralPath $GameUserSettingsPath | Where-Object {
            $_ -match '^sg\.(Resolution|AntiAliasing|Shadow|Reflection|PostProcess|Texture|Effects)Quality='
        }
        $lines | ForEach-Object { Write-Host "  $_" }
    }
}

function Show-Menu {
    Write-Host ''
    Write-Host 'MECCHA CHAMELEON - Lite/Performance Patch'
    Write-Host '1 - Aplicar modo Lite'
    Write-Host '2 - Restaurar ficheiros originais'
    Write-Host '3 - Ver estado'
    Write-Host '0 - Sair'
    $choice = Read-Host 'Opcao'
    switch ($choice) {
        '1' { Apply-LitePatch }
        '2' { Restore-Originals }
        '3' { Show-Status }
        '0' { return }
        default { Write-Info 'Opcao invalida.' }
    }
}

try {
    switch ($Action) {
        'Apply' { Apply-LitePatch }
        'Restore' { Restore-Originals }
        'Status' { Show-Status }
        default { Show-Menu }
    }
}
catch {
    Write-Host "[ERRO] $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
