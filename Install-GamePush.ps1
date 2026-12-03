param(
    [int]$ProjectId = 0,
    [ValidatePattern('^[A-Za-z0-9_-]*$')]
    [string]$PublicToken = ''
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$destination = Join-Path $root 'Assets/Plugins/GamePush'
$archive = 'https://github.com/GamePushService/GamePush-Unity-plugin/releases/download/v2.02.1/PluginOnly.v2.02.1.unitypackage'
$hash = '77B3CB3646A8CB26D1BBBC25580CC104DA177BA310A46C0A8279F9B47FCC58B6'

if (($ProjectId -gt 0) -ne ($PublicToken.Length -gt 0)) {
    throw 'Set both the GamePush Project ID and Public Token.'
}

$installed = Test-Path (Join-Path $destination 'Runtime/Modules/GP_Init.cs')
if (!$installed) {
    $cache = Join-Path $root 'Library/GamePushInstaller'
    New-Item -ItemType Directory -Force $cache | Out-Null
    $package = Join-Path $cache 'plugin.unitypackage'
    Invoke-WebRequest $archive -OutFile $package
    if ((Get-FileHash $package).Hash -ne $hash) { throw 'Unexpected SDK checksum.' }
    & tar -xf $package -C $cache
    if ($LASTEXITCODE) { throw 'SDK extraction failed.' }

    foreach ($entry in Get-ChildItem $cache -Recurse -Filter pathname) {
        $path = (Get-Content $entry.FullName -Raw).Trim()
        if ($path -notmatch '^Assets/Plugins/GamePush(?:/|$)') { continue }
        $target = [IO.Path]::GetFullPath((Join-Path $root $path))
        if ($target -ne $destination -and !$target.StartsWith($destination + [IO.Path]::DirectorySeparatorChar, 'OrdinalIgnoreCase')) {
            throw 'Invalid SDK asset path.'
        }
        $asset = Join-Path $entry.DirectoryName 'asset'
        if (Test-Path $asset) {
            New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
            Copy-Item $asset $target -Force
        } else {
            New-Item -ItemType Directory -Force $target | Out-Null
        }
        $meta = Join-Path $entry.DirectoryName 'asset.meta'
        if (Test-Path $meta) { Copy-Item $meta "$target.meta" -Force }
    }
}

$jsonConfig = Join-Path $destination 'Data/EditorSaves.json'
$config = Get-Content $jsonConfig -Raw | ConvertFrom-Json
if ($installed -and !$PSBoundParameters.ContainsKey('ProjectId') -and !$PSBoundParameters.ContainsKey('PublicToken')) {
    $ProjectId = $config.id
    $PublicToken = $config.token
}

$jsConfig = Join-Path $destination 'JS/_dataFields.jspre'
@"
const dataProjectId = '$ProjectId';
const dataPublicToken = '$PublicToken';
const showPreloaderAd = 'False';
const gpFullLogs = false;
"@ | Set-Content $jsConfig

$config.id = $ProjectId
$config.token = $PublicToken
$config.waitPluginReady = $false
$config.adsStubs = $false
$config.paymentsStubs = $false
$config.nativeDebugConsole = $false
$config | ConvertTo-Json -Compress | Set-Content $jsonConfig

$sharp = Join-Path $destination 'Data/ProjectData.cs'
$content = Get-Content $sharp -Raw
$content = $content -replace 'ID = "[^"]*"', ('ID = "{0}"' -f $ProjectId)
$content = $content -replace 'TOKEN = "[^"]*"', ('TOKEN = "{0}"' -f $PublicToken)
$content = $content -replace '(WAIT_PLAGIN_READY|ADS_STUBS|PAYMENTS_STUBS|NATIVE_DEBUG_CONSOLE) = true', '$1 = false'
Set-Content $sharp $content

$boot = Join-Path $destination 'JS/_gpInit.jspre'
$content = Get-Content $boot -Raw
if (!$content.Contains('function initializeReactionGamePush')) {
    $content = $content.Replace('setTimeout(() => {', 'setTimeout(function initializeReactionGamePush() {')
    $content = $content.Replace("    if ('GamePushUnity' in window) return;", "    if ('GamePushUnity' in window || !dataPublicToken || dataProjectId === '0') return;")
    $content = $content.Replace("            if (typeof window.onGPError === 'function') window.onGPError();", @'
            if (typeof window.onGPError === 'function') window.onGPError();
            if (navigator.onLine) {
                setTimeout(initializeReactionGamePush, 15000);
            } else {
                window.addEventListener('online', initializeReactionGamePush, { once: true });
            }
'@)
    Set-Content $boot $content
}
