using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Reminder
{
    public partial class MainFrm : Form
    {
        private readonly TimerController controller = new TimerController();
        private Button btn_stop;
        public MainFrm()
        {
            InitializeComponent();
            btn_stop = new Button();
            btn_stop.BackColor = Color.Transparent;
            btn_stop.FlatAppearance.BorderColor = Color.DimGray;
            btn_stop.FlatStyle = FlatStyle.Flat;
            btn_stop.Location = btn_start.Location;
            btn_stop.Size = btn_start.Size;
            btn_stop.Text = "停止";
            btn_stop.ForeColor = Color.Red;
            btn_stop.UseVisualStyleBackColor = false;
            btn_stop.Visible = false;
            btn_stop.Click += Btn_stop_Click;
            this.Controls.Add(btn_stop);

            // 任何阶段（工作/休息/重置/停止）的状态变化都反映到按钮上
            controller.StateChanged += (s, e) => UpdateButtonVisibility();
        }

        private static bool IsAutoStartEnabled()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
            {
                return key != null && key.GetValue("Reminder") != null;
            }
        }

        private static void SetAutoStart(bool enable)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
            {
                if (enable)
                {
                    key.SetValue("Reminder", Application.ExecutablePath);
                }
                else
                {
                    key.DeleteValue("Reminder", false);
                }
            }
        }

        private void MainFrm_Load(object sender, EventArgs e)
        {
            // Load user settings
            // Ensure values are within bounds
            numWrkTime.Value = Math.Max(Properties.Settings.Default.WorkTime, (int)numWrkTime.Minimum);
            numRstTime.Value = Math.Max(Properties.Settings.Default.RestTime, (int)numRstTime.Minimum);
            ckBoxInput.Checked = Properties.Settings.Default.BlockInput;
            ckBoxStrongReminder.Checked = Properties.Settings.Default.StrongReminder;
            ckBoxAutoStart.Checked = IsAutoStartEnabled();
            ckBoxAutoStart.CheckedChanged += CkBoxAutoStart_CheckedChanged;
            UpdateButtonVisibility();
        }


        private void Btn_start_Click(object sender, EventArgs e)
        {
            Properties.Settings.Default.WorkTime = (int)this.numWrkTime.Value;
            Properties.Settings.Default.RestTime = (int)this.numRstTime.Value;
            Properties.Settings.Default.BlockInput = this.ckBoxInput.Checked;
            Properties.Settings.Default.StrongReminder = this.ckBoxStrongReminder.Checked;
            try
            {
                Properties.Settings.Default.Save();
            }
            catch (System.Configuration.ConfigurationErrorsException) { }

            StartTimer((int)this.numWrkTime.Value,
                       (int)this.numRstTime.Value * 60,
                       this.ckBoxInput.Checked,
                       this.ckBoxStrongReminder.Checked);

            this.Visible = false;
        }

        private void Btn_stop_Click(object sender, EventArgs e)
        {
            controller.Stop();
        }

        /// <summary>开始一轮新的倒计时（会先结束正在运行的倒计时）。</summary>
        private void StartTimer(int workMinutes, int restSeconds, bool blockInput, bool strongReminder)
        {
            controller.Start(workMinutes, restSeconds, blockInput, strongReminder);
        }

        /// <summary>用上次保存的设置开始倒计时。</summary>
        private void StartFromSavedSettings()
        {
            int workMinutes = Math.Max(Properties.Settings.Default.WorkTime, (int)numWrkTime.Minimum);
            int restSeconds = Math.Max(Properties.Settings.Default.RestTime, (int)numRstTime.Minimum) * 60;
            StartTimer(workMinutes, restSeconds,
                       Properties.Settings.Default.BlockInput,
                       Properties.Settings.Default.StrongReminder);
        }

        private void UpdateButtonVisibility()
        {
            bool running = controller.IsRunning;
            btn_stop.Visible = running;
            btn_start.Visible = !running;
        }

        private void 主窗体ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.Visible = true;
            this.WindowState = FormWindowState.Normal;
            UpdateButtonVisibility();

        }

        private void MainFrm_FormClosing(object sender, FormClosingEventArgs e)
        {
            //取消关闭窗口
            e.Cancel = true;
            //最小化主窗口
            this.WindowState = FormWindowState.Minimized;
            this.Visible = false;
            //不在系统任务栏显示主窗口图标
            this.ShowInTaskbar = false;
        }

        private void 退出ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            controller.Stop();
            notifyIcon1.Visible = false;
            System.Environment.Exit(0);
        }

        private void 关于ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AboutBox aboutBox = new AboutBox();
            aboutBox.ShowDialog();
        }

        private void 重置计时ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // 正在计时：用同一组参数重新开始，旧的倒计时会被彻底销毁
            // 尚未开始：按保存的设置开始
            if (!controller.Reset())
            {
                StartFromSavedSettings();
            }
        }

        private void CkBoxAutoStart_CheckedChanged(object sender, EventArgs e)
        {
            SetAutoStart(ckBoxAutoStart.Checked);
        }

        // 开机自启动时直接开始，不显示主界面
        public void StartDirectly()
        {
            // 加载设置
            numWrkTime.Value = Math.Max(Properties.Settings.Default.WorkTime, (int)numWrkTime.Minimum);
            numRstTime.Value = Math.Max(Properties.Settings.Default.RestTime, (int)numRstTime.Minimum);
            ckBoxInput.Checked = Properties.Settings.Default.BlockInput;
            ckBoxStrongReminder.Checked = Properties.Settings.Default.StrongReminder;

            // 直接开始倒计时
            StartTimer((int)numWrkTime.Value,
                       (int)numRstTime.Value * 60, // 转换为秒
                       ckBoxInput.Checked,
                       ckBoxStrongReminder.Checked);
            this.Visible = false;
        }
    }
}
