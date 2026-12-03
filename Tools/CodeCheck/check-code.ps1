# Compiles Assets/_Project scripts outside Unity; reports errors and .editorconfig warnings.
# Runtime scripts are built twice: as in the Editor, and as in a player build (UNITY_EDITOR off), so code under
# #if UNITY_ANDROID && !UNITY_EDITOR is checked too.
# Run from the project root: powershell -ExecutionPolicy Bypass -File Tools/CodeCheck/check-code.ps1
# Needs the .NET SDK and Unity-generated csproj files.
param([switch]$ErrorsOnly)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..')).Path
$work = Join-Path $root 'Temp\CodeCheck'
$scripts = Join-Path $root 'Assets\_Project\Scripts'
New-Item -ItemType Directory -Force $work | Out-Null

# Copies a Unity csproj to Temp with absolute paths and a glob, so files Unity has not listed yet are checked.
function New-CheckProject([string]$source, [string]$target, [bool]$editor, [string]$runtimeProject, [bool]$player = $false)
{
    $path = Join-Path $root $source
    if (-not (Test-Path -LiteralPath $path)) { throw "$source not found: open the project in Unity once so it generates the csproj files." }
    $xml = [xml](Get-Content $path -Raw)
    $absolute = { param([string]$p) if ([IO.Path]::IsPathRooted($p)) { $p } else { [IO.Path]::Combine($root, $p) } }

    foreach ($n in @($xml.SelectNodes('//Compile')))
    {
        if ($n.GetAttribute('Include') -like 'Assets\_Project\*') { [void]$n.ParentNode.RemoveChild($n) }
        else { $n.SetAttribute('Include', [string](& $absolute $n.GetAttribute('Include'))) }
    }
    foreach ($n in @($xml.SelectNodes('//Analyzer'))) { $n.SetAttribute('Include', [string](& $absolute $n.GetAttribute('Include'))) }
    foreach ($n in @($xml.SelectNodes('//HintPath'))) { $n.InnerText = [string](& $absolute $n.InnerText) }
    foreach ($n in @($xml.SelectNodes('//ProjectReference'))) { $n.SetAttribute('Include', $runtimeProject) }
    if ($player)  # no editor defines and no editor assemblies, as in a player build
    {
        foreach ($n in @($xml.SelectNodes('//DefineConstants')))
        {
            $n.InnerText = (($n.InnerText -split ';') | Where-Object { $_ -notlike 'UNITY_EDITOR*' }) -join ';'
        }
        foreach ($n in @($xml.SelectNodes("//Reference[starts-with(@Include, 'UnityEditor')]"))) { [void]$n.ParentNode.RemoveChild($n) }
    }

    $group = $xml.CreateElement('ItemGroup')
    $compile = $xml.CreateElement('Compile')
    if ($editor)
    {
        $compile.SetAttribute('Include', "$scripts\**\Editor\**\*.cs")
    }
    else
    {
        $compile.SetAttribute('Include', "$scripts\**\*.cs")
        $compile.SetAttribute('Exclude', "$scripts\**\Editor\**")
    }
    [void]$group.AppendChild($compile)
    # Both groups go before the SDK targets, which read them when they load (.editorconfig lookup, documentation file).
    $targets = $xml.SelectSingleNode("//Import[contains(@Project, 'Sdk.targets')]")
    $insert = { param($node) if ($targets -ne $null) { [void]$targets.ParentNode.InsertBefore($node, $targets) } else { [void]$xml.Project.AppendChild($node) } }
    & $insert $group

    $props = $xml.CreateElement('PropertyGroup')
    # Documentation file on: needed for unused-using warnings (IDE0005); missing-XML-comment warnings off.
    foreach ($kv in @(@('EnforceCodeStyleInBuild', 'true'), @('RunAnalyzersDuringBuild', 'true'), @('NuGetAudit', 'false'),
                      @('GenerateDocumentationFile', 'true'), @('NoWarn', '$(NoWarn);1591;1573'),
                      @('OutputPath', $(if ($player) { 'Temp\bin\Player\' } else { 'Temp\bin\Debug\' }))))
    {
        $e = $xml.CreateElement($kv[0]); $e.InnerText = $kv[1]; [void]$props.AppendChild($e)
    }
    & $insert $props

    $out = Join-Path $work $target
    $xml.Save($out)
    return $out
}

$runtime = New-CheckProject 'Assembly-CSharp.csproj' 'Runtime.csproj' $false ''
$editorProj = New-CheckProject 'Assembly-CSharp-Editor.csproj' 'Editor.csproj' $true $runtime
$playerProj = New-CheckProject 'Assembly-CSharp.csproj' 'Player.csproj' $false '' $true

# Builds both projects; one line per diagnostic, paths relative to the root.
$lines = foreach ($p in @($runtime, $editorProj, $playerProj))
{
    dotnet build $p -nologo -v q -clp:NoSummary 2>&1 | ForEach-Object { "$_" }
}
$found = $lines |
    Where-Object { $_ -match ': (error|warning) [A-Z]+\d+:' } |
    ForEach-Object { ($_ -replace '\s*\[[^\]]+\]$', '').Replace("$root\", '') } |
    Where-Object { $_ -match ': error ' -or $_ -like 'Assets\_Project\*' } |
    Sort-Object -Unique

$errors = @($found | Where-Object { $_ -match ': error ' })
$warnings = @($found | Where-Object { $_ -match ': warning ' })

foreach ($e in $errors) { Write-Host $e -ForegroundColor Red }
if (-not $ErrorsOnly) { foreach ($w in $warnings) { Write-Host $w -ForegroundColor Yellow } }
Write-Host ("{0} error(s), {1} warning(s)" -f $errors.Count, $warnings.Count) -ForegroundColor $(if ($errors.Count) { 'Red' } elseif ($warnings.Count) { 'Yellow' } else { 'Green' })
exit $(if ($errors.Count) { 1 } else { 0 })
