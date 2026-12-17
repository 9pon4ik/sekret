using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Reflection;
[assembly:AssemblyTitle("Секрет")]
[assembly:AssemblyProduct("Секрет")]
[assembly:AssemblyDescription("Сиба-ину для рабочего стола Windows")]
[assembly:AssemblyVersion("1.0.0.0")]

static class Program {
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [STAThread]
    public static int Main(string[] args){
        try {
            try {SetProcessDpiAwarenessContext(new IntPtr(-4));}catch(EntryPointNotFoundException){SetProcessDPIAware();}
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if(args.Length==2){
                if(args[0]=="--preview"){Preview.Render(args[1]);return 0;}
                if(args[0]=="--smoke"){Desktop.Run(true,args[1]);return 0;}
                if(args[0]=="--test"){Checks.Run(args[1]);return 0;}
            }
            if(args.Length>0)return 2;
            Desktop.Run(false,null);
            return 0;
        }catch(Exception e){
            if(args.Length==0)MessageBox.Show(e.GetBaseException().Message,"Секрет",MessageBoxButtons.OK,MessageBoxIcon.Error);
            else {try {File.WriteAllText("Sekret-test-error.txt",e.ToString());}catch{}}
            return 1;
        }
    }
}
