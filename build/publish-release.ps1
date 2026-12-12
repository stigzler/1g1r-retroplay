<#
.SYNOPSIS
    Cuts a release: bumps the version, then commits, tags and pushes it.

.DESCRIPTION
    Driven by the two release targets in Directory.Build.props, so an ordinary Release build of the app
    cuts a release:

      -Phase Bump     runs before the assembly is stamped. It bumps the feature (minor) part of the
                      version in Directory.Build.props and writes the new version to -VersionOut so the
                      build can compile it in.

      -Phase Publish  runs after a successful compile. It commits the bumped version, tags it and pushes
                      the tag, which is what starts .github/workflows/release.yml. Tagging only after a
                      successful compile means a broken build never publishes.

    Preconditions that are simply not met (wrong branch, dirty tree, already released) are skips: the
    script exits 0 and the build stays green. Anything that genuinely goes wrong exits 1.
#>
[CmdletBinding()]
param(
    [ValidateSet('Bump', 'Publish')]
    [string] $Phase = 'Bump',
    [string] $RepositoryRoot,
    [string] $VersionOut,
    [string] $Branch = 'master',
    [switch] $DryRun
)

$ErrorActionPreference = 'Stop'

# $PSScriptRoot is not populated inside a param default on Windows PowerShell 5.1.
if ([string]::IsNullOrWhiteSpace($RepositoryRoot)) {
    $RepositoryRoot = Split-Path -Parent $PSScriptRoot
}

$script:skipped = $false

function Write-Log([string] $Message) {
    Write-Output "[release] $Message"
}

function Stop-Release([string] $Message) {
    $script:skipped = $true
    throw $Message
}

function Invoke-Git {
    param([Parameter(ValueFromRemainingArguments = $true)][string[]] $Arguments)

    # git writes its progress and its rejection reasons to stderr. PowerShell turns a native command's
    # stderr into an ErrorRecord, and $ErrorActionPreference = 'Stop' promotes that to a terminating
    # error, so the push appears to fail while it actually succeeded. Relaxing the preference while
    # merging the streams keeps the text without turning it into a failure.
    $previousPreference = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $output = @(& git @Arguments 2>&1 | ForEach-Object { "$_" })
        $code = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $previousPreference
    }

    $output | ForEach-Object { Write-Output $_ }

    if ($code -ne 0) {
        throw "git $($Arguments -join ' ') failed with exit code $code."
    }
}

# A checkout that is behind origin commits the version bump on top of stale history, so the push is
# rejected as non-fast-forward after the bump has already been compiled in. Checking before the bump
# turns that into an ordinary skip, and the build stays green.
function Assert-BranchIsCurrent([string] $Branch) {
    $previousPrompt = $env:GIT_TERMINAL_PROMPT
    $env:GIT_TERMINAL_PROMPT = '0'
    try {
        & git fetch --quiet origin $Branch 2>$null | Out-Null
        if ($LASTEXITCODE -ne 0) {
            Write-Log 'Could not reach origin, so the release will be cut from the local history.'
            return
        }
    }
    finally {
        $env:GIT_TERMINAL_PROMPT = $previousPrompt
    }

    $count = @(& git rev-list --count "HEAD..origin/$Branch" 2>$null)
    if ($LASTEXITCODE -ne 0 -or $count.Count -eq 0) {
        return
    }

    $behind = 0
    if ([int]::TryParse($count[0], [ref] $behind) -and $behind -gt 0) {
        Stop-Release "origin/$Branch is $behind commit(s) ahead of this checkout, so a release cut now would be rejected. Pull, then rebuild. Nothing was bumped, committed or pushed."
    }
}

function Get-VersionFrom([string] $Xml) {
    $match = [regex]::Match($Xml, '<Version>(?<value>[^<]+)</Version>')
    if (-not $match.Success) { return $null }

    return [version]$match.Groups['value'].Value
}

# [System.IO.Path]::GetRelativePath is .NET Core only, and this runs on Windows PowerShell 5.1.
function Get-RelativePath([string] $Base, [string] $Target) {
    $baseFull = (Resolve-Path -LiteralPath $Base).ProviderPath.TrimEnd('\', '/')
    $targetFull = (Resolve-Path -LiteralPath $Target).ProviderPath

    if ($targetFull.StartsWith($baseFull, [System.StringComparison]::OrdinalIgnoreCase)) {
        return ($targetFull.Substring($baseFull.Length).TrimStart('\', '/') -replace '\\', '/')
    }

    return ($targetFull -replace '\\', '/')
}

function Get-NextVersion([version] $Version) {
    return New-Object System.Version($Version.Major, ($Version.Minor + 1), 0)
}

try {
    Push-Location $RepositoryRoot

    if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
        Stop-Release 'git is not on PATH, so the release cannot be tagged or pushed.'
    }

    $currentBranch = @(& git rev-parse --abbrev-ref HEAD 2>$null)
    if ($LASTEXITCODE -ne 0) {
        Stop-Release "$RepositoryRoot is not a git checkout, so there is nothing to release."
    }

    $currentBranch = ($currentBranch -join '').Trim()
    if ($currentBranch -ne $Branch) {
        Stop-Release "Releases are cut from $Branch, but this checkout is on '$currentBranch'."
    }

    $versionFile = Join-Path $RepositoryRoot 'Directory.Build.props'
    if (-not (Test-Path $versionFile)) {
        throw "No Directory.Build.props at $RepositoryRoot."
    }

    $top = (& git rev-parse --show-toplevel).Trim()
    $versionRelativePath = Get-RelativePath $top $versionFile

    $bytes = [System.IO.File]::ReadAllBytes($versionFile)
    $hasBom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
    $text = [System.IO.File]::ReadAllText($versionFile)

    $working = Get-VersionFrom $text
    if ($null -eq $working) {
        throw 'No <Version> element in Directory.Build.props.'
    }

    $committed = Get-VersionFrom (@(& git show "HEAD:$versionRelativePath" 2>$null) -join "`n")

    $changes = @(& git status --porcelain --untracked-files=no)
    $otherChanges = @($changes | Where-Object { $_.Substring(3).Trim() -ne $versionRelativePath })

    if ($Phase -eq 'Bump') {
        if (-not [string]::IsNullOrWhiteSpace($VersionOut) -and (Test-Path $VersionOut)) {
            Remove-Item $VersionOut -Force
        }

        if ($otherChanges.Count -gt 0) {
            Stop-Release "The working tree has uncommitted changes, so a release now would ship stale code. Commit or stash them first:`n$($otherChanges -join "`n")"
        }

        Assert-BranchIsCurrent $Branch

        if ($null -eq $committed -or $working -ne $committed) {
            if ($null -ne $committed -and $working -eq (Get-NextVersion $committed)) {
                Write-Log "Resuming the release already bumped to $($working.ToString(3))."
                $next = $working
            }
            else {
                throw "Directory.Build.props says $($working.ToString(3)) but HEAD says $($committed.ToString(3)). Commit that by hand before releasing."
            }
        }
        else {
            $next = Get-NextVersion $working
        }

        $tag = "v$($next.ToString(3))"

        & git rev-parse -q --verify "refs/tags/$tag" 2>$null | Out-Null
        if ($LASTEXITCODE -eq 0) {
            Stop-Release "Tag $tag already exists, so this version has already been released."
        }

        if ($next -ne $working) {
            Write-Log "Bumping $($working.ToString(3)) -> $($next.ToString(3)) for $tag."
        }

        if ($DryRun) {
            Write-Log 'Dry run: nothing written, committed, tagged or pushed.'
        }
        else {
            $match = [regex]::Match($text, '<Version>(?<value>[^<]+)</Version>')
            $updated = $text.Substring(0, $match.Groups['value'].Index) +
                       $next.ToString(3) +
                       $text.Substring($match.Groups['value'].Index + $match.Groups['value'].Length)
            [System.IO.File]::WriteAllText($versionFile, $updated, (New-Object System.Text.UTF8Encoding($hasBom)))
        }

        if (-not [string]::IsNullOrWhiteSpace($VersionOut)) {
            $directory = Split-Path -Parent $VersionOut
            if (-not [string]::IsNullOrWhiteSpace($directory) -and -not (Test-Path $directory)) {
                New-Item -ItemType Directory -Path $directory -Force | Out-Null
            }

            [System.IO.File]::WriteAllText($VersionOut, $next.ToString(3), (New-Object System.Text.UTF8Encoding($false)))
        }
    }
    else {
        if ($null -eq $committed -or $working -eq $committed) {
            Stop-Release 'No version bump is staged, so there is nothing to release.'
        }

        if ($otherChanges.Count -gt 0) {
            Stop-Release "The working tree changed during the build, so the release was not committed:`n$($otherChanges -join "`n")"
        }

        $tag = "v$($working.ToString(3))"

        & git rev-parse -q --verify "refs/tags/$tag" 2>$null | Out-Null
        if ($LASTEXITCODE -eq 0) {
            Stop-Release "Tag $tag already exists, so this version has already been released."
        }

        if ($DryRun) {
            Write-Log "Dry run: would commit $versionRelativePath and push $tag."
            return
        }

        Invoke-Git add -- $versionFile
        Invoke-Git commit -m "Release $tag"
        Invoke-Git tag $tag

        try {
            Invoke-Git push origin "HEAD:$Branch"
            Invoke-Git push origin $tag
        }
        catch {
            # Leave the checkout exactly as it was so the next build can retry the same version
            # instead of stranding a release commit and tag that never reached GitHub.
            & git tag -d $tag 2>$null | Out-Null
            & git reset --hard HEAD~1 2>$null | Out-Null

            throw "Pushing $tag failed, so the release was rolled back locally: $($_.Exception.Message)`nIf git says the branch is behind, pull and rebuild; the version was not consumed."
        }

        Write-Log "Pushed $tag. The release workflow will build and publish it."
    }
}
catch {
    if ($script:skipped) {
        Write-Output "[release] Skipped: $($_.Exception.Message)"
        exit 0
    }

    Write-Output "[release] FAILED: $($_.Exception.Message)"
    exit 1
}
finally {
    Pop-Location
}