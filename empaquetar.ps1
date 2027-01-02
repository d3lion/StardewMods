# Compila los mods y deja en dist\ lo que se sube a cada publicación de GitHub:
#   <Mod>-<versión>.zip       cada mod con su instalador individual
#   StardewMods-Instalador.zip  el instalador general
#   mods.json                 la lista que lee el instalador general
# También actualiza actualizaciones.json, con el que SMAPI avisa de versiones nuevas.
$ErrorActionPreference = 'Stop'
$projects = 'StardewBlocNotas', 'StardewMovil', 'StardewTrasplante', 'StardewSilbido', 'BiggerBackpack', 'StardewArmario', 'StardewCocina', 'StardewPermiso', 'StardewRiego', 'StardewAscensor'
$dist = "$PSScriptRoot\dist"
$stage = "$dist\preparacion"
$page = 'https://github.com/d3lion/StardewMods/releases/latest'
if (Test-Path $dist) { Remove-Item $dist -Recurse -Force }

# tar y no Compress-Archive: este guarda rutas con "\" que fallan fuera de Windows.
function New-Zip([string]$Name) {
    & "$env:SystemRoot\System32\tar.exe" -a -c -f "$dist\$Name.zip" -C $stage $Name
    if ($LASTEXITCODE) { throw "No se ha podido crear $Name.zip" }
}
function Add-Installer([string]$Name) {
    New-Item -ItemType Directory "$stage\$Name\archivos" | Out-Null
    Copy-Item "$PSScriptRoot\instalador\Instalar.bat" "$stage\$Name"
    Copy-Item "$PSScriptRoot\instalador\instalar.ps1" "$stage\$Name\archivos"
}

$mods = @(); $updates = [ordered]@{}
foreach ($id in $projects) {
    $folder = "$PSScriptRoot\$id"
    $manifest = Get-Content "$folder\manifest.json" -Raw -Encoding UTF8 | ConvertFrom-Json
    dotnet build $folder -c Release -nologo -v q -p:EnableModDeploy=false
    if ($LASTEXITCODE) { throw "La compilación de $id ha fallado." }

    $name = "$id-$($manifest.Version)"
    Add-Installer $name
    $target = New-Item -ItemType Directory "$stage\$name\archivos\$id"
    Copy-Item "$folder\manifest.json", "$folder\bin\Release\net6.0\$id.dll" $target
    if (Test-Path "$folder\assets") { Copy-Item "$folder\assets" $target -Recurse }
    New-Zip $name

    $mods += [ordered]@{
        id = $id; unico = $manifest.UniqueID; nombre = $manifest.Name; version = $manifest.Version; descripcion = $manifest.Description
        archivo = "$name.zip"; sha256 = (Get-FileHash "$dist\$name.zip").Hash
    }
    $updates[$manifest.UniqueID] = [ordered]@{ Name = $manifest.Name; ModPageUrl = $page; Versions = @([ordered]@{ Version = $manifest.Version }) }
}
Add-Installer 'StardewMods-Instalador'
New-Zip 'StardewMods-Instalador'

$utf8 = New-Object Text.UTF8Encoding $false
# Con la huella del instalador, uno antiguo sabe que tiene que actualizarse.
$installer = [ordered]@{
    archivo = 'StardewMods-Instalador.zip'; sha256 = (Get-FileHash "$dist\StardewMods-Instalador.zip").Hash
    script = (Get-FileHash "$PSScriptRoot\instalador\instalar.ps1").Hash
}
[IO.File]::WriteAllText("$dist\mods.json", (ConvertTo-Json ([ordered]@{ instalador = $installer; mods = $mods }) -Depth 5), $utf8)
[IO.File]::WriteAllText("$PSScriptRoot\actualizaciones.json", (ConvertTo-Json ([ordered]@{ Format = '1.0.0'; Mods = $updates }) -Depth 6), $utf8)
Remove-Item $stage -Recurse -Force
Get-ChildItem $dist
