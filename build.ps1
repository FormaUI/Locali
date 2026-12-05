<#
.SYNOPSIS
Runs the fast gate: checks the documents' links, builds the solution, runs its tests, and checks its formatting. With
-Full, runs the full gate, which also packs the tool and verifies the package as a consumer receives it. Each step says
how long it took.

.PARAMETER Part
The parts of the fast gate it runs, every part unless named: Documents, that every link and anchor the repository's
documents give resolves, and Code, the build, the tests and the format check.

.PARAMETER Clean
Removes every build output first, and the temporary folders runs left in .sandbox/tmp, so the build starts from
nothing.

.PARAMETER Full
Runs every part, then packs the tool into artifacts/packages, checks the package against
src/Forma.Locali/package-files.txt and its symbol package against the .pdb files listed there, installs it from a local
feed into a folder of its own under .sandbox/tmp, and runs it over a sample project, clean and with a diagnostic.

.EXAMPLE
./build.ps1 -Part Documents

.EXAMPLE
./build.ps1 -Clean

.EXAMPLE
./build.ps1 -Full
#>
[CmdletBinding()]
param(
    [ValidateSet('Documents', 'Code')] [string[]] $Part = @('Documents', 'Code'),
    [switch] $Clean,
    [switch] $Full
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if ($Full -and $PSBoundParameters.ContainsKey('Part')) {
    throw '-Full runs every part, so it takes no -Part.'
}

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

# The lines of a document outside its fenced code blocks, which hold neither headings nor links.
function Get-ProseLine([string] $Path) {
    $fenced = $false
    foreach ($line in [System.IO.File]::ReadAllLines($Path)) {
        if ($line -match '^\s*(```|~~~)') {
            $fenced = -not $fenced
        }
        elseif (-not $fenced) {
            $line
        }
    }
}

# The anchors GitHub gives a document: each heading's slug, numbered from the second time it repeats, and each explicit
# id.
function Get-DocumentAnchor([string] $Path) {
    $anchors = [System.Collections.Generic.HashSet[string]]::new()
    $repeats = @{}
    foreach ($line in Get-ProseLine $Path) {
        if ($line -match '^#{1,6}\s+(.+?)\s*#*\s*$') {
            $text = $Matches[1] -replace '\[([^\]]*)\]\([^)]*\)', '$1'
            $slug = ($text.ToLowerInvariant() -replace '[^\p{L}\p{Mn}\p{Nd}\p{Pc} -]', '') -replace ' ', '-'
            $count = if ($repeats.ContainsKey($slug)) { $repeats[$slug] } else { 0 }
            $repeats[$slug] = $count + 1
            $null = $anchors.Add($(if ($count -eq 0) { $slug } else { "$slug-$count" }))
        }

        foreach ($match in [regex]::Matches($line, '<a\s+(?:id|name)="([^"]+)"')) {
            $null = $anchors.Add($match.Groups[1].Value)
        }
    }

    , $anchors
}

if ($Part -contains 'Documents') {
    Start-GateStep 'Checking the documents'' links'

    # The repository's documents, past git's own folder, the ignored .sandbox and every build output.
    $documents = @(Get-ChildItem -LiteralPath $root -Filter '*.md' -File -Recurse |
            Where-Object { [System.IO.Path]::GetRelativePath($root, $_.FullName).Replace('\', '/') -notmatch '^(\.git|\.sandbox|artifacts)/|(^|/)(bin|obj)/' } |
            Sort-Object FullName)
    $anchors = @{}
    $problems = [System.Collections.Generic.List[string]]::new()
    $linkCount = 0

    foreach ($document in $documents) {
        $name = [System.IO.Path]::GetRelativePath($root, $document.FullName).Replace('\', '/')
        foreach ($line in Get-ProseLine $document.FullName) {
            # A link written inside inline code is text.
            $prose = $line -replace '`[^`]*`', ''
            foreach ($match in [regex]::Matches($prose, '\[[^\]]*\]\(([^)\s]+)(?:\s+"[^"]*")?\)')) {
                $target = $match.Groups[1].Value
                $linkCount++
                if ($target -match '^(https?|mailto):') {
                    continue
                }

                $path, $fragment = $target -split '#', 2
                $resolved = if ($path) {
                    [System.IO.Path]::GetFullPath((Join-Path $document.DirectoryName ([uri]::UnescapeDataString($path))))
                }
                else {
                    $document.FullName
                }

                if (-not (Test-Path -LiteralPath $resolved)) {
                    $problems.Add("$name links to $target, and $path doesn't exist")
                }
                elseif ($fragment -and $resolved.EndsWith('.md')) {
                    if (-not $anchors.ContainsKey($resolved)) {
                        $anchors[$resolved] = Get-DocumentAnchor $resolved
                    }

                    if (-not $anchors[$resolved].Contains($fragment)) {
                        $problems.Add("$name links to $target, and its document has no heading or id #$fragment")
                    }
                }
            }
        }
    }

    if ($problems.Count -gt 0) {
        throw "The documents give links that don't resolve:`n$($problems -join "`n")"
    }

    Write-Host "Checked $($documents.Count) documents and the $linkCount links they give."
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
