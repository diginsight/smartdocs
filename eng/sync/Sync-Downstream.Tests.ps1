#Requires -Version 7.0
# Standalone checks for Sync-Downstream.ps1: throws on the first failure, builds throwaway repos under %TEMP%.
$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot 'Sync-Downstream.ps1'
$root = Join-Path ([IO.Path]::GetTempPath()) ('sync-check-' + [guid]::NewGuid().ToString('N'))
$up = Join-Path $root 'up'
$down = Join-Path $root 'down'
$utf8 = [Text.UTF8Encoding]::new($false)

function Assert([bool]$Condition, [string]$Message) { if (-not $Condition) { throw "FAIL: $Message" } }
function TGit([string]$Repo, [string[]]$GitArgs) {
    $out = & git.exe -C $Repo -c user.name=t -c user.email=t@t -c commit.gpgsign=false @GitArgs 2>&1
    if ($LASTEXITCODE -ne 0) { throw "git $($GitArgs -join ' ') failed: $out" }
    $out
}
function Put([string]$Repo, [string]$Path, [string]$Text) {
    $full = Join-Path $Repo $Path
    New-Item -ItemType Directory -Force -Path (Split-Path $full) | Out-Null
    [IO.File]::WriteAllText($full, $Text, $utf8)
}
function Commit([string]$Repo, [string]$Message) { TGit $Repo @('add', '-A') | Out-Null; TGit $Repo @('commit', '-q', '-m', $Message) | Out-Null; (TGit $Repo @('rev-parse', 'HEAD')).Trim() }
function Status([string]$Ref = 'HEAD') { @(& $script -Mode Status -Downstream $down -Upstream $up -Ref $Ref 6>$null 3>$null) }
function StateOf($Rows, [string]$Path) { ($Rows | Where-Object Path -eq $Path).State }

try {
    $web = 'src/Diginsight.SmartDocs.Web'
    $lines = (1..10 | ForEach-Object { "line $_" }) -join "`n"
    New-Item -ItemType Directory -Path $up | Out-Null
    TGit $up @('init', '-q') | Out-Null
    Put $up "$web/a.cs" "$lines`n"
    Put $up "$web/appsettings.json" "{}`n"
    Put $up "$web/appsettings.local.json" "{ `"up`": 1 }`n"
    Put $up "$web/bin/ignored.dll" 'x'
    Put $up 'src/docs/x.md' "alpha`nbeta`ngamma`n"
    Put $up 'src/docs/90.00-issues/skip.md' "one`n"
    Put $up 'src/docs/_evidence/e.md' "e1`n"
    [IO.File]::WriteAllBytes((Join-Path $up 'eng/prerender/b.bin' | ForEach-Object { New-Item -ItemType Directory -Force -Path (Split-Path $_) | Out-Null; $_ }), [byte[]](0, 1, 2, 3, 0, 255))
    Put $up 'README.md' "unmanaged`n"
    $c1 = Commit $up 'c1'

    # The downstream is a separate repository (no shared objects) whose working tree is CRLF.
    New-Item -ItemType Directory -Path $down | Out-Null
    TGit $down @('init', '-q') | Out-Null
    TGit $down @('config', 'core.autocrlf', 'true') | Out-Null
    foreach ($f in (TGit $up @('ls-files'))) {
        $dest = Join-Path $down $f
        New-Item -ItemType Directory -Force -Path (Split-Path $dest) | Out-Null
        if ($f -like '*.bin') { Copy-Item (Join-Path $up $f) $dest }
        else { [IO.File]::WriteAllText($dest, (Get-Content (Join-Path $up $f) -Raw).Replace("`r`n", "`n").Replace("`n", "`r`n"), $utf8) }
    }
    Put $down 'src/docs/local.md' "downstream only`r`n"
    Put $down "$web/appsettings.local.json" "{ `"down`": 1 }`r`n"
    Commit $down 'seed' | Out-Null

    # No baseline: a CRLF working tree equals the LF upstream; scope rules hide unmanaged and excluded paths.
    $rows = Status
    Assert ((StateOf $rows 'src/docs/local.md') -eq 'OnlyDownstream') 'local.md should be OnlyDownstream without a baseline'
    Assert (-not ($rows | Where-Object Path -eq "$web/a.cs")) 'CRLF a.cs should compare Identical (hidden)'
    Assert (-not ($rows | Where-Object { $_.Path -match 'appsettings\.local|issues|bin/|README' })) 'excluded or unmanaged paths must not be listed'
    Assert ($null -ne (& $script -Mode Status -Downstream $down -Upstream $up -All 6>$null 3>$null | Where-Object Path -eq 'src/docs/_evidence/e.md')) '_evidence is managed and listed with -All'

    & $script -Mode Apply -Downstream $down -Upstream $up 2>$null 6>$null | Out-Null
    Assert $false 'Apply without a baseline must throw'
}
catch {
    if ($_.Exception.Message -notmatch 'No baseline marker') { Write-Host "[sync-check] $($_.Exception.Message)"; $failed = $true }
}
if ($failed) { Remove-Item $root -Recurse -Force -ErrorAction SilentlyContinue; exit 1 }

try {
    & $script -Mode SetBaseline -Downstream $down -Upstream $up -Ref $c1 6>$null
    Assert ((Get-Content (Join-Path $down '.smartdocs-upstream.json') -Raw | ConvertFrom-Json).commit -eq $c1) 'marker records the baseline'

    # Upstream moves on: a.cs line 2, a new page, the binary, an excluded and an unmanaged file, and x.md line 2.
    Put $up "$web/a.cs" (($lines -replace 'line 2', 'line 2 upstream') + "`n")
    Put $up 'src/docs/new.md' "new page`n"
    [IO.File]::WriteAllBytes((Join-Path $up 'eng/prerender/b.bin'), [byte[]](9, 0, 8, 0, 7))
    Put $up 'src/docs/90.00-issues/skip.md' "two`n"
    Put $up 'README.md' "unmanaged changed`n"
    Put $up 'src/docs/x.md' "alpha`nbeta upstream`ngamma`n"
    $c2 = Commit $up 'c2'

    # The downstream customizes a.cs (line 9, mergeable) and x.md (line 2, conflicting).
    Put $down "$web/a.cs" (($lines -replace 'line 9', 'line 9 downstream').Replace("`n", "`r`n") + "`r`n")
    Put $down 'src/docs/x.md' "alpha`r`nbeta downstream`r`ngamma`r`n"
    $rows = Status $c2
    Assert ((StateOf $rows "$web/a.cs") -eq 'BothChanged') 'a.cs changed on both sides'
    Assert ((StateOf $rows 'src/docs/new.md') -eq 'UpstreamChanged') 'new.md is an upstream addition'
    Assert ((StateOf $rows 'eng/prerender/b.bin') -eq 'UpstreamChanged') 'binary changed upstream only'
    Assert ((StateOf $rows 'src/docs/local.md') -eq 'DownstreamChanged') 'local.md is a downstream addition'

    $threw = $false
    try { & $script -Mode Apply -Downstream $down -Upstream $up -Ref $c2 6>$null } catch { $threw = $_.Exception.Message -match 'Commit or stash' }
    Assert $threw 'Apply must refuse a dirty managed downstream'

    # Conflicting apply: x.md cannot merge, the marker must stay at c1.
    Commit $down 'customize' | Out-Null
    $threw = $false
    try { & $script -Mode Apply -Downstream $down -Upstream $up -Ref $c2 6>$null } catch { $threw = $_.Exception.Message -match 'x\.md' }
    Assert $threw 'Apply must report the x.md conflict'
    Assert ((Get-Content (Join-Path $down '.smartdocs-upstream.json') -Raw | ConvertFrom-Json).commit -eq $c1) 'marker must not move on conflict'
    TGit $down @('reset', '-q', '--hard') | Out-Null

    # Clean apply once the conflicting page is taken from the downstream's point of view.
    Put $down 'src/docs/x.md' "alpha`r`nbeta`r`ngamma`r`n"
    Commit $down 'revert x' | Out-Null
    & $script -Mode Apply -Downstream $down -Upstream $up -Ref $c2 6>$null
    $a = Get-Content (Join-Path $down "$web/a.cs") -Raw
    Assert ($a -match 'line 2 upstream' -and $a -match 'line 9 downstream') 'a.cs carries both edits'
    Assert ((Get-Content (Join-Path $down 'src/docs/new.md') -Raw).Trim() -eq 'new page') 'new.md added'
    Assert ([IO.File]::ReadAllBytes((Join-Path $down 'eng/prerender/b.bin')).Length -eq 5) 'binary updated'
    Assert (-not (Test-Path (Join-Path $down 'src/docs/90.00-issues/skip.md')) -or (Get-Content (Join-Path $down 'src/docs/90.00-issues/skip.md') -Raw).Trim() -eq 'one') 'excluded path untouched'
    Assert ((Get-Content (Join-Path $down 'README.md') -Raw).Trim() -eq 'unmanaged') 'unmanaged path untouched'
    Assert ((Get-Content (Join-Path $down '.smartdocs-upstream.json') -Raw | ConvertFrom-Json).commit -eq $c2) 'marker advanced to c2'

    Write-Host '[sync-check] all checks passed'
}
catch {
    Write-Host "[sync-check] $($_.Exception.Message)"
    $failed = $true
}
finally {
    Remove-Item $root -Recurse -Force -ErrorAction SilentlyContinue
}
if ($failed) { exit 1 }
