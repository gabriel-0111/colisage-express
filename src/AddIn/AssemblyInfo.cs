using System.Reflection;
using System.Runtime.InteropServices;

[assembly: AssemblyTitle("Colisage Express — add-in SolidWorks")]
[assembly: AssemblyProduct("Colisage Express")]
[assembly: AssemblyCompany(CalageMeubles.Core.Auteur.Nom)]
[assembly: AssemblyCopyright(CalageMeubles.Core.Auteur.DroitsReservesFr)]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.47.0.0")]
[assembly: AssemblyInformationalVersion("1.47.0")]

// Seule la classe CalageAddin est exposée à COM (elle porte [ComVisible(true)]).
[assembly: ComVisible(false)]
