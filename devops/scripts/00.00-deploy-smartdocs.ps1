#Requires -Version 7.2
<#
.SYNOPSIS
Builds SmartDocs together with your Markdown folders and deploys it to an Azure App Service.

.DESCRIPTION
Reads appsettings.<Environment>.json, the file you also use to render the site on your computer. Then it:

1. builds the web application as a self-contained Windows application;
2. adds the folder of each FileSystem space, so the site needs no storage account;
3. uploads the package to the App Service named under Deployment, and waits until it's in place;
4. checks that the site answers.

A Blob space isn't added. Its content must be published already: the script reads the publication
marker in the container, and stops before it changes the App Service if the content isn't ready.

The package holds the base settings and this environment's file without its Deployment section.
Other appsettings files stay on your computer.

Uses your Azure CLI sign-in, never a password or a key. Doesn't create Azure resources or grant
roles. A failed deployment isn't rolled back.

.PARAMETER Environment
Name of the environment: the <Environment> part of appsettings.<Environment>.json.

.PARAMETER ConfigurationFolder
Folder that holds the settings file. Defaults to src\Diginsight.SmartDocs.Web. Use another folder to
keep the file out of a public repository. Relative content folders always start at the web project,
as they do when you run the site.

.PARAMETER RuntimeIdentifier
win-x64 or win-x86. Defaults to Deployment:RuntimeIdentifier, then win-x64. The script sets the
App Service to match.

.PARAMETER SubscriptionId
Defaults to Deployment:SubscriptionId, then to the current subscription of the Azure CLI.

.PARAMETER ResourceGroup
Defaults to Deployment:ResourceGroup. Without one, the script looks for the app in the subscription.

.PARAMETER PlanOnly
Shows what would be deployed, and where. Builds nothing and doesn't contact Azure.

.PARAMETER PackageOnly
Builds the package and keeps it as artifacts\deploy\<Environment>\smartdocs.zip. Doesn't contact Azure.
The package contains your settings, so don't share it.

.PARAMETER DeploymentTimeoutMinutes
How long to wait for the uploaded package to be in place.

.EXAMPLE
.\devops\scripts\00.00-deploy-smartdocs.ps1 -Environment contoso -PlanOnly

.EXAMPLE
.\devops\scripts\00.00-deploy-smartdocs.ps1 -Environment contoso

.NOTES
Needs the .NET SDK named in global.json and, to deploy, the Azure CLI, signed in with an account that
may change the App Service. The App Service must exist, and run code on Windows.
#>
[CmdletBinding(SupportsShouldProcess, ConfirmImpact = 'High')]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^[A-Za-z0-9][A-Za-z0-9._-]*$')]
    [string]$Environment,
    [string]$ConfigurationFolder,
    [ValidateSet('win-x64', 'win-x86')]
    [string]$RuntimeIdentifier,
    [string]$SubscriptionId,
    [string]$ResourceGroup,
    [switch]$PlanOnly,
    [switch]$PackageOnly,
    [ValidateRange(1, 120)]
    [int]$DeploymentTimeoutMinutes = 15
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$repository = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$webFolder = Join-Path $repository 'src\Diginsight.SmartDocs.Web'

# What the menu never shows isn't deployed either. The same names stay out of a publication to storage.
$rootFolders = @('src', 'deploy', 'docs', 'scripts', 'readme_files', '99.00-temp')
$buildFolders = @('bin', 'obj', 'node_modules')
$clutter = @('~$*', '*.tmp', '*.bak', '*.lnk', 'desktop.ini', 'Thumbs.db')

function Get-Value($Map, [string]$Name) {
    # The comma keeps a list with one entry a list.
    if ($Map -is [Collections.IDictionary] -and $Map.Contains($Name)) { , $Map[$Name] }
}

function Get-ShortPath([string]$Path) {
    $relative = [IO.Path]::GetRelativePath($repository, $Path)
    if ($relative.StartsWith('..') -or [IO.Path]::IsPathRooted($relative)) { $Path } else { $relative }
}

function Get-Space($Entry, [int]$Index) {
    $source = [string](Get-Value $Entry 'Source')
    if ($source -eq 'FileSystem') {
        $root = [string](Get-Value (Get-Value $Entry 'FileSystem') 'RootPath')
        if (-not $root) { throw "Site:Spaces:$Index has no FileSystem:RootPath." }
        $folder = [IO.Path]::GetFullPath($root, $webFolder)
        if (-not (Test-Path -LiteralPath $folder -PathType Container)) { throw "The folder of Site:Spaces:$Index doesn't exist: '$folder'." }
        return [pscustomobject]@{ Index = $Index; Source = $source; Folder = $folder; Account = ''; Container = ''; Label = "folder $(Get-ShortPath $folder)" }
    }
    if ($source -eq 'Blob' -or -not $source) {
        $blob = Get-Value $Entry 'Blob'
        $container = [string](Get-Value $blob 'ContainerName')
        if ([string](Get-Value $blob 'AccountUri') -notmatch '^https://(?<Account>[a-z0-9]{3,24})\.blob\.[a-z0-9.-]+/?$' -or -not $container) {
            throw "Site:Spaces:$Index needs Blob:AccountUri and Blob:ContainerName."
        }
        return [pscustomobject]@{ Index = $Index; Source = 'Blob'; Folder = ''; Account = $Matches.Account; Container = $container; Label = "container $container" }
    }
    throw "Site:Spaces:$Index has the unknown source '$source'."
}

function Copy-Content([string]$Source, [string]$Target) {
    $markdown = 0
    $files = 0
    $pending = [Collections.Generic.Stack[string]]::new()
    $pending.Push('')
    while ($pending.Count) {
        $relative = $pending.Pop()
        [void](New-Item -ItemType Directory -Path ([IO.Path]::Combine($Target, $relative)) -Force)
        foreach ($entry in Get-ChildItem -LiteralPath ([IO.Path]::Combine($Source, $relative)) -Force) {
            $name = $entry.Name
            if ($name.StartsWith('.') -or ($entry.Attributes -band [IO.FileAttributes]::Hidden) -or (-not $relative -and $name.StartsWith('_'))) { continue }
            if ($entry.PSIsContainer) {
                if ($name -in $buildFolders -or (-not $relative -and $name -in $rootFolders) -or $entry.LinkType) { continue }
                $pending.Push([IO.Path]::Combine($relative, $name))
                continue
            }
            if (@($clutter | Where-Object { $name -like $_ }).Count) { continue }
            Copy-Item -LiteralPath $entry.FullName -Destination ([IO.Path]::Combine($Target, $relative, $name))
            $files++
            if ($entry.Extension -eq '.md') { $markdown++ }
        }
    }
    [pscustomobject]@{ Files = $files; Markdown = $markdown }
}

function Repair-BrotliAsset([string]$Publish) {
    # Some builds leave empty .br files behind. A browser that asks for one gets a broken page.
    $wwwroot = Join-Path $Publish 'wwwroot'
    $framework = Join-Path $wwwroot '_framework'
    if (-not (Test-Path -LiteralPath $framework -PathType Container)) { throw 'The build has no browser files. Nothing was deployed.' }
    $broken = @(Get-ChildItem -LiteralPath $framework -File -Recurse -Filter '*.br' | Where-Object Length -eq 0)
    if ($broken.Count) {
        $manifestPath = Join-Path $Publish 'Diginsight.SmartDocs.Web.staticwebassets.endpoints.json'
        $manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json -AsHashtable
        $names = @($broken | ForEach-Object { [IO.Path]::GetRelativePath($wwwroot, $_.FullName).Replace('\', '/') })
        $manifest['Endpoints'] = @($manifest['Endpoints'] | Where-Object { $_['AssetFile'] -notin $names })
        $manifest | ConvertTo-Json -Depth 100 -Compress | Set-Content -LiteralPath $manifestPath -Encoding utf8NoBOM
        $broken | Remove-Item -Force
        Write-Warning "Removed $($broken.Count) empty compressed file(s) from the build."
    }
    $empty = @(Get-ChildItem -LiteralPath $framework -File -Recurse | Where-Object Length -eq 0)
    if ($empty.Count) { throw "The build contains empty browser files: $($empty.Name -join ', '). Nothing was deployed." }
}

function Invoke-AzureCli([string[]]$Arguments, [string]$Failure) {
    $output = & az @Arguments --only-show-errors 2>&1
    if ($LASTEXITCODE -ne 0) { throw "$Failure`n$(($output | Out-String).Trim())" }
    ($output | Where-Object { $_ -isnot [Management.Automation.ErrorRecord] }) -join "`n"
}

function Resolve-App {
    if ($ResourceGroup) {
        $app = Invoke-AzureCli @('webapp', 'show', '--name', $webAppName, '--resource-group', $ResourceGroup, '--subscription', $SubscriptionId, '-o', 'json') "Could not read the App Service '$webAppName'." | ConvertFrom-Json -AsHashtable
    }
    else {
        $found = @(Invoke-AzureCli @('webapp', 'list', '--subscription', $SubscriptionId, '--query', "[?name=='$webAppName']", '-o', 'json') 'Could not list the App Services.' | ConvertFrom-Json -AsHashtable)
        if ($found.Count -ne 1) { throw "Found $($found.Count) App Services named '$webAppName' in the subscription. Set Deployment:ResourceGroup, or check Deployment:SubscriptionId." }
        $app = $found[0]
    }
    if ($app -isnot [Collections.IDictionary] -or $app['name'] -ne $webAppName -or $app['reserved'] -ne $false -or $app['kind'] -match 'linux|container|functionapp') {
        throw "'$webAppName' must be an App Service that runs code on Windows."
    }
    if ($app['defaultHostName'] -notmatch '^[A-Za-z0-9.-]+\.azurewebsites\.net$') { throw 'The App Service has an unexpected default address.' }
    $app
}

function Assert-Published($Space) {
    $file = Join-Path $working "marker-$($Space.Index).json"
    foreach ($name in '.smartdocs/revision.json', '_smartdocs/revision.json') {
        $scope = @('--account-name', $Space.Account, '--container-name', $Space.Container, '--name', $name, '--auth-mode', 'login', '--subscription', $SubscriptionId)
        $exists = Invoke-AzureCli (@('storage', 'blob', 'exists') + $scope + @('--query', 'exists', '-o', 'tsv')) "Could not read the container of Site:Spaces:$($Space.Index)."
        if ($exists.Trim() -ne 'true') { continue }
        [void](Invoke-AzureCli (@('storage', 'blob', 'download') + $scope + @('--file', $file, '--overwrite', 'true', '-o', 'none')) "Could not read the publication marker of Site:Spaces:$($Space.Index).")
        $state = Get-Value (Get-Content -LiteralPath $file -Raw | ConvertFrom-Json -AsHashtable) 'state'
        if ($state -eq 'ready') { Write-Host "  Site:Spaces:$($Space.Index) is published."; return }
        throw "The publication of Site:Spaces:$($Space.Index) is '$state', not 'ready'. Publish its content again. The App Service wasn't changed."
    }
    throw "Site:Spaces:$($Space.Index) has no publication. Publish its content first. The App Service wasn't changed."
}

function Send-Package($App, [string]$Zip) {
    $deployHosts = @($App['enabledHostNames'] | Where-Object { $_ -match '^[A-Za-z0-9.-]+\.scm\.(?:[A-Za-z0-9-]+\.)?azurewebsites\.net$' })
    if ($deployHosts.Count -ne 1) { throw 'Could not find the deployment address of the App Service.' }
    $deployBase = [Uri]"https://$($deployHosts[0])"
    $scope = @('--name', $webAppName, '--resource-group', [string]$App['resourceGroup'], '--subscription', $SubscriptionId)
    $token = (Invoke-AzureCli @('account', 'get-access-token', '--subscription', $SubscriptionId, '--resource', 'https://management.azure.com/', '--query', 'accessToken', '-o', 'tsv') 'Could not sign in to the App Service.').Trim()
    if (-not $token) { throw 'The Azure CLI returned an empty token.' }

    [void](Invoke-AzureCli (@('webapp', 'config', 'appsettings', 'set') + $scope + @('--settings',
        "AppsettingsEnvironmentName=$Environment", 'ASPNETCORE_ENVIRONMENT=Production',
        'Site__MetricsSnapshotPath=D:\home\data\nav-metrics-snapshot.json',
        'SCM_DO_BUILD_DURING_DEPLOYMENT=false', 'WEBSITE_ENABLE_SYNC_UPDATE_SITE=1', '-o', 'none')) 'Could not update the application settings.')
    $use32 = if ($RuntimeIdentifier -eq 'win-x86') { 'true' } else { 'false' }
    [void](Invoke-AzureCli (@('webapp', 'config', 'set') + $scope + @('--use-32bit-worker-process', $use32, '--net-framework-version', 'v4.0', '-o', 'none')) "Could not set the App Service to $RuntimeIdentifier. The Free and Shared tiers run win-x86 only.")

    # The tag tells this deployment apart from any other one that is running or was running before.
    $headers = @{ Authorization = "Bearer $token" }
    $tag = "SmartDocs-$([guid]::NewGuid().ToString('N'))"
    $response = Invoke-WebRequest -Uri "$($deployBase.AbsoluteUri.TrimEnd('/'))/api/zipdeploy?isAsync=true&deployer=$tag" `
        -Method Post -Headers $headers -InFile $Zip -ContentType 'application/octet-stream' -TimeoutSec 900 -MaximumRedirection 0
    $location = @($response.Headers['Location']) | Select-Object -First 1
    if (-not $location) { throw 'The package was uploaded, but the App Service gave no address to follow the deployment.' }
    $poll = [Uri]::new($deployBase, [string]$location)
    if ($poll.Scheme -ne 'https' -or $poll.Authority -ne $deployBase.Authority -or $poll.UserInfo -or $poll.AbsolutePath -notmatch '^/api/deployments/[^/]+/?$') {
        throw 'The App Service returned an unexpected address. The sign-in token will not be sent there.'
    }

    $deadline = [DateTime]::UtcNow.AddMinutes($DeploymentTimeoutMinutes)
    while ([DateTime]::UtcNow -lt $deadline) {
        $status = Invoke-RestMethod -Uri $poll -Headers $headers -TimeoutSec 120 -MaximumRedirection 0
        if ($status.deployer -eq $tag -and $status.complete) {
            if ($status.status -eq 4) { return }
            throw "The deployment failed: $($status.status_text)`nLog: $($deployBase.AbsoluteUri.TrimEnd('/'))/api/deployments/$([Uri]::EscapeDataString([string]$status.id))/log"
        }
        Start-Sleep -Seconds 10
    }
    throw "The deployment didn't finish within $DeploymentTimeoutMinutes minutes. Look at the deployment history of the App Service before you try again."
}

function Confirm-Site([string]$Address) {
    $deadline = [DateTime]::UtcNow.AddMinutes(3)
    $last = 'no answer'
    for ($ready = $false; -not $ready;) {
        try {
            $health = Invoke-WebRequest -Uri "$Address/_nav/version" -TimeoutSec 60 -SkipHttpErrorCheck
            $last = "HTTP $($health.StatusCode)"
            if ($health.StatusCode -eq 200) { $ready = $true; continue }
            if ($health.StatusCode -notin 502, 503, 504) { break }
        }
        catch [System.Threading.Tasks.TaskCanceledException], [System.Net.Http.HttpRequestException] { $last = 'no answer' }
        if ([DateTime]::UtcNow -ge $deadline) { break }
        Start-Sleep -Seconds 10
    }
    if (-not $ready) { throw "The package is in place, but the site doesn't start ($last at $Address/_nav/version). Look at the application log of the App Service. If a space reads from storage, check that the site's managed identity may read it." }

    $start = Invoke-WebRequest -Uri "$Address/" -TimeoutSec 60 -MaximumRedirection 0 -SkipHttpErrorCheck
    $signIn = $start.StatusCode -eq 401 -and $start.Content -match 'href="/_auth/signin\?returnUrl='
    if ($start.StatusCode -ne 200 -and -not $signIn) { throw "The site starts, but its start page answers HTTP $($start.StatusCode) at $Address." }
    if ($signIn) { Write-Host '  The start page asks readers to sign in.' }
}

if (-not $ConfigurationFolder) { $ConfigurationFolder = $webFolder }
$settingsPath = Join-Path $ConfigurationFolder "appsettings.$Environment.json"
if (-not (Test-Path -LiteralPath $settingsPath -PathType Leaf)) { throw "There's no settings file for '$Environment'. Create '$settingsPath'." }
$settings = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json -AsHashtable
$site = Get-Value $settings 'Site'
$entries = Get-Value $site 'Spaces'
if ($entries -isnot [Collections.IList] -or $entries.Count -eq 0) { throw "'$settingsPath' must list at least one space under Site:Spaces." }
$spaces = @(for ($i = 0; $i -lt $entries.Count; $i++) { Get-Space $entries[$i] $i })
$deployment = Get-Value $settings 'Deployment'
$webAppName = [string](Get-Value $deployment 'WebAppName')
if ($webAppName -notmatch '^[A-Za-z0-9][A-Za-z0-9-]{0,58}[A-Za-z0-9]$') { throw "'$settingsPath' must name the target App Service under Deployment:WebAppName." }
if (-not $ResourceGroup) { $ResourceGroup = [string](Get-Value $deployment 'ResourceGroup') }
if (-not $SubscriptionId) { $SubscriptionId = [string](Get-Value $deployment 'SubscriptionId') }
if (-not $RuntimeIdentifier) {
    $declared = [string](Get-Value $deployment 'RuntimeIdentifier')
    if ($declared -and $declared -notin 'win-x64', 'win-x86') { throw "Deployment:RuntimeIdentifier must be win-x64 or win-x86, not '$declared'." }
    $RuntimeIdentifier = if ($declared) { $declared } else { 'win-x64' }
}
$packagePath = Join-Path $repository "artifacts\deploy\$Environment\smartdocs.zip"

if ($PlanOnly) {
    [pscustomobject][ordered]@{
        Environment = $Environment
        Settings = Get-ShortPath $settingsPath
        Content = $spaces.Label
        WebAppName = $webAppName
        ResourceGroup = if ($ResourceGroup) { $ResourceGroup } else { '(found by name)' }
        Subscription = if ($SubscriptionId) { $SubscriptionId } else { '(current one)' }
        Runtime = $RuntimeIdentifier
    }
    return
}
$target = if ($PackageOnly) { Get-ShortPath $packagePath } else { "App Service '$webAppName'" }
$action = if ($PackageOnly) { 'Build the SmartDocs package' } else { "Build SmartDocs and deploy environment '$Environment'" }
if (-not $PSCmdlet.ShouldProcess($target, $action)) { return }

$app = $null
if (-not $PackageOnly) {
    if (-not $SubscriptionId) { $SubscriptionId = (Invoke-AzureCli @('account', 'show', '--query', 'id', '-o', 'tsv') 'Sign in first: run az login.').Trim() }
    $app = Resolve-App
}

$working = Join-Path ([IO.Path]::GetTempPath()) "smartdocs-deploy-$([guid]::NewGuid().ToString('N'))"
[void](New-Item -ItemType Directory -Path $working)
try {
    if (-not $PackageOnly) { foreach ($space in $spaces | Where-Object Source -eq 'Blob') { Assert-Published $space } }

    Write-Host "[1/4] Building SmartDocs ($RuntimeIdentifier)"
    $publish = Join-Path $working 'publish'
    Push-Location -LiteralPath $repository
    try {
        & dotnet publish (Join-Path $webFolder 'Diginsight.SmartDocs.Web.csproj') -c Release -r $RuntimeIdentifier --self-contained true `
            '-p:RestoreLockedMode=true' --artifacts-path (Join-Path $working 'build') -o $publish --nologo -v quiet
        if ($LASTEXITCODE -ne 0) { throw "The build failed with exit code $LASTEXITCODE. Nothing was deployed." }
    }
    finally { Pop-Location }
    if (-not (Test-Path -LiteralPath (Join-Path $publish 'Diginsight.SmartDocs.Web.exe') -PathType Leaf)) { throw 'The build has no application. Nothing was deployed.' }
    Repair-BrotliAsset $publish

    Write-Host '[2/4] Adding the content and the settings'
    Get-ChildItem -LiteralPath $publish -File -Filter 'appsettings.*.json' | Remove-Item -Force
    $settings.Remove('Deployment')
    foreach ($space in $spaces | Where-Object Source -eq 'FileSystem') {
        $copied = Copy-Content $space.Folder (Join-Path $publish "content\$($space.Index)")
        if (-not $copied.Markdown) { throw "There are no Markdown files in '$($space.Folder)'. Nothing was deployed." }
        Write-Host "  $($copied.Files) files, $($copied.Markdown) of them articles, from $(Get-ShortPath $space.Folder)"
        $entry = $entries[$space.Index]
        $entry['FileSystem'] = @{ RootPath = "content/$($space.Index)"; WatchForChanges = $false }
        # The deployed folder never changes, and search needs to be told so.
        if ((Get-Value $entry 'Search') -isnot [Collections.IDictionary]) { $entry['Search'] = @{} }
        $entry['Search']['ImmutableFileSystem'] = $true
    }
    if (-not (Get-Value $site 'InvalidateApiKey') -and 'Blob' -notin $spaces.Source) {
        # Without a key, anyone could ask the site to reread its content. Nobody needs to here, so nobody gets the key.
        $site['InvalidateApiKey'] = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
    }
    $settings | ConvertTo-Json -Depth 100 | Set-Content -LiteralPath (Join-Path $publish "appsettings.$Environment.json") -Encoding utf8NoBOM
    $zip = Join-Path $working 'smartdocs.zip'
    [IO.Compression.ZipFile]::CreateFromDirectory($publish, $zip)
    Write-Host ('  Package: {0:N0} MB' -f ((Get-Item -LiteralPath $zip).Length / 1MB))
    if ($PackageOnly) {
        [void](New-Item -ItemType Directory -Path (Split-Path $packagePath -Parent) -Force)
        Copy-Item -LiteralPath $zip -Destination $packagePath -Force
        Write-Host "The package is ready: $(Get-ShortPath $packagePath). It contains your settings, so don't share it."
        return
    }

    Write-Host "[3/4] Deploying to $webAppName"
    Send-Package $app $zip

    $address = "https://$($app['defaultHostName'])"
    Write-Host "[4/4] Checking $address"
    Confirm-Site $address
    Write-Host "SmartDocs is online: $address"
}
finally {
    Remove-Item -LiteralPath $working -Recurse -Force
}
