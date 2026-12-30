#Requires -Version 7.2
# Standalone checks for 00.00-deploy-smartdocs.ps1: throws on the first failure. The build, the Azure CLI and
# the App Service are simulated, so nothing is built and nothing outside a temporary folder is touched.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = Join-Path ([IO.Path]::GetTempPath()) "deploy-check-$([guid]::NewGuid().ToString('N'))"
$web = Join-Path $root 'src\Diginsight.SmartDocs.Web'
$script = Join-Path $root 'devops\scripts\00.00-deploy-smartdocs.ps1'
$state = @{}

function Assert([bool]$Condition, [string]$Message) { if (-not $Condition) { throw "FAIL: $Message" } }
function Assert-Fails([scriptblock]$Action, [string]$Pattern) {
    try { & $Action 6>$null | Out-Null } catch { Assert ($_.Exception.Message -match $Pattern) "expected '$Pattern', got '$($_.Exception.Message)'"; return }
    throw "FAIL: expected a failure matching '$Pattern'"
}
function Put([string]$Path, [string]$Text) {
    [void](New-Item -ItemType Directory -Force -Path (Split-Path (Join-Path $root $Path)))
    [IO.File]::WriteAllText((Join-Path $root $Path), $Text)
}
function Save-Settings([string]$Name, $Value) { Put "src\Diginsight.SmartDocs.Web\appsettings.$Name.json" ($Value | ConvertTo-Json -Depth 10) }
function Reset { $script:state = @{ Calls = [Collections.Generic.List[string]]::new(); Marker = 'ready'; Deployed = 4; Health = 200; Start = 200; StartBody = 'SmartDocs'; Kind = 'app'; Poll = '/api/deployments/latest'; Tag = ''; Package = $null } }
function Read-Package([string]$Zip) {
    $files = @{}
    $archive = [IO.Compression.ZipFile]::OpenRead($Zip)
    try { foreach ($e in $archive.Entries) { $r = [IO.StreamReader]::new($e.Open()); $files[$e.FullName.Replace('\', '/')] = $r.ReadToEnd(); $r.Dispose() } } finally { $archive.Dispose() }
    $files
}

function dotnet {
    $state.Calls.Add('build')
    $out = $args[[Array]::IndexOf($args, '-o') + 1]
    [void](New-Item -ItemType Directory -Force -Path "$out\wwwroot\_framework")
    foreach ($f in 'Diginsight.SmartDocs.Web.exe', 'web.config', 'appsettings.json', 'appsettings.local.json', 'appsettings.other.json') { 'x' | Set-Content "$out\$f" }
    'x' | Set-Content "$out\wwwroot\_framework\app.wasm"
    [IO.File]::WriteAllBytes("$out\wwwroot\_framework\app.wasm.br", [byte[]]@())
    '{"Endpoints":[{"AssetFile":"_framework/app.wasm"},{"AssetFile":"_framework/app.wasm.br"}]}' | Set-Content "$out\Diginsight.SmartDocs.Web.staticwebassets.endpoints.json"
    $global:LASTEXITCODE = 0
}
function az {
    $command = $args -join ' '
    $state.Calls.Add("az $command")
    $global:LASTEXITCODE = 0
    if ($command -match '^account show') { 'current-subscription' }
    elseif ($command -match '^account get-access-token') { 'token' }
    elseif ($command -match '^webapp (show|list)') {
        $app = @{ name = 'contoso-docs'; reserved = $false; kind = $state.Kind; resourceGroup = 'rg'; defaultHostName = 'contoso-docs.azurewebsites.net'; enabledHostNames = @('contoso-docs.azurewebsites.net', 'contoso-docs.scm.azurewebsites.net') }
        if ($Matches[1] -eq 'list') { ConvertTo-Json @($app) -Compress } else { $app | ConvertTo-Json -Compress }
    }
    elseif ($command -match '^storage blob exists') { "$($state.Marker -and $command -match '--name \.smartdocs/')".ToLowerInvariant() }
    elseif ($command -match '^storage blob download') { "{`"state`":`"$($state.Marker)`"}" | Set-Content $args[[Array]::IndexOf($args, '--file') + 1] }
}
function Invoke-WebRequest {
    param($Uri, $Method, $Headers, $InFile, $ContentType, $TimeoutSec, $MaximumRedirection, [switch]$SkipHttpErrorCheck)
    $state.Calls.Add("http $Uri")
    if ("$Uri" -match '^https://contoso-docs\.scm\.azurewebsites\.net/api/zipdeploy\?isAsync=true&deployer=(.+)$') {
        $state.Tag = $Matches[1]; $state.Package = Read-Package $InFile
        return [pscustomobject]@{ StatusCode = 202; Headers = @{ Location = $state.Poll } }
    }
    if ("$Uri" -like '*/_nav/version') { return [pscustomobject]@{ StatusCode = $state.Health; Content = '{"version":1}' } }
    [pscustomobject]@{ StatusCode = $state.Start; Content = $state.StartBody }
}
function Invoke-RestMethod {
    param($Uri, $Headers, $TimeoutSec, $MaximumRedirection)
    Assert ($Headers.Authorization -eq 'Bearer token') 'following the deployment needs the sign-in token'
    [pscustomobject]@{ deployer = $state.Tag; complete = $true; status = $state.Deployed; status_text = 'simulated'; id = 'one' }
}
function Start-Sleep { }
function Deploy([string]$Name = 'contoso', [hashtable]$More = @{}) { & $script -Environment $Name -Confirm:$false @More 6>$null 3>$null }

try {
    [void](New-Item -ItemType Directory -Force -Path (Split-Path $script), $web)
    Copy-Item (Join-Path $PSScriptRoot '..\00.00-deploy-smartdocs.ps1') $script
    foreach ($f in 'index.md', 'metadata.yml', 'guide/setup.md', 'guide/images/a.png', 'guide/_drafts/idea.md', '_evidence/private.md', '.smartdocs/render/x.render', 'guide/node_modules/x.md', 'docs/skipped.md', 'guide/notes.tmp') { Put "docs-source/$f" 'text' }
    $folder = @{ Source = 'FileSystem'; RouteBase = '/'; FileSystem = @{ RootPath = '../../docs-source'; WatchForChanges = $true } }
    $blob = @{ Id = 'b'; Source = 'Blob'; Blob = @{ AccountUri = 'https://contosostore.blob.core.windows.net'; ContainerName = 'docs' } }
    $target = @{ WebAppName = 'contoso-docs'; ResourceGroup = 'rg'; SubscriptionId = 'sub' }
    Save-Settings 'contoso' @{ Site = @{ Title = 'Contoso'; Spaces = @($folder) }; Deployment = $target }
    Save-Settings 'stored' @{ Site = @{ Spaces = @($blob) }; Deployment = @{ WebAppName = 'contoso-docs' } }
    Save-Settings 'untargeted' @{ Site = @{ Spaces = @($folder) } }

    Reset
    $plan = & $script -Environment contoso -PlanOnly
    Assert ($plan.WebAppName -eq 'contoso-docs' -and $plan.Runtime -eq 'win-x64' -and $plan.Content -eq 'folder docs-source') 'the plan names the target, the runtime and the content'
    & $script -Environment contoso -WhatIf 6>$null
    Assert ($state.Calls.Count -eq 0) 'a plan or a preview builds nothing and contacts nobody'
    Assert-Fails { & $script -Environment nowhere -PlanOnly } "no settings file for 'nowhere'"
    Assert-Fails { & $script -Environment untargeted -PlanOnly } 'Deployment:WebAppName'

    Reset
    Deploy
    $files = $state.Package
    $expected = 'content/0/index.md', 'content/0/metadata.yml', 'content/0/guide/setup.md', 'content/0/guide/images/a.png', 'content/0/guide/_drafts/idea.md'
    Assert (-not (Compare-Object $expected @($files.Keys | Where-Object { $_ -like 'content/*' }))) 'only the content a site needs is packaged'
    Assert (-not (Compare-Object 'appsettings.json', 'appsettings.contoso.json' @($files.Keys | Where-Object { $_ -like 'appsettings*' }))) 'no other settings file is packaged'
    $packaged = $files['appsettings.contoso.json'] | ConvertFrom-Json -AsHashtable
    $space = $packaged['Site']['Spaces'][0]
    Assert (-not $packaged.Contains('Deployment')) 'the deployment target stays out of the package'
    Assert ($space['FileSystem']['RootPath'] -eq 'content/0' -and -not $space['FileSystem']['WatchForChanges'] -and $space['Search']['ImmutableFileSystem'] -and $space['RouteBase'] -eq '/') 'the packaged settings point to the packaged content'
    Assert ($packaged['Site']['InvalidateApiKey'].Length -eq 48) 'the refresh address is closed'
    Assert (-not $files.Contains('wwwroot/_framework/app.wasm.br') -and $files['Diginsight.SmartDocs.Web.staticwebassets.endpoints.json'] -notmatch '\.br') 'empty compressed files are removed'
    $order = @($state.Calls | ForEach-Object { switch -Wildcard ($_) { 'build' { 'build' } 'az webapp config*' { 'configure' } '*zipdeploy*' { 'upload' } '*/_nav/version' { 'check' } } } | Select-Object -Unique)
    Assert (($order -join ',') -eq 'build,configure,upload,check') "unexpected order: $($order -join ',')"
    Assert (@($state.Calls -match 'AppsettingsEnvironmentName=contoso').Count -eq 1) 'the App Service is told its environment'
    Assert ((Get-Content (Join-Path $web 'appsettings.contoso.json') -Raw) -match 'docs-source') 'your own settings file is left alone'

    Reset
    Deploy 'stored'
    Assert (-not @($state.Package.Keys -like 'content/*').Count -and $state.Package['appsettings.stored.json'] -notmatch 'InvalidateApiKey') 'a space in storage is not packaged and keeps its own key handling'
    foreach ($case in @{ Marker = 'publishing'; Expect = "is 'publishing', not 'ready'" }, @{ Marker = ''; Expect = 'has no publication' }) {
        Reset; $state.Marker = $case.Marker
        Assert-Fails { Deploy 'stored' } $case.Expect
        Assert (-not @($state.Calls -match '^build|webapp config|zipdeploy').Count) 'unpublished content stops the deployment before anything changes'
    }

    foreach ($case in @(
            @{ Set = 'Kind'; To = 'app,linux'; Expect = 'code on Windows' }, @{ Set = 'Deployed'; To = 3; Expect = 'The deployment failed' },
            @{ Set = 'Poll'; To = 'https://elsewhere.example/api/deployments/latest'; Expect = 'token will not be sent' },
            @{ Set = 'Health'; To = 500; Expect = "doesn't start \(HTTP 500" }, @{ Set = 'Start'; To = 503; Expect = 'start page answers HTTP 503' })) {
        Reset; $state[$case.Set] = $case.To
        Assert-Fails { Deploy } $case.Expect
    }
    Reset; $state.Start = 401; $state.StartBody = '<a href="/_auth/signin?returnUrl=%2F">'
    Deploy

    Reset
    Deploy 'contoso' @{ PackageOnly = $true }
    Assert ((Test-Path (Join-Path $root 'artifacts\deploy\contoso\smartdocs.zip')) -and -not @($state.Calls -match '^az|^http').Count) 'a package can be built without Azure'
    'PASS: 00.00-deploy-smartdocs.ps1'
}
finally { Remove-Item -LiteralPath $root -Recurse -Force }
