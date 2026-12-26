using System;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;

namespace Sesle
{
    // Windows, Run anahtarındaki programları sırayla açar ve her birinden sonra 30 saniyeye kadar bekler;
    // sıranın sonundaki uygulama dakikalarca gecikir. Oturum açılış görevi bu sırayı beklemez.
    // Yönetici izni gerekmez: görev yalnız bu kullanıcı içindir.
    internal static class StartupTask
    {
        private const string TaskName = "Tarus Sesle";

        public static bool Enable(string exePath, string arguments)
        {
            string file = null;
            try
            {
                string exec = "<Command>" + SecurityElement.Escape(exePath) + "</Command>";
                if (!string.IsNullOrEmpty(arguments)) exec += "<Arguments>" + SecurityElement.Escape(arguments) + "</Arguments>";
                string sid = WindowsIdentity.GetCurrent().User.Value;
                file = Path.Combine(Path.GetTempPath(), "Sesle-" + Guid.NewGuid().ToString("N") + ".xml");
                File.WriteAllText(file, BuildXml(sid, exec), Encoding.Unicode);
                return Run("/create /f /tn \"" + TaskName + "\" /xml \"" + file + "\"");
            }
            catch
            {
                return false;
            }
            finally
            {
                try { if (file != null) File.Delete(file); } catch { }
            }
        }

        public static void Disable()
        {
            if (Exists()) Run("/delete /f /tn \"" + TaskName + "\"");
        }

        public static bool Exists()
        {
            return Run("/query /tn \"" + TaskName + "\"");
        }

        internal static string BuildXml(string sid, string exec)
        {
            return "<?xml version=\"1.0\" encoding=\"UTF-16\"?>"
                + "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">"
                + "<Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + sid + "</UserId><Delay>PT3S</Delay></LogonTrigger></Triggers>"
                + "<Principals><Principal id=\"Author\"><UserId>" + sid + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>LeastPrivilege</RunLevel></Principal></Principals>"
                + "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>"
                + "<DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>"
                + "<IdleSettings><StopOnIdleEnd>false</StopOnIdleEnd><RestartOnIdle>false</RestartOnIdle></IdleSettings>"
                + "<ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>5</Priority></Settings>"
                + "<Actions Context=\"Author\"><Exec>" + exec + "</Exec></Actions></Task>";
        }

        private static bool Run(string arguments)
        {
            try
            {
                ProcessStartInfo info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), arguments);
                info.UseShellExecute = false;
                info.CreateNoWindow = true;
                using (Process p = Process.Start(info))
                {
                    if (!p.WaitForExit(10000)) { try { p.Kill(); } catch { } return false; }
                    return p.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
