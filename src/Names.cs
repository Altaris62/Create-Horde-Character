using System;
using System.Text;

namespace HordeCreator
{
    /// <summary>Génère des noms aléatoires valides pour WoW (lettres uniquement, 4 à 12 caractères, majuscule initiale).</summary>
    public static class Names
    {
        static readonly Random rnd = new Random();
        static readonly string[] Starts = { "Gro", "Thra", "Kar", "Zug", "Mor", "Dra", "Gul", "Rok", "Vol", "Nar", "Ush", "Gar",
                                            "Kro", "Zar", "Thu", "Bru", "Mak", "Ora", "Sha", "Gri", "Tor", "Ur", "Az", "Ka", "Vex", "Jin", "Ras" };
        static readonly string[] Mids = { "", "", "ga", "ru", "o", "ma", "za", "ra", "u", "na", "ka", "e", "i" };
        static readonly string[] Ends = { "k", "g", "sh", "th", "ar", "ok", "ug", "ash", "rok", "gan", "mar", "dar", "osh", "ka", "ra", "zul", "nak" };

        public static string Next()
        {
            for (int tries = 0; tries < 100; tries++)
            {
                string s = (Starts[rnd.Next(Starts.Length)] + Mids[rnd.Next(Mids.Length)] + Ends[rnd.Next(Ends.Length)]).ToLowerInvariant();
                if (s.Length < 4 || s.Length > 12 || HasTriple(s)) continue;
                return char.ToUpperInvariant(s[0]) + s.Substring(1);
            }
            return "Grommash";
        }

        static bool HasTriple(string s)
        {
            for (int i = 2; i < s.Length; i++) if (s[i] == s[i - 1] && s[i] == s[i - 2]) return true;
            return false;
        }

        public static string Expand(string template, string nom, string nom2)
        {
            if (string.IsNullOrEmpty(template)) return template;
            return template.Replace("{nom}", nom).Replace("{nom2}", nom2);
        }
    }
}
