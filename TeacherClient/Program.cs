using System;
using System.Windows.Forms;

namespace TeacherClient
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // 将 Form1 改为 FormTeacher
            Application.Run(new FormTeacher());
        }
    }
}