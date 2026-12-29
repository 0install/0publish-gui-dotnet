# Sets the Zero Install .NET version in the project file, along with the NanoByte.Common version it depends on.
Param ([Parameter(Mandatory)] [String]$Version)
$ErrorActionPreference = "Stop"
pushd $PSScriptRoot

$tempDir = Join-Path ([IO.Path]::GetTempPath()) ([Guid]::NewGuid())
try {
    dotnet nuget locals http-cache --clear
    dotnet package download "ZeroInstall.Model@$Version" --prerelease --output $tempDir --verbosity quiet
    if ($LASTEXITCODE -ne 0) {throw "Exit Code: $LASTEXITCODE"}

    [xml]$nuspec = Get-Content "$tempDir\zeroinstall.model\$Version\zeroinstall.model.nuspec"
    $nanoByteCommonVersion = $nuspec.package.metadata.dependencies.group.dependency |
        Where-Object id -eq "NanoByte.Common" | Select-Object -First 1 -ExpandProperty version
    if (!$nanoByteCommonVersion) {throw "ZeroInstall.Model $Version has no dependency on NanoByte.Common"}

    $projectFile = (Get-Item "$PSScriptRoot\*.csproj").FullName
    $project = [IO.File]::ReadAllText($projectFile) `
        -replace '(?<=<PackageReference Include="ZeroInstall\.[^"]*" Version=")[^"]*', $Version `
        -replace '(?<=<PackageReference Include="NanoByte\.Common[^"]*" Version=")[^"]*', $nanoByteCommonVersion
    [IO.File]::WriteAllText($projectFile, $project, [Text.Encoding]::UTF8) # Keep BOM
} finally {
    if (Test-Path $tempDir) {Remove-Item -Recurse -Force $tempDir}
    popd
}
