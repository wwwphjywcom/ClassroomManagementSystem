using System;
using System.Windows.Forms;

namespace StudentClient
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // 将 Form1 改为 FormStudent
            Application.Run(new FormStudent());
        }
    }
}