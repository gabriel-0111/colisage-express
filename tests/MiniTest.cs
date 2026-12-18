using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;

namespace CalageMeubles.Tests
{
    /// <summary>Marque une méthode publique statique comme test.</summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TestAttribute : Attribute
    {
        public TestAttribute(string description)
        {
            Description = description;
        }

        public string Description { get; private set; }
    }

    public class EchecTest : Exception
    {
        public EchecTest(string message) : base(message) { }
    }

    public static class Verif
    {
        public static void Egal<T>(T attendu, T obtenu, string quoi)
        {
            if (!EqualityComparer<T>.Default.Equals(attendu, obtenu))
                throw new EchecTest(string.Format("{0} : attendu « {1} », obtenu « {2} »", quoi, Texte(attendu), Texte(obtenu)));
        }

        public static void Liste<T>(IEnumerable<T> attendu, IEnumerable<T> obtenu, string quoi)
        {
            string a = string.Join(", ", attendu), o = string.Join(", ", obtenu);
            if (a != o)
                throw new EchecTest(string.Format("{0} : attendu [{1}], obtenu [{2}]", quoi, a, o));
        }

        public static void Vrai(bool condition, string quoi)
        {
            if (!condition)
                throw new EchecTest(quoi);
        }

        public static void Contient(string texte, string morceau, string quoi)
        {
            if (texte == null || texte.IndexOf(morceau, StringComparison.Ordinal) < 0)
                throw new EchecTest(string.Format("{0} : « {1} » ne contient pas « {2} »", quoi, texte, morceau));
        }

        public static TException Leve<TException>(Action action, string quoi) where TException : Exception
        {
            try
            {
                action();
            }
            catch (TException ex)
            {
                return ex;
            }
            catch (Exception ex)
            {
                throw new EchecTest(string.Format("{0} : exception {1} au lieu de {2} ({3})", quoi, ex.GetType().Name, typeof(TException).Name, ex.Message));
            }
            throw new EchecTest(string.Format("{0} : aucune exception levée, {1} attendue", quoi, typeof(TException).Name));
        }

        private static string Texte(object o)
        {
            return o == null ? "(vide)" : o.ToString();
        }
    }

    public static class Programme
    {
        public static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            var tests = typeof(Programme).Assembly.GetTypes()
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
                .Select(m => new { Methode = m, Attribut = (TestAttribute)m.GetCustomAttributes(typeof(TestAttribute), false).FirstOrDefault() })
                .Where(x => x.Attribut != null)
                .OrderBy(x => x.Methode.DeclaringType.Name)
                .ThenBy(x => x.Methode.MetadataToken)
                .ToList();

            int reussis = 0, echoues = 0;
            string classe = null;
            foreach (var t in tests)
            {
                if (t.Methode.DeclaringType.Name != classe)
                {
                    classe = t.Methode.DeclaringType.Name;
                    Console.WriteLine();
                    Console.WriteLine(classe);
                }
                try
                {
                    t.Methode.Invoke(null, null);
                    reussis++;
                    Console.WriteLine("  [OK]    " + t.Attribut.Description);
                }
                catch (TargetInvocationException ex)
                {
                    echoues++;
                    Exception cause = ex.InnerException ?? ex;
                    Console.WriteLine("  [ÉCHEC] " + t.Attribut.Description);
                    Console.WriteLine("          " + cause.Message);
                    if (!(cause is EchecTest))
                        Console.WriteLine(cause.StackTrace);
                }
            }

            Console.WriteLine();
            Console.WriteLine(string.Format("{0} test(s) réussi(s), {1} échec(s).", reussis, echoues));
            return echoues == 0 ? 0 : 1;
        }
    }
}
