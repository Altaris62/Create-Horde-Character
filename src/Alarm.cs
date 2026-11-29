using System;
using System.IO;
using System.Media;

namespace HordeCreator
{
    /// <summary>Alarme : tambours de guerre + cor, synthétisés. Un fichier alarme.wav à côté de l'exe la remplace.</summary>
    public static class Alarm
    {
        static SoundPlayer player;
        public static bool IsPlaying { get; private set; }

        public static void Start()
        {
            Stop();
            string custom = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "alarme.wav");
            Stream s = File.Exists(custom) ? (Stream)new MemoryStream(File.ReadAllBytes(custom)) : new MemoryStream(Synthesize());
            player = new SoundPlayer(s);
            player.Load();
            player.PlayLooping();
            IsPlaying = true;
        }

        public static void Stop()
        {
            if (player != null) { player.Stop(); player.Dispose(); player = null; }
            IsPlaying = false;
        }

        static byte[] Synthesize()
        {
            const int rate = 22050;
            double dur = 4.2;
            int n = (int)(rate * dur);
            double[] buf = new double[n];
            Random rnd = new Random(7);

            // Tambours
            double[] beats = { 0.0, 0.42, 0.84, 1.05, 1.26, 1.68 };
            foreach (double b in beats)
            {
                int start = (int)(b * rate);
                double phase = 0;
                for (int i = 0; i < rate * 0.45 && start + i < n; i++)
                {
                    double t = (double)i / rate;
                    double f = 50 + 70 * Math.Exp(-t * 25);
                    phase += 2 * Math.PI * f / rate;
                    double body = Math.Sin(phase) * Math.Exp(-t * 7);
                    double hit = (rnd.NextDouble() * 2 - 1) * Math.Exp(-t * 45) * 0.35;
                    buf[start + i] += (body + hit) * 0.9;
                }
            }

            // Cor (accord sol-ré)
            double hs = 2.0, he = 4.1;
            double[] freqs = { 196.0, 293.66, 392.0 };
            for (int i = (int)(hs * rate); i < (int)(he * rate) && i < n; i++)
            {
                double t = (double)i / rate - hs;
                double len = he - hs;
                double env = Math.Min(1, t / 0.18) * Math.Min(1, (len - t) / 0.3);
                double vib = 1 + 0.004 * Math.Sin(2 * Math.PI * 5.5 * t);
                double v = 0;
                foreach (double f in freqs)
                    for (int h = 1; h <= 6; h++)
                        v += Math.Sin(2 * Math.PI * f * h * vib * t) / (h * 1.3);
                buf[i] += v * env * 0.12;
            }

            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter w = new BinaryWriter(ms))
            {
                int dataLen = n * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + dataLen);
                w.Write(new[] { 'W', 'A', 'V', 'E' }); w.Write(new[] { 'f', 'm', 't', ' ' });
                w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2);
                w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(dataLen);
                for (int i = 0; i < n; i++)
                {
                    double v = Math.Max(-1, Math.Min(1, buf[i] * 0.8));
                    w.Write((short)(v * 32000));
                }
                w.Flush();
                return ms.ToArray();
            }
        }
    }
}
