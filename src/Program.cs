using System;
using System.Windows.Forms;

namespace HordeCreator
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            // Coordonnées en pixels physiques, quel que soit le zoom Windows (125 %, 150 %…).
            Native.SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
