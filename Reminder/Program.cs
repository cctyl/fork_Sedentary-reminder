using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Reminder
{
    static class Program
    {
        /// <summary>
        /// 应用程序的主入口点。
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            bool ExisFlag = false;
            System.Diagnostics.Process currentProccess = System.Diagnostics.Process.GetCurrentProcess();
            System.Diagnostics.Process[] currentProccessArray = System.Diagnostics.Process.GetProcesses();
            foreach (System.Diagnostics.Process p in currentProccessArray)
            {
                if (p.ProcessName == currentProccess.ProcessName && p.Id != currentProccess.Id)
                {
                    ExisFlag = true;
                }
            }

            if (ExisFlag)//防止程序二次运行
            {
                MessageBox.Show("程序运行中，见右下角系统托盘");
                return;
            }
            else
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                // 检查是否通过开机自启动启动（检查命令行参数或是否为自启动）
                bool isAutoStart = args.Contains("--autostart") || IsSystemStartup();

                if (isAutoStart)
                {
                    // 开机自启动模式：直接开始倒计时，不显示主界面
                    MainFrm mainFrm = new MainFrm();
                    mainFrm.StartDirectly();
                    Application.Run(mainFrm);
                }
                else
                {
                    Application.Run(new MainFrm());
                }
            }
        }

        // 检查是否在系统启动项中（通过注册表）
        private static bool IsSystemStartup()
        {
            try
            {
                using (Microsoft.Win32.RegistryKey key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (key != null)
                    {
                        string? value = key.GetValue("Reminder") as string;
                        if (!string.IsNullOrEmpty(value))
                        {
                            // 检查当前进程路径是否与注册表中的一致
                            return value.Contains("Reminder.exe", StringComparison.OrdinalIgnoreCase);
                        }
                    }
                }
            }
            catch
            {
                // 忽略异常
            }
            return false;
        }
    }
}
