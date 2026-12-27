# Instala los mods de D3LION para Stardew Valley y, si falta, SMAPI.
# - Instalador general: descarga la lista de mods y las últimas versiones, y deja elegir.
# - Instalador individual: si el ZIP trae el mod al lado, instala ese sin descargar nada más.
# Todas las descargas se comprueban con su SHA-256.
param(
    [string]$GamePath,
    [string]$Mods,          # sin preguntar: "todos" o los números o nombres separados por comas
    [switch]$SinAcceso,     # no crea el acceso directo
    [string]$Origen = 'https://github.com/d3lion/StardewMods/releases/latest/download'
)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$MinSmapi = [version]'4.1.0'
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

function Show-Banner([string]$Subtitle) {
    Write-Host @'

    ____  _____ __    ________  _   __
   / __ \|__  // /   /  _/ __ \/ | / /
  / / / / /_ </ /    / // / / /  |/ /
 / /_/ /___/ / /____/ // /_/ / /|  /
/_____//____/_____/___/\____/_/ |_/
'@ -ForegroundColor Cyan
    Write-Host "  $Subtitle`n" -ForegroundColor DarkCyan
}

function Test-Game([string]$Path) { $Path -and (Test-Path -LiteralPath (Join-Path $Path 'Stardew Valley.dll')) }

function Find-Game {
    $candidates = @()
    $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
    if ($steam) {
        $candidates += Join-Path $steam 'steamapps\common\Stardew Valley'
        $vdf = Join-Path $steam 'steamapps\libraryfolders.vdf'
        if (Test-Path -LiteralPath $vdf) {
            foreach ($m in Select-String -LiteralPath $vdf -Pattern '"path"\s+"(.+?)"') {
                $candidates += ($m.Matches[0].Groups[1].Value -replace '\\\\', '\') + '\steamapps\common\Stardew Valley'
            }
        }
    }
    foreach ($key in 'HKLM:\SOFTWARE\WOW6432Node\GOG.com\Games\1453375253', 'HKLM:\SOFTWARE\GOG.com\Games\1453375253') {
        $gog = (Get-ItemProperty $key -ErrorAction SilentlyContinue).PATH
        if ($gog) { $candidates += $gog }
    }
    foreach ($drive in [IO.DriveInfo]::GetDrives() | Where-Object { $_.DriveType -eq 'Fixed' -and $_.IsReady }) {
        foreach ($sub in 'Program Files (x86)\Steam\steamapps\common', 'SteamLibrary\steamapps\common', 'GOG Games',
                         'Program Files (x86)\GOG Galaxy\Games', 'Games', 'Juegos') {
            $candidates += "$($drive.Name)$sub\Stardew Valley"
        }
        $candidates += "$($drive.Name)XboxGames\Stardew Valley\Content"
    }
    return $candidates | Where-Object { Test-Game $_ } | Select-Object -First 1
}

function Select-Game {
    Write-Host 'No encuentro el juego. Elige su carpeta en la ventana que se abre.' -ForegroundColor Yellow
    Add-Type -AssemblyName System.Windows.Forms
    $dialog = New-Object System.Windows.Forms.FolderBrowserDialog
    $dialog.Description = 'Elige la carpeta donde está instalado Stardew Valley'
    if ($dialog.ShowDialog() -ne 'OK') { throw 'Instalación cancelada.' }
    if (-not (Test-Game $dialog.SelectedPath)) { throw "En esa carpeta no está el juego: $($dialog.SelectedPath)" }
    return $dialog.SelectedPath
}

function Save-File([string]$Url, [string]$Path, [string]$Name) {
    try { Invoke-WebRequest $Url -OutFile $Path -UseBasicParsing -Headers @{ 'User-Agent' = 'instalador-mods' } }
    catch { throw "No puedo descargar $Name. Revisa tu conexión y repite. ($($_.Exception.Message))" }
}

# Descarga un ZIP, comprueba su SHA-256 y lo extrae en $Destination.
function Expand-Download([string]$Url, [string]$Hash, [string]$Name, [string]$Destination) {
    Write-Host "Descargando $Name..."
    New-Item -ItemType Directory -Force $Destination | Out-Null
    $zip = "$Destination.zip"
    Save-File $Url $zip $Name
    if ((Get-FileHash -LiteralPath $zip).Hash -ne $Hash) { throw "La descarga de $Name está dañada. Vuelve a intentarlo." }
    Expand-Archive -LiteralPath $zip -DestinationPath $Destination
}

function Install-Smapi([string]$Game, [string]$Temp) {
    try { $release = Invoke-RestMethod 'https://api.github.com/repos/Pathoschild/SMAPI/releases/latest' -Headers @{ 'User-Agent' = 'instalador-mods' } }
    catch { throw "No puedo conectar con GitHub para descargar SMAPI. ($($_.Exception.Message))" }
    $asset = $release.assets | Where-Object { $_.name -match '^SMAPI-[\d.]+-installer\.zip$' } | Select-Object -First 1
    if (-not $asset -or -not $asset.digest) { throw 'No encuentro la descarga de SMAPI. Instálalo desde https://smapi.io y repite.' }
    Expand-Download $asset.browser_download_url ($asset.digest -replace '^sha256:') "SMAPI $($release.tag_name)" "$Temp\smapi"
    $exe = Get-ChildItem "$Temp\smapi" -Recurse -Filter 'SMAPI.Installer.exe' | Select-Object -First 1
    if (-not $exe) { throw 'La descarga no contiene el instalador de SMAPI. Instálalo desde https://smapi.io y repite.' }
    Write-Host 'Instalando SMAPI...'
    Start-Process $exe.FullName -ArgumentList "--install --game-path `"$Game`" --no-prompt" -Wait
    if (-not (Test-Path -LiteralPath "$Game\StardewModdingAPI.exe")) { throw 'SMAPI no se ha instalado. Hazlo desde https://smapi.io y repite.' }
}

function Read-Json([string]$Path) { Get-Content -LiteralPath $Path -Raw -Encoding UTF8 | ConvertFrom-Json }

# Carpetas de Mods donde está un mod, según su identificador: la carpeta puede tener un nombre antiguo.
function Find-Installed([string]$Game, [string]$UniqueId) {
    if (-not $UniqueId) { return }
    foreach ($folder in Get-ChildItem -LiteralPath "$Game\Mods" -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -notlike '.*' }) {
        $manifest = Join-Path $folder.FullName 'manifest.json'
        if (Test-Path -LiteralPath $manifest) { try { if ((Read-Json $manifest).UniqueID -eq $UniqueId) { $folder.FullName } } catch { } }
    }
}

function Get-InstalledVersion([string]$Game, $Mod) {
    foreach ($folder in @("$Game\Mods\$($Mod.id)") + @(Find-Installed $Game $Mod.unico)) {
        if ($folder -and (Test-Path -LiteralPath "$folder\manifest.json")) { try { return (Read-Json "$folder\manifest.json").Version } catch { } }
    }
}

# Muestra la lista y devuelve los mods elegidos.
function Select-Mods($List, [string]$Game, [string]$Answer) {
    Write-Host "`nMods disponibles:`n"
    for ($i = 0; $i -lt $List.Count; $i++) {
        $mod = $List[$i]
        $current = Get-InstalledVersion $Game $mod
        Write-Host "  [$($i + 1)] $($mod.nombre) $($mod.version)" -NoNewline -ForegroundColor White
        if (-not $current) { Write-Host '  (sin instalar)' -ForegroundColor DarkGray }
        elseif ([version]$current -lt [version]$mod.version) { Write-Host "  (tienes $current, hay actualización)" -ForegroundColor Yellow }
        elseif ([version]$current -gt [version]$mod.version) { Write-Host "  (tienes $current, más nueva)" -ForegroundColor DarkYellow }
        else { Write-Host '  (al día)' -ForegroundColor Green }
        Write-Host "      $($mod.descripcion)" -ForegroundColor Gray
    }
    Write-Host ''
    while ($true) {
        $text = if ($Answer) { $Answer } else { Read-Host 'Escribe los números separados por comas, o pulsa Intro para instalar todos' }
        if (-not $text.Trim() -or $text.Trim() -eq 'todos') { return $List }
        $chosen = @(); $wrong = @()
        foreach ($part in $text -split '[,\s]+' | Where-Object { $_ }) {
            $number = 0
            $mod = if ([int]::TryParse($part, [ref]$number)) { if ($number -ge 1 -and $number -le $List.Count) { $List[$number - 1] } }
                   else { $List | Where-Object { $_.id -eq $part } | Select-Object -First 1 }
            if ($mod) { if ($chosen -notcontains $mod) { $chosen += $mod } } else { $wrong += $part }
        }
        if (-not $wrong) { return $chosen }
        if ($Answer) { throw "No existe: $($wrong -join ', ')" }
        Write-Host "No existe: $($wrong -join ', '). Prueba otra vez." -ForegroundColor Yellow
    }
}

# Sustituye los archivos del mod y conserva config.json.
function Copy-Mod([string]$Source, [string]$Game, [string]$Id) {
    if (-not (Test-Path -LiteralPath "$Source\manifest.json")) { throw "El paquete de $Id está incompleto." }
    $target = "$Game\Mods\$Id"
    New-Item -ItemType Directory -Force $target | Out-Null
    # Si el mod ha cambiado de nombre, la carpeta antigua haría que SMAPI no cargase ninguna de las dos.
    # Se conserva tu configuración y la carpeta se aparta: SMAPI ignora las que empiezan por punto.
    foreach ($old in @(Find-Installed $Game (Read-Json "$Source\manifest.json").UniqueID) | Where-Object { $_ -and (Split-Path $_ -Leaf) -ne $Id }) {
        if ((Test-Path -LiteralPath "$old\config.json") -and -not (Test-Path -LiteralPath "$target\config.json")) { Copy-Item -LiteralPath "$old\config.json" $target }
        $name = ".$(Split-Path $old -Leaf)-antiguo"
        while (Test-Path -LiteralPath "$Game\Mods\$name") { $name += '-2' }
        Rename-Item -LiteralPath $old $name
        Write-Host "La versión anterior queda apartada en Mods\$name. Puedes borrarla." -ForegroundColor DarkGray
    }
    Copy-Item "$Source\*" $target -Recurse -Force
    Write-Host "Instalado: $((Read-Json "$target\manifest.json").Name) $((Read-Json "$target\manifest.json").Version)" -ForegroundColor Green
}

$temp = Join-Path ([IO.Path]::GetTempPath()) ('mods-d3lion-' + [guid]::NewGuid().ToString('N'))
try {
    # El ZIP de un mod suelto lo trae en una carpeta junto a este script.
    $bundled = @(Get-ChildItem -LiteralPath $PSScriptRoot -Directory | Where-Object { Get-ChildItem -LiteralPath $_.FullName -Filter '*.dll' })
    if ($bundled) { Show-Banner "Instalador de $((Read-Json "$($bundled[0].FullName)\manifest.json").Name)" }
    else { Show-Banner 'Mods para Stardew Valley' }

    if ($GamePath) {
        if (-not (Test-Game $GamePath)) { throw "En esa carpeta no está el juego: $GamePath" }
        $game = $GamePath
    }
    else {
        $game = Find-Game
        if (-not $game) { $game = Select-Game }
    }
    $game = $game.TrimEnd('\')
    Write-Host "Juego: $game"

    $running = Get-Process 'Stardew Valley', 'StardewModdingAPI' -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -and (Split-Path $_.Path) -eq $game }
    if ($running) { throw 'El juego está abierto. Guarda, ciérralo y vuelve a abrir el instalador.' }

    # Se elige y se descarga todo antes de tocar la carpeta del juego.
    New-Item -ItemType Directory -Force $temp | Out-Null
    $install = @()
    if ($bundled) { foreach ($folder in $bundled) { $install += [pscustomobject]@{ Id = $folder.Name; Source = $folder.FullName } } }
    else {
        Save-File "$Origen/mods.json" "$temp\mods.json" 'la lista de mods'
        $list = @((Read-Json "$temp\mods.json").mods)
        foreach ($mod in @(Select-Mods $list $game $Mods)) {
            Expand-Download "$Origen/$($mod.archivo)" $mod.sha256 "$($mod.nombre) $($mod.version)" "$temp\$($mod.id)"
            $dll = Get-ChildItem "$temp\$($mod.id)" -Recurse -Filter "$($mod.id).dll" | Select-Object -First 1
            if (-not $dll) { throw "La descarga de $($mod.nombre) no contiene el mod." }
            $install += [pscustomobject]@{ Id = $mod.id; Source = $dll.DirectoryName }
        }
    }

    $smapi = "$game\StardewModdingAPI.dll"
    $installed = $null
    if (Test-Path -LiteralPath $smapi) { $installed = [version](Get-Item -LiteralPath $smapi).VersionInfo.FileVersion }
    if (-not $installed -or $installed -lt $MinSmapi) {
        Write-Host "Falta SMAPI $MinSmapi o posterior, el cargador de mods. Lo instalo." -ForegroundColor Yellow
        Install-Smapi $game $temp
    }
    else { Write-Host "SMAPI: ya instalado ($installed)" }

    foreach ($mod in $install) { Copy-Mod $mod.Source $game $mod.Id }

    if (-not $SinAcceso) {
        $link = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Stardew Valley (con mods).lnk'
        $shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut($link)
        $shortcut.TargetPath = "$game\StardewModdingAPI.exe"
        $shortcut.WorkingDirectory = $game
        $shortcut.IconLocation = "$game\Stardew Valley.exe,0"
        $shortcut.Save()
        Write-Host "Acceso directo: $link"
    }

    # Con Control inteligente de aplicaciones activado (1), Windows puede bloquear las DLL por no estar firmadas.
    $sac = (Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\CI\Policy' -ErrorAction SilentlyContinue).VerifiedAndReputablePolicyState
    if ($sac -eq 1) {
        Write-Host "`nArchivos instalados, pero Windows puede impedir que los mods se carguen." -ForegroundColor Yellow
        Write-Host 'Tienes activado Control inteligente de aplicaciones y los mods no están firmados.'
        Write-Host 'Si no aparecen en el juego, míralo en Seguridad de Windows > Control de aplicaciones y navegador.'
        exit 0
    }

    Write-Host "`n¡Listo! Abre «Stardew Valley (con mods)» o StardewModdingAPI.exe." -ForegroundColor Green
    exit 0
}
catch {
    Write-Host "`n$($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
finally { Remove-Item -LiteralPath $temp -Recurse -Force -ErrorAction SilentlyContinue }
