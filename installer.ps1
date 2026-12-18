#Requires -RunAsAdministrator
<#
  Enregistre l'add-in « Calage de meubles » dans SolidWorks.
  À lancer dans un PowerShell ouvert « en tant qu'administrateur », après .\build.ps1.

  L'add-in est chargé depuis le dossier bin de ce projet : placez d'abord le projet
  à un emplacement définitif (par exemple C:\Outils\CalageMeubles).
#>
$ErrorActionPreference = 'Stop'
$dll = Join-Path $PSScriptRoot 'bin\CalageMeubles.AddIn.dll'
if (-not (Test-Path $dll)) { throw "Introuvable : $dll. Compilez d'abord avec .\build.ps1." }

$regasm = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe'
& $regasm /codebase /nologo $dll
if ($LASTEXITCODE -ne 0) { throw "L'enregistrement (RegAsm) a échoué." }

Write-Host ""
Write-Host "Add-in enregistré depuis $dll" -ForegroundColor Green
Write-Host "Redémarrez SolidWorks : l'onglet « Calage de meubles » apparaît dans le volet des tâches."
Write-Host "Activation / désactivation : Outils > Compléments > Calage de meubles."
