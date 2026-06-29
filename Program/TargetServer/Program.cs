using System;
using System.Windows.Forms;
using TargetServer;

namespace TargerServer
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // Chạy Form Server
            Application.Run(new TargetServerForm());
        }
    }
}