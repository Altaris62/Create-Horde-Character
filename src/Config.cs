using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;

namespace HordeCreator
{
    public class Step : INotifyPropertyChanged
    {
        string nom, texte; double x, y; int delai;
        /// <summary>Texte tapé après le clic. {nom} et {nom2} = noms aléatoires générés à chaque essai.</summary>
        public string Texte { get { return texte; } set { texte = value; Changed("Texte"); } }
        public string Nom { get { return nom; } set { nom = value; Changed("Nom"); } }
        /// <summary>Position horizontale relative à la fenêtre WoW (0 à 1).</summary>
        public double X { get { return x; } set { x = value; Changed("X"); } }
        public double Y { get { return y; } set { y = value; Changed("Y"); } }
        public int DelaiMs { get { return delai; } set { delai = value; Changed("DelaiMs"); } }

        public event PropertyChangedEventHandler PropertyChanged;
        void Changed(string p) { if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(p)); }

        public Step Clone() { Step s = new Step(); s.Nom = Nom; s.X = X; s.Y = Y; s.DelaiMs = DelaiMs; s.Texte = Texte; return s; }
    }

    public class Config
    {
        public static readonly string Dir = AppDomain.CurrentDomain.BaseDirectory;
        public static readonly string FilePath = Path.Combine(Dir, "config.ini");
        public static readonly string LockedPng = Path.Combine(Dir, "zone_verrou.png");
        public static readonly string SuccessPng = Path.Combine(Dir, "zone_succes.png");

        public string WowTitle = "World of Warcraft";
        public int IntervalSec = 6;
        public int CheckDelayMs = 2500;
        public int ThresholdPct = 90;
        public int JitterPct = 25;
        public string Webhook = "";
        public RectangleF LockedRect = RectangleF.Empty;
        public RectangleF SuccessRect = RectangleF.Empty;
        public BindingList<Step> AttemptSteps = new BindingList<Step>();
        public BindingList<Step> ResetSteps = new BindingList<Step>();

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static Config Load()
        {
            Config c = new Config();
            if (!File.Exists(FilePath)) return c;
            foreach (string raw in File.ReadAllLines(FilePath, Encoding.UTF8))
            {
                int eq = raw.IndexOf('=');
                if (eq <= 0) continue;
                string k = raw.Substring(0, eq).Trim(), v = raw.Substring(eq + 1);
                try
                {
                    if (k == "wowTitle") c.WowTitle = v;
                    else if (k == "interval") c.IntervalSec = int.Parse(v, Inv);
                    else if (k == "checkDelay") c.CheckDelayMs = int.Parse(v, Inv);
                    else if (k == "threshold") c.ThresholdPct = int.Parse(v, Inv);
                    else if (k == "jitter") c.JitterPct = int.Parse(v, Inv);
                    else if (k == "webhook") c.Webhook = v.Trim();
                    else if (k == "lockedRect") c.LockedRect = ParseRect(v);
                    else if (k == "successRect") c.SuccessRect = ParseRect(v);
                    else if (k.StartsWith("attempt.")) c.AttemptSteps.Add(ParseStep(v));
                    else if (k.StartsWith("reset.")) c.ResetSteps.Add(ParseStep(v));
                }
                catch { /* ligne ignorée */ }
            }
            return c;
        }

        public void Save()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("wowTitle=" + WowTitle);
            sb.AppendLine("interval=" + IntervalSec.ToString(Inv));
            sb.AppendLine("checkDelay=" + CheckDelayMs.ToString(Inv));
            sb.AppendLine("threshold=" + ThresholdPct.ToString(Inv));
            sb.AppendLine("jitter=" + JitterPct.ToString(Inv));
            sb.AppendLine("webhook=" + Webhook);
            if (!LockedRect.IsEmpty) sb.AppendLine("lockedRect=" + RectStr(LockedRect));
            if (!SuccessRect.IsEmpty) sb.AppendLine("successRect=" + RectStr(SuccessRect));
            for (int i = 0; i < AttemptSteps.Count; i++) sb.AppendLine("attempt." + i + "=" + StepStr(AttemptSteps[i]));
            for (int i = 0; i < ResetSteps.Count; i++) sb.AppendLine("reset." + i + "=" + StepStr(ResetSteps[i]));
            File.WriteAllText(FilePath, sb.ToString(), Encoding.UTF8);
        }

        static string RectStr(RectangleF r)
        {
            return string.Join(";", new[] { r.X.ToString("R", Inv), r.Y.ToString("R", Inv), r.Width.ToString("R", Inv), r.Height.ToString("R", Inv) });
        }

        static RectangleF ParseRect(string v)
        {
            string[] p = v.Split(';');
            return new RectangleF(float.Parse(p[0], Inv), float.Parse(p[1], Inv), float.Parse(p[2], Inv), float.Parse(p[3], Inv));
        }

        static string StepStr(Step s)
        {
            return (s.Nom ?? "").Replace("|", "/") + "|" + s.X.ToString("R", Inv) + "|" + s.Y.ToString("R", Inv) + "|" + s.DelaiMs.ToString(Inv)
                + "|" + (s.Texte ?? "").Replace("|", "/");
        }

        static Step ParseStep(string v)
        {
            string[] p = v.Split('|');
            Step s = new Step();
            s.Nom = p[0];
            s.X = double.Parse(p[1], Inv);
            s.Y = double.Parse(p[2], Inv);
            s.DelaiMs = int.Parse(p[3], Inv);
            if (p.Length > 4) s.Texte = p[4];
            return s;
        }
    }
}
