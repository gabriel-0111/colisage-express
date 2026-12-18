<#
  Compile l'add-in « Colisage Express » sans Visual Studio, avec le compilateur C# fourni par Windows (.NET Framework 4.x).

  Produit dans .\bin :
    CalageMeubles.Core.dll     moteur de calcul (sans dépendance à SolidWorks)
    CalageMeubles.Tests.exe    tests automatiques (lancés à chaque compilation)
    CalageMeubles.AddIn.dll    l'add-in SolidWorks
    CalageMeubles.Apercu.exe   le panneau seul, pour l'essayer sans SolidWorks

  dans .\obj\obfusque : les mêmes fichiers obscurcis (Obfuscar), et Mapping.txt (à garder pour soi)

  et dans .\dist :
    Installer-ColisageExpress.exe   programme d'installation en un seul fichier (moteur et add-in obscurcis)

  Utilisation :
    .\build.ps1
    .\build.ps1 -SolidWorks "D:\SOLIDWORKS Corp\SOLIDWORKS"   # si SolidWorks est installé ailleurs
#>
param(
    [string]$SolidWorks = "C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS",
    [switch]$SansTests,
    [switch]$SansObscurcissement
)

$ErrorActionPreference = 'Stop'
$racine = $PSScriptRoot
$bin = Join-Path $racine 'bin'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "Compilateur introuvable : $csc (.NET Framework 4.8 requis)." }

New-Item -ItemType Directory -Force -Path $bin | Out-Null
$commun = @('/nologo', '/codepage:65001', '/optimize+', '/debug:pdbonly', '/warn:4')

function Invoke-Compilation([string]$nom, [string[]]$arguments) {
    Write-Host "Compilation de $nom..." -ForegroundColor Cyan
    $sortie = & $csc @commun @arguments
    $code = $LASTEXITCODE
    $sortie | Where-Object { $_ -and $_ -notmatch 'only supports language versions up to C# 5|https://go.microsoft.com/fwlink|Microsoft \(R\)|Copyright \(C\)' } | ForEach-Object { Write-Host "  $_" }
    if ($code -ne 0) { throw "Échec de la compilation de $nom." }
}

function Get-Sources([string]$dossier) {
    return @(Get-ChildItem -Path (Join-Path $racine $dossier) -Filter *.cs | ForEach-Object { $_.FullName })
}

$core = Join-Path $bin 'CalageMeubles.Core.dll'
Invoke-Compilation 'CalageMeubles.Core.dll' (@('/target:library', "/out:$core", '/r:System.Runtime.Serialization.dll', '/r:System.Xml.dll', '/r:System.IO.Compression.dll') + (Get-Sources 'src\Core'))

$tests = Join-Path $bin 'CalageMeubles.Tests.exe'
Invoke-Compilation 'CalageMeubles.Tests.exe' (@('/target:exe', "/out:$tests", "/r:$core", '/r:System.IO.Compression.dll', '/r:System.Xml.dll', '/r:System.Xml.Linq.dll') + (Get-Sources 'tests'))

if (-not $SansTests) {
    Write-Host "Lancement des tests..." -ForegroundColor Cyan
    & $tests
    if ($LASTEXITCODE -ne 0) { throw "Des tests ont échoué." }
}

$redist = Join-Path $SolidWorks 'api\redist'
$interops = @('SolidWorks.Interop.sldworks.dll', 'SolidWorks.Interop.swconst.dll', 'SolidWorks.Interop.swpublished.dll')
foreach ($dll in $interops) {
    if (-not (Test-Path (Join-Path $redist $dll))) { throw "Introuvable : $(Join-Path $redist $dll). Indiquez le dossier de SolidWorks avec -SolidWorks." }
    Copy-Item (Join-Path $redist $dll) $bin -Force
}

$addin = Join-Path $bin 'CalageMeubles.AddIn.dll'
$refsAddin = @("/r:$core", '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll') + ($interops | ForEach-Object { "/r:" + (Join-Path $bin $_) })
Invoke-Compilation 'CalageMeubles.AddIn.dll' (@('/target:library', "/out:$addin") + $refsAddin + (Get-Sources 'src\AddIn') + (Get-Sources 'src\Commun'))

$apercu = Join-Path $bin 'CalageMeubles.Apercu.exe'
Invoke-Compilation 'CalageMeubles.Apercu.exe' (@('/target:winexe', "/out:$apercu", "/r:$core", "/r:$addin", '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll') + (Get-Sources 'src\Apercu'))

# Programme d'installation en un seul fichier : l'add-in, le moteur et les DLL d'interopérabilité y sont embarqués (compressés).
function Compress-Fichier([string]$source, [string]$cible) {
    $entree = [IO.File]::OpenRead($source)
    try {
        $sortie = [IO.File]::Create($cible)
        try {
            $gzip = New-Object IO.Compression.GZipStream($sortie, [IO.Compression.CompressionLevel]::Optimal)
            try { $entree.CopyTo($gzip) } finally { $gzip.Dispose() }
        } finally { $sortie.Dispose() }
    } finally { $entree.Dispose() }
}

# Obscurcissement (Obfuscar, voir obfuscar.xml) : le moteur et l'add-in livrés deviennent difficiles à relire une fois
# décompilés. Les tests sont relancés sur le code obscurci, et c'est lui que l'installateur embarque.
$livres = $bin
if (-not $SansObscurcissement) {
    $obfuscar = Join-Path $racine 'outils\obfuscar\Obfuscar.Console.exe'
    if (-not (Test-Path $obfuscar)) {
        throw "Obfuscar introuvable : $obfuscar. Téléchargez le paquet NuGet Obfuscar 2.2.50 (nuget.org) et copiez son dossier tools dans outils\obfuscar, ou compilez avec -SansObscurcissement."
    }
    $obfusque = Join-Path $racine 'obj\obfusque'
    if (Test-Path $obfusque) { Remove-Item $obfusque -Recurse -Force }
    Write-Host "Obscurcissement du moteur et de l'add-in..." -ForegroundColor Cyan
    Push-Location $racine
    try { $sortie = & $obfuscar (Join-Path $racine 'obfuscar.xml'); $code = $LASTEXITCODE } finally { Pop-Location }
    if ($code -ne 0) { $sortie | ForEach-Object { Write-Host "  $_" }; throw "Échec de l'obscurcissement." }
    # Les DLL de SolidWorks sont lues depuis bin, à côté des assemblages obscurcis.
    foreach ($dll in $interops) { Copy-Item (Join-Path $bin $dll) $obfusque -Force }
    if (-not $SansTests) {
        # Contrôle du code obscurci : l'aperçu obscurci calcule le profil de démonstration et dessine tous ses écrans.
        Write-Host "Contrôle du code obscurci (aperçu complet)..." -ForegroundColor Cyan
        $controle = Join-Path $racine 'obj\controle-obfusque'
        if (Test-Path $controle) { Remove-Item $controle -Recurse -Force }
        New-Item -ItemType Directory -Force -Path $controle | Out-Null
        $p = Start-Process (Join-Path $obfusque 'CalageMeubles.Apercu.exe') -ArgumentList "--capture `"$controle`"" -Wait -PassThru
        $images = @(Get-ChildItem $controle -Filter *.png).Count
        if ($p.ExitCode -ne 0 -or $images -lt 20) { throw "Le code obscurci ne fonctionne pas (aperçu : code $($p.ExitCode), $images images)." }
        Write-Host "  $images écrans dessinés par le code obscurci" -ForegroundColor Green
    }
    $livres = $obfusque
}

$paquet = Join-Path $racine 'obj\paquet'
New-Item -ItemType Directory -Force -Path $paquet | Out-Null
Get-ChildItem -Path $paquet -Filter *.gz | Remove-Item -Force
$ressources = @()
foreach ($nom in @('CalageMeubles.AddIn.dll', 'CalageMeubles.Core.dll') + $interops) {
    $gz = Join-Path $paquet "$nom.gz"
    Compress-Fichier (Join-Path $livres $nom) $gz
    $ressources += "/resource:$gz,CalageMeubles.Fichier.$nom.gz"
}

# Icône de l'installateur, dessinée par le même code que son bandeau.
$outilIcone = Join-Path $racine 'obj\GenererIcone.exe'
$icone = Join-Path $racine 'obj\installeur.ico'
Invoke-Compilation 'GenererIcone.exe' (@('/target:exe', "/out:$outilIcone", '/r:System.Drawing.dll') + (Get-Sources 'src\Outils') + @((Join-Path $racine 'src\Commun\Theme.cs')))
& $outilIcone $icone | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Échec de la création de l'icône." }

$dist = Join-Path $racine 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
$installeur = Join-Path $dist 'Installer-ColisageExpress.exe'
$manifeste = Join-Path $racine 'src\Installateur\app.manifest'
Invoke-Compilation 'Installer-ColisageExpress.exe' (@('/target:winexe', '/platform:x64', "/out:$installeur", "/win32manifest:$manifeste", "/win32icon:$icone", '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll') + $ressources + (Get-Sources 'src\Installateur') + (Get-Sources 'src\Commun'))
Remove-Item (Join-Path $dist '*.pdb') -Force -ErrorAction SilentlyContinue

Write-Host ""
Write-Host "Compilation terminée dans $bin" -ForegroundColor Green
Write-Host ("Programme d'installation : {0} ({1:N1} Mo)" -f $installeur, ((Get-Item $installeur).Length / 1MB)) -ForegroundColor Green
