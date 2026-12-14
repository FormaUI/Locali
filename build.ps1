<#
.SYNOPSIS
Runs the fast gate: checks the documents' links, builds the solution, runs its tests, and checks its formatting. With
-Full, runs the full gate, which also packs the tool and verifies the package as a consumer receives it. Each step says
how long it took.

.PARAMETER Part
The parts of the fast gate it runs, every part unless named: Documents, that every link and anchor the repository's
documents give resolves, and Code, the build, the tests and the format check. Release, which runs only where named,
holds a release to the Forma release it records: forma-targets.json's last line must name Locali's version, and
forma-commit.txt the commit of Forma's tag for the version that line names.

.PARAMETER Clean
Removes every build output first, and the temporary folders runs left in .sandbox/tmp, so the build starts from
nothing.

.PARAMETER Full
After the parts, packs the tool into artifacts/packages, checks the package against src/Forma.Locali/package-files.txt
and its symbol package against the .pdb files listed there, installs it from a local feed into a folder of its own
under .sandbox/tmp, and runs it over a sample project, clean and with a diagnostic.

.PARAMETER Linux
Runs the code part, and with -Full the package steps, in a Linux container of the .NET SDK the sibling Forma's
global.json pins, on a copy of both checkouts as their working trees hold them, with CI's runner's processors. The copy
builds from nothing each run. The run fails where it needs more memory, or writes more disk, than the budgets the README
states. The documents part runs on the machine.

.EXAMPLE
./build.ps1 -Part Documents

.EXAMPLE
./build.ps1 -Part Release

.EXAMPLE
./build.ps1 -Clean

.EXAMPLE
./build.ps1 -Full

.EXAMPLE
./build.ps1 -Part Code -Full

.EXAMPLE
./build.ps1 -Linux -Full
#>
[CmdletBinding()]
param(
    [ValidateSet('Documents', 'Code', 'Release')] [string[]] $Part = @('Documents', 'Code'),
    [switch] $Clean,
    [switch] $Full,
    [switch] $Linux
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$solution = Join-Path $root 'Forma.Locali.slnx'
$tests = @('tests/Forma.Locali.Engine.Tests', 'tests/Forma.Locali.Tests') | ForEach-Object { Join-Path $root $_ }
$artifacts = Join-Path $root 'artifacts'
$temporaryFolder = Join-Path $root '.sandbox/tmp'

# Each step says how long it took once the next one starts, or once the gate ends.
$stepClock = [System.Diagnostics.Stopwatch]::new()
$script:stepTitle = $null

function Complete-GateStep {
    if ($script:stepTitle) {
        Write-Host ('{0} took {1:N1} s' -f $script:stepTitle, $stepClock.Elapsed.TotalSeconds)
        $script:stepTitle = $null
    }
}

function Start-GateStep([string] $Title) {
    Complete-GateStep
    Write-Host $Title
    $script:stepTitle = $Title
    $stepClock.Restart()
}

if ($Part -contains 'Documents') {
    # The documents' check of the Dev Workflows release Locali follows, from the machine's checkout of its tag, which CI
    # runs as its documents action.
    Start-GateStep 'Checking the documents'' links'
    $documentCheck = Join-Path $HOME '.dev-workflows/v1.0.0-preview.17/actions/documents/Test-Document.ps1'
    if (-not (Test-Path -LiteralPath $documentCheck)) {
        throw "The documents' check of Dev Workflows v1.0.0-preview.17 isn't on the machine; clone it: git clone --quiet --depth 1 --branch v1.0.0-preview.17 https://github.com/AlonSoft-net/Dev-Workflows ~/.dev-workflows/v1.0.0-preview.17"
    }

    # The check sets an exit code only where it fails.
    $global:LASTEXITCODE = 0
    & $documentCheck -Root $root -Exclude '.git', '.sandbox', 'artifacts', 'bin', 'obj'
    if ($LASTEXITCODE -ne 0) {
        throw 'The documents give links that don''t resolve.'
    }
}

if ($Part -contains 'Release') {
    # A release is built against the Forma release it records: forma-targets.json's last line pairs Locali's version with
    # Forma's, and forma-commit.txt names the commit Forma's tag of that version names.
    Start-GateStep 'Holding the release to the Forma release it records'
    $localiVersion = "$(dotnet msbuild (Join-Path $root 'src/Forma.Locali/Forma.Locali.csproj') -getProperty:Version)".Trim()
    if ($LASTEXITCODE -ne 0) {
        throw 'Locali''s version couldn''t be read from its project.'
    }

    $recorded = @((Get-Content -Raw -LiteralPath (Join-Path $root 'forma-targets.json') | ConvertFrom-Json).releases) | Select-Object -Last 1
    if (-not $recorded -or $recorded.locali -cne $localiVersion) {
        throw "forma-targets.json's last line names no Forma release for Locali $localiVersion; add { ""locali"": ""$localiVersion"", ""forma"": ""<Forma's version>"" }."
    }

    # An annotated tag lists its own object, then the commit it tags, peeled.
    $tag = "v$($recorded.forma)"
    $refs = @(git ls-remote --tags https://github.com/FormaUI/Forma.git "refs/tags/$tag" "refs/tags/$tag^{}")
    if ($LASTEXITCODE -ne 0) {
        throw 'Forma''s tags couldn''t be read from GitHub.'
    }
    $tagged = @($refs | Where-Object { $_ -like '*^{}' }) + @($refs) | Select-Object -First 1
    if (-not $tagged) {
        throw "Forma has no tag $tag, so forma-targets.json names no Forma release for Locali $localiVersion."
    }

    $taggedCommit = ($tagged -split '\s+')[0]
    $pinnedCommit = (Get-Content -LiteralPath (Join-Path $root 'forma-commit.txt') -TotalCount 1).Trim()
    if ($pinnedCommit -ne $taggedCommit) {
        throw "Forma's $tag tags $taggedCommit, and forma-commit.txt names $pinnedCommit; move it to $taggedCommit."
    }
}

if ($Linux) {
    # The budgets the README states: CI's runner's processors, and the memory and the disk a run may take.
    $processors = 4
    $memoryBudget = 4GB
    $diskBudget = 1GB

    if ($Part -notcontains 'Code') {
        throw '-Linux runs the code part in a container, so -Part names Code.'
    }

    Start-GateStep 'Running the code in a Linux container'
    docker version --format '{{.Server.Version}}' *> $null
    if ($LASTEXITCODE -ne 0) {
        throw 'The Linux tier runs in Docker, whose engine isn''t running; start Docker Desktop.'
    }

    $forma = Join-Path (Split-Path $root -Parent) 'formaui-net'
    $sdk = (Get-Content -Raw -LiteralPath (Join-Path $forma 'global.json') | ConvertFrom-Json).sdk.version
    $fullSwitch = if ($Full) { '-Full' } else { '' }

    # The container copies each checkout's tracked files, and its untracked ones git doesn't ignore, and builds the copy in
    # a package cache of its own, as CI does. Whether the code part passed or not, it then says what the run took. It exits
    # with 4 where the kernel stopped one of its processes for want of memory, since the step that process ran fails
    # without saying why, and with 3 where the run wrote more than the disk budget.
    $script = Join-Path $temporaryFolder "linux-tier-$([guid]::NewGuid().ToString('N')).sh"
    New-Item -ItemType Directory -Force -Path $temporaryFolder | Out-Null
    Set-Content -LiteralPath $script -NoNewline -Value ((@(
                'set -eu'
                "git config --global --add safe.directory '*'"
                'copy() { mkdir -p "$2"; (cd "$1" && git ls-files -z --cached --others --exclude-standard | tar --null --ignore-failed-read -T - -cf -) | tar -xf - -C "$2"; }'
                'copy /mnt/locali /work/Forma.Locali'
                'copy /mnt/formaui-net /work/formaui-net'
                'cd /work/Forma.Locali'
                'status=0'
                "pwsh -NoProfile -File ./build.ps1 -Part Code $fullSwitch || status=`$?"
                'disk=$(du -sbc /work /root/.nuget/packages /tmp 2>/dev/null | tail -n 1 | cut -f 1)'
                'memory=$(cat /sys/fs/cgroup/memory.peak)'
                'stopped=$(awk ''$1 == "oom_kill" { print $2 }'' /sys/fs/cgroup/memory.events)'
                'echo "The run took $((disk / 1048576)) MB of disk and at most $((memory / 1048576)) MB of memory, its page cache included."'
                'if [ "$stopped" -gt 0 ]; then exit 4; fi'
                "if [ `"`$disk`" -gt $diskBudget ]; then exit 3; fi"
                'exit $status'
            ) -join "`n") + "`n")

    try {
        docker run --rm --name "locali-linux-$([guid]::NewGuid().ToString('N'))" --cpus $processors --memory $memoryBudget --memory-swap $memoryBudget `
            --volume "${root}:/mnt/locali:ro" --volume "${forma}:/mnt/formaui-net:ro" `
            "mcr.microsoft.com/dotnet/sdk:$sdk" bash "/mnt/locali/.sandbox/tmp/$(Split-Path $script -Leaf)"
        $status = $LASTEXITCODE
    }
    finally {
        Remove-Item -LiteralPath $script -Force
    }

    if ($status -eq 4 -or $status -eq 137) {
        throw "The run needed more than the $($memoryBudget / 1MB) MB of memory its budget allows, and the kernel stopped a process of it."
    }
    if ($status -eq 3) {
        throw "The run wrote more than the $($diskBudget / 1MB) MB of disk its budget allows."
    }
    if ($status -ne 0) {
        throw "The code part failed in the Linux container, with $status."
    }

    Complete-GateStep
    return
}

if ($Part -contains 'Code') {
    if ($Clean) {
        # Every bin and obj under the projects goes, with what dotnet clean alone leaves behind: the packed artifacts and
        # the folders runs left in .sandbox/tmp.
        Start-GateStep 'Cleaning'
        Get-ChildItem (Join-Path $root 'src'), (Join-Path $root 'tests') -Directory -Recurse -Include 'bin', 'obj' | Remove-Item -Recurse -Force
        foreach ($folder in $artifacts, $temporaryFolder) {
            if (Test-Path $folder) {
                Remove-Item $folder -Recurse -Force
            }
        }
    }

    Start-GateStep 'Building'
    dotnet build $solution -nologo
    if ($LASTEXITCODE -ne 0) {
        throw 'dotnet build failed.'
    }

    foreach ($project in $tests) {
        Start-GateStep "Testing $(Split-Path $project -Leaf)"
        dotnet test $project --no-build -nologo
        if ($LASTEXITCODE -ne 0) {
            throw "dotnet test failed for $(Split-Path $project -Leaf)."
        }
    }

    Start-GateStep 'Checking formatting'
    dotnet format $solution --verify-no-changes
    if ($LASTEXITCODE -ne 0) {
        throw 'dotnet format found changes to make; run: dotnet format Forma.Locali.slnx'
    }
}

if (-not $Full) {
    Complete-GateStep
    return
}

$tool = Join-Path $root 'src/Forma.Locali/Forma.Locali.csproj'
$inventory = Join-Path $root 'src/Forma.Locali/package-files.txt'
$packages = Join-Path $artifacts 'packages'

[xml] $toolProject = Get-Content $tool
$id = $toolProject.SelectSingleNode('//PropertyGroup/PackageId').InnerText
$version = $toolProject.SelectSingleNode('//PropertyGroup/Version').InnerText

Start-GateStep "Packing $id $version"
if (Test-Path $packages) {
    Remove-Item $packages -Recurse -Force
}
dotnet pack $tool -c Release -o $packages -nologo
if ($LASTEXITCODE -ne 0) {
    throw 'dotnet pack failed.'
}

# The files a package holds, leaving out its manifest and the parts of its container, which are NuGet's own.
function Get-PackageFile([string] $Path) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [System.IO.Compression.ZipFile]::OpenRead($Path)
    try {
        @($archive.Entries |
            Where-Object { $_.Name -and $_.FullName -notmatch '^(_rels/|package/|\[Content_Types\]\.xml$)' -and $_.FullName -notlike '*.nuspec' } |
            ForEach-Object FullName)
    }
    finally {
        $archive.Dispose()
    }
}

Start-GateStep 'Checking the package against its inventory'
$listed = @(Get-Content $inventory | Where-Object { $_ -and -not $_.StartsWith('#') })
$held = Get-PackageFile (Join-Path $packages "$id.$version.nupkg")
$missing = @($listed | Where-Object { $_ -cnotin $held })
$unlisted = @($held | Where-Object { $_ -cnotin $listed })
if ($missing.Count -gt 0 -or $unlisted.Count -gt 0) {
    throw "The package doesn't match $inventory. Missing from the package: $($missing -join ', '). Held but not listed: $($unlisted -join ', ')."
}

$symbols = Get-PackageFile (Join-Path $packages "$id.$version.snupkg")
$listedSymbols = @($listed | Where-Object { $_ -like '*.pdb' })
if (@($symbols | Where-Object { $_ -cnotin $listedSymbols }).Count -gt 0 -or @($listedSymbols | Where-Object { $_ -cnotin $symbols }).Count -gt 0) {
    throw "The symbol package holds $($symbols -join ', '), where $inventory lists $($listedSymbols -join ', ')."
}

# A folder under .sandbox/tmp with build files MSBuild and the compiler read before the checkout's, a feed of the packages
# just packed, and a package cache and a CLI home of its own, whose local-tool cache records where each installed tool
# lives, so the tool run is the one packed and nothing of the checkout's or the machine's reaches it.
Start-GateStep 'Installing the package into a consumer of its own and running it'
$consumer = Join-Path $temporaryFolder "locali-package-$([guid]::NewGuid().ToString('N'))"
$sample = Join-Path $consumer 'Sample'
$previousPackages = $env:NUGET_PACKAGES
$previousCliHome = $env:DOTNET_CLI_HOME
New-Item -ItemType Directory -Path $sample | Out-Null
Set-Content -Path (Join-Path $consumer 'Directory.Build.props') -Value '<Project />'
Set-Content -Path (Join-Path $consumer 'Directory.Build.targets') -Value '<Project />'
Set-Content -Path (Join-Path $consumer '.editorconfig') -Value 'root = true'

try {
    $env:NUGET_PACKAGES = Join-Path $consumer 'packages'
    $env:DOTNET_CLI_HOME = $consumer
    Set-Content -Path (Join-Path $consumer 'nuget.config') -Value @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="release" value="$packages" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
"@
    Set-Content -Path (Join-Path $sample 'Sample.csproj') -Value @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
</Project>
'@
    Set-Content -Path (Join-Path $sample 'Widget.cs') -Value 'namespace Sample; public sealed class Widget;'

    Push-Location $consumer
    try {
        dotnet new tool-manifest | Out-Null
        dotnet tool install $id --version $version | Out-Null
        if ($LASTEXITCODE -ne 0) {
            throw "Installing $id $version from $packages failed."
        }

        $output = dotnet tool run locali --path (Join-Path $sample 'Sample.csproj') 2>&1 | Out-String
        if ($LASTEXITCODE -ne 0) {
            throw "The installed tool exited $LASTEXITCODE over a clean sample, where it exits 0: $output"
        }

        # A culture-named file without its $localization entry is the one a localization file must carry.
        New-Item -ItemType Directory -Path (Join-Path $sample '.locales') | Out-Null
        Set-Content -Path (Join-Path $sample '.locales/he.json') -Value '{ "Today": "Today" }'

        $output = dotnet tool run locali --path (Join-Path $sample 'Sample.csproj') 2>&1 | Out-String
        if ($LASTEXITCODE -ne 1 -or $output -notmatch 'LOC0101') {
            throw "The installed tool exited $LASTEXITCODE over a sample with a file lacking `$localization, where it exits 1 reporting LOC0101: $output"
        }
    }
    finally {
        Pop-Location
    }
}
finally {
    $env:NUGET_PACKAGES = $previousPackages
    $env:DOTNET_CLI_HOME = $previousCliHome
    Remove-Item $consumer -Recurse -Force -ErrorAction SilentlyContinue
}

Complete-GateStep
Write-Host "Verified $id $version"

# The sample's run with a diagnostic left its exit code of 1 as the last one, which would otherwise be the script's.
exit 0
