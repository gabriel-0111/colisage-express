#Requires -RunAsAdministrator
<#
  Retire l'add-in « Calage de meubles » de SolidWorks (fermez SolidWorks avant).
  Les profils enregistrés (%APPDATA%\CalageMeubles\Profils) sont conservés.
#>
$ErrorActionPreference = 'Stop'
$dll = Join-Path $PSScriptRoot 'bin\CalageMeubles.AddIn.dll'
if (-not (Test-Path $dll)) { throw "Introuvable : $dll" }

$regasm = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe'
& $regasm /unregister /nologo $dll
if ($LASTEXITCODE -ne 0) { throw "La désinscription (RegAsm) a échoué." }
Write-Host "Add-in retiré de SolidWorks." -ForegroundColor Green
