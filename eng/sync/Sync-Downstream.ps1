#Requires -Version 7.0
<#
.SYNOPSIS
    Reports on, or applies, upstream SmartDocs changes in a downstream checkout that carries the product.

.DESCRIPTION
    The managed paths live in managed-paths.json next to this script. A downstream checkout records the
    upstream commit it was last aligned with in <downstream root>\.smartdocs-upstream.json.

    Status        Read-only. Compares the upstream tree at -Ref with the downstream working tree. With a baseline
                  marker each file is classified three ways (baseline, upstream, downstream); without one it is
                  only Identical / Differs / OnlyUpstream / OnlyDownstream.
    Apply         Applies the upstream changes between the marker and -Ref to the downstream with a 3-way merge,
                  stages them, and advances the marker only when every file applied without conflicts.
    SetBaseline   Records -Ref as the aligned upstream commit, for a first alignment or after resolving conflicts.

.PARAMETER Downstream
    Any path inside the downstream git checkout.

.PARAMETER Ref
    Upstream commit-ish to compare or apply. Default HEAD.

.PARAMETER Upstream
    Upstream checkout. Default: the repository holding this script.

.PARAMETER ExtraExclude
    Additional globs to leave unmanaged for this run, for a downstream that keeps its own copy of a managed area.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('Status', 'Apply', 'SetBaseline')][string]$Mode,
    [Parameter(Mandatory)][string]$Downstream,
    [string]$Ref = 'HEAD',
    [string]$Upstream,
    [string]$Manifest = (Join-Path $PSScriptRoot 'managed-paths.json'),
    [string[]]$ExtraExclude = @(),
    [switch]$All
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
$OutputEncoding = [Text.UTF8Encoding]::new($false)

$MarkerName = '.smartdocs-upstream.json'

function Get-GitOutput([string]$Repo, [string[]]$GitArgs) {
    $out = & git --literal-pathspecs -C $Repo @GitArgs
    if ($LASTEXITCODE -ne 0) { throw "git $($GitArgs -join ' ') failed in '$Repo' (exit $LASTEXITCODE)." }
    $out -join "`n"
}

function ConvertTo-GlobRegex([string]$Glob) {
    $sb = [Text.StringBuilder]::new('^')
    for ($i = 0; $i -lt $Glob.Length; $i++) {
        $c = $Glob[$i]
        if ($c -eq '*') {
            if ($i + 1 -lt $Glob.Length -and $Glob[$i + 1] -eq '*') {
                $i++
                if ($i + 1 -lt $Glob.Length -and $Glob[$i + 1] -eq '/') { $i++; [void]$sb.Append('(?:.*/)?') }
                else { [void]$sb.Append('.*') }
            }
            else { [void]$sb.Append('[^/]*') }
        }
        elseif ($c -eq '?') { [void]$sb.Append('[^/]') }
        else { [void]$sb.Append([regex]::Escape([string]$c)) }
    }
    [void]$sb.Append('$')
    [regex]::new($sb.ToString())
}

function Test-Managed([string]$Path) {
    $managed = $false
    foreach ($rule in $script:Rules) {
        if ($rule.Regex.IsMatch($Path)) { $managed = $rule.Include }
    }
    $managed
}

function Get-TreeMap([string]$Repo, [string]$Commit) {
    $map = @{}
    foreach ($entry in ((Get-GitOutput $Repo @('ls-tree', '-r', '-z', '--full-tree', $Commit)) -split "`0")) {
        if ($entry -notmatch '(?s)^\d+ blob ([0-9a-f]{40,64})\t(.+)$') { continue }
        $blob = $Matches[1]
        $path = $Matches[2]
        if (Test-Managed $path) { $map[$path] = $blob }
    }
    $map
}

# Hashing through git applies the downstream's own line-ending rules, so a CRLF working tree compares equal to LF blobs.
function Get-WorkingTreeMap([string]$Repo) {
    $files = @(((Get-GitOutput $Repo @('ls-files', '-z', '--cached', '--others', '--exclude-standard')) -split "`0") |
        Where-Object { $_ -and (Test-Managed $_) -and (Test-Path -LiteralPath (Join-Path $Repo $_) -PathType Leaf) } |
        Select-Object -Unique)
    $map = @{}
    if ($files.Count -eq 0) { return $map }
    $hashes = @($files | & git -C $Repo hash-object --stdin-paths)
    if ($hashes.Count -ne $files.Count) { throw "git hash-object returned $($hashes.Count) hashes for $($files.Count) files." }
    for ($i = 0; $i -lt $files.Count; $i++) { $map[$files[$i]] = $hashes[$i] }
    $map
}

function Read-Marker([string]$Repo) {
    $file = Join-Path $Repo $MarkerName
    if (-not (Test-Path -LiteralPath $file)) { return $null }
    $commit = (Get-Content -LiteralPath $file -Raw | ConvertFrom-Json).commit
    if (-not $commit) { throw "$MarkerName has no 'commit'." }
    $commit
}

function Write-Marker([string]$Repo, [string]$Commit) {
    $json = [ordered]@{ schema = 'smartdocs-sync/v1'; commit = $Commit; synced = (Get-Date).ToUniversalTime().ToString('yyyy-MM-dd') } | ConvertTo-Json
    [IO.File]::WriteAllText((Join-Path $Repo $MarkerName), $json + "`n", [Text.UTF8Encoding]::new($false))
}

function Get-DirtyManaged([string]$Repo) {
    @(((Get-GitOutput $Repo @('status', '--porcelain', '-z', '--no-renames', '--untracked-files=all')) -split "`0") |
        Where-Object { $_.Length -gt 3 } | ForEach-Object { $_.Substring(3) } | Where-Object { Test-Managed $_ })
}

$rules = @(foreach ($r in (Get-Content -LiteralPath $Manifest -Raw | ConvertFrom-Json).rules) {
        $kind = if ($r.PSObject.Properties['include']) { 'include' } else { 'exclude' }
        [pscustomobject]@{ Include = ($kind -eq 'include'); Regex = ConvertTo-GlobRegex $r.$kind }
    })
foreach ($glob in $ExtraExclude) { $rules += [pscustomobject]@{ Include = $false; Regex = ConvertTo-GlobRegex $glob } }
$script:Rules = $rules

if (-not $Upstream) { $Upstream = Join-Path $PSScriptRoot '..\..' }
$upRoot = (Get-GitOutput $Upstream @('rev-parse', '--show-toplevel')).Trim()
$downRoot = (Get-GitOutput $Downstream @('rev-parse', '--show-toplevel')).Trim()
if ([IO.Path]::GetFullPath($upRoot) -eq [IO.Path]::GetFullPath($downRoot)) { throw 'Upstream and downstream are the same checkout.' }
$sha = (Get-GitOutput $upRoot @('rev-parse', '--verify', "$Ref^{commit}")).Trim()

if ($Mode -eq 'SetBaseline') {
    Write-Marker $downRoot $sha
    Write-Host "Baseline of '$downRoot' set to upstream $sha."
    return
}

$markerSha = Read-Marker $downRoot
if ($markerSha) {
    $markerSha = (Get-GitOutput $upRoot @('rev-parse', '--verify', "$markerSha^{commit}")).Trim()
}

if ($Mode -eq 'Status') {
    $up = Get-TreeMap $upRoot $sha
    $down = Get-WorkingTreeMap $downRoot
    $base = if ($markerSha) { Get-TreeMap $upRoot $markerSha } else { $null }

    $rows = foreach ($path in (@($up.Keys) + @($down.Keys) | Select-Object -Unique | Sort-Object)) {
        $u = $up[$path]; $d = $down[$path]
        $state = if ($u -eq $d) { 'Identical' }
        elseif ($null -ne $base) {
            $b = $base[$path]
            if ($d -eq $b) { 'UpstreamChanged' } elseif ($u -eq $b) { 'DownstreamChanged' } else { 'BothChanged' }
        }
        elseif ($null -eq $d) { 'OnlyUpstream' }
        elseif ($null -eq $u) { 'OnlyDownstream' }
        else { 'Differs' }
        [pscustomobject]@{ State = $state; Path = $path }
    }
    $rows = @($rows)

    $uncommitted = @(Get-DirtyManaged $upRoot).Count
    if ($uncommitted -gt 0) {
        Write-Warning "$uncommitted managed upstream file(s) have uncommitted changes; they are not part of $sha."
    }
    Write-Host ("Upstream {0}; baseline {1}" -f $sha.Substring(0, 12), $(if ($markerSha) { $markerSha.Substring(0, 12) } else { 'none (no marker)' }))
    $rows | Group-Object State | Sort-Object Name | ForEach-Object { Write-Host ("  {0,-18} {1}" -f $_.Name, $_.Count) }
    if (-not $markerSha) { Write-Host "No baseline. If this checkout was aligned at an upstream commit, run -Mode SetBaseline -Ref <commit>." }
    if ($All) { $rows } else { $rows | Where-Object State -ne 'Identical' }
    return
}

# Apply
if (-not $markerSha) { throw "No baseline marker. Run -Mode SetBaseline -Ref <commit> first." }
& git -C $upRoot merge-base --is-ancestor $markerSha $sha
if ($LASTEXITCODE -ne 0) { throw "Baseline $markerSha is not an ancestor of $sha." }
$dirty = @(Get-DirtyManaged $downRoot)
if ($dirty.Count -gt 0) { throw "Commit or stash managed downstream changes first: $($dirty -join ', ')" }

$changed = @(((Get-GitOutput $upRoot @('diff', '--name-only', '-z', '--no-renames', $markerSha, $sha)) -split "`0") |
    Where-Object { $_ -and (Test-Managed $_) })
if ($changed.Count -eq 0) {
    Write-Marker $downRoot $sha
    Write-Host "No managed changes between $($markerSha.Substring(0, 12)) and $($sha.Substring(0, 12)); baseline advanced."
    return
}

$tmp = Join-Path ([IO.Path]::GetTempPath()) ('smartdocs-sync-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $tmp | Out-Null
try {
    $patches = @()
    for ($i = 0; $i -lt $changed.Count; $i += 40) {
        $chunk = $changed[$i..([Math]::Min($i + 39, $changed.Count - 1))]
        $patch = Join-Path $tmp ('{0:D4}.patch' -f $patches.Count)
        & git --literal-pathspecs -C $upRoot diff --binary --full-index --no-renames "--output=$patch" $markerSha $sha -- @chunk
        if ($LASTEXITCODE -ne 0) { throw "git diff failed (exit $LASTEXITCODE)." }
        $patches += $patch
    }

    # A 3-way merge needs the baseline blobs of files the downstream customized.
    & git -C $downRoot fetch --quiet --no-tags --no-write-fetch-head $upRoot $sha 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { Write-Warning 'Could not fetch upstream objects; customized files cannot be merged.' }

    & git -C $downRoot apply --3way --whitespace=nowarn @patches
    if ($LASTEXITCODE -ne 0) {
        $conflicts = @(((Get-GitOutput $downRoot @('diff', '--name-only', '--diff-filter=U')) -split "`n") | Where-Object { $_ })
        throw ("Apply stopped, baseline unchanged. Conflicts: {0}. Resolve them, then run -Mode SetBaseline -Ref {1}." -f ($conflicts -join ', '), $sha)
    }
    Write-Marker $downRoot $sha
    Write-Host "Applied $($changed.Count) file(s), staged in '$downRoot'; baseline is now $($sha.Substring(0, 12)). Review with 'git diff --cached', then commit."
}
finally {
    Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue
}
