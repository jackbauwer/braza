# Compila o BRASA com o compilador C# das Ferramentas de Build do Visual Studio (já instaladas).
param([string]$Out = "BRASA.exe", [string[]]$Src = @("src\*.cs"))
$ErrorActionPreference = "Stop"
Push-Location $PSScriptRoot
try {
    $vs = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -all -products * -property installationPath | Select-Object -First 1
    $csc = "$vs\MSBuild\Current\Bin\Roslyn\csc.exe"
    if (-not (Test-Path $csc)) { throw "csc.exe (Roslyn) nao encontrado" }
    $fw = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
    $refs = "mscorlib", "System", "System.Core", "System.Drawing" | ForEach-Object { "-r:$fw\$_.dll" }
    & $csc -nologo -noconfig -nostdlib -unsafe -optimize+ -debug- -langversion:latest -platform:x64 -target:winexe $refs "-out:$Out" $Src
    if ($LASTEXITCODE) { throw "Falha na compilacao" }
    Get-Item $Out | Select-Object FullName, Length
} finally { Pop-Location }
