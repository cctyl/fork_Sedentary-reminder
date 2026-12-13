using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Reminder
{
    public partial class RestFrm : Form
    {
        // Windows API 声明
        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int X, int Y);

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint cButtons, uint dwExtraInfo);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        private const uint MOUSEEVENTF_LEFTDOWN = 0x02;
        private const uint MOUSEEVENTF_LEFTUP = 0x04;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_SHOWWINDOW = 0x0040;

        private int rst_m;//总秒数
        private int wrk_m;
        private bool input_flag;
        private bool _closing = false;
        private bool _finished = false;

        /// <summary>休息倒计时结束（由 TimerController 接管下一轮工作）。</summary>
        public event EventHandler? Finished;

        public RestFrm()
        {
            InitializeComponent();
        }
        public RestFrm(int rst_seconds, int wrk_minutes, bool input_flag)
        {
            InitializeComponent();
            this.rst_m = rst_seconds;
            this.wrk_m = wrk_minutes;
            this.input_flag = input_flag;
        }

        private void RestFrm_Load(object sender, EventArgs e)
        {
            if (input_flag)
            {
                lblText.Text = "您已久坐" + wrk_m.ToString() + "分钟了，键盘和鼠标被锁定，站起来活动下！";
            }
            else
            {
                lblText.Text = "您已久坐" + wrk_m.ToString() + "分钟了，站起来活动下！Alt+F4 退出本界面。";
            }

            timerRst.Enabled = true;
            this.TopMost = true;
            this.WindowState = FormWindowState.Maximized;
            this.Opacity = 0.75;

            // 置顶并激活窗口
            SetWindowPos(this.Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_SHOWWINDOW);
            SetForegroundWindow(this.Handle);
            this.Activate();

            if (input_flag)
            {
                KeyboardBlocker.off();//锁定键盘
            }

            // 计算分钟和秒
            int minutes = rst_m / 60;
            int seconds = rst_m % 60;

            if (seconds >= 10)
            {
                lbl_seconds.Text = seconds.ToString();
            }
            else
            {
                lbl_seconds.Text = "0" + seconds.ToString();
            }

            if (minutes >= 10)
            {
                lbl_minutes.Text = minutes.ToString();
            }
            else
            {
                lbl_minutes.Text = "0" + minutes.ToString();
            }
        }

        // 在窗口显示后模拟鼠标点击
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // 延迟一小段时间后模拟鼠标点击
            System.Windows.Forms.Timer clickTimer = new System.Windows.Forms.Timer();
            clickTimer.Interval = 50;
            clickTimer.Tick += (s, args) =>
            {
                clickTimer.Stop();
                SimulateMouseClick();
            };
            clickTimer.Start();
        }

        // 模拟鼠标点击窗口中心
        private void SimulateMouseClick()
        {
            // 保存当前鼠标位置
            Point originalPos = Cursor.Position;

            try
            {
                // 计算窗口中心位置
                int centerX = this.Bounds.Left + this.Bounds.Width / 2;
                int centerY = this.Bounds.Top + this.Bounds.Height / 2;

                // 移动鼠标到窗口中心
                SetCursorPos(centerX, centerY);

                // 模拟鼠标按下和抬起
                mouse_event(MOUSEEVENTF_LEFTDOWN, (uint)centerX, (uint)centerY, 0, 0);
                mouse_event(MOUSEEVENTF_LEFTUP, (uint)centerX, (uint)centerY, 0, 0);

                // 激活窗口
                SetForegroundWindow(this.Handle);
                this.Activate();
                this.Focus();
            }
            finally
            {
                // 恢复鼠标位置（可选，如果希望鼠标留在那里就注释掉）
                // SetCursorPos(originalPos.X, originalPos.Y);
            }
        }

        private void TimerRst_Tick(object sender, EventArgs e)
        {
            timing();
        }

        private void timing()
        {
            if (_finished || _closing)
            {
                return;
            }

            rst_m--;

            // 计算并更新显示分钟和秒
            int minutes = rst_m / 60;
            int seconds = rst_m % 60;

            if (seconds >= 10)
            {
                lbl_seconds.Text = seconds.ToString();
            }
            else
            {
                lbl_seconds.Text = "0" + seconds.ToString();
            }

            if (minutes >= 10)
            {
                lbl_minutes.Text = minutes.ToString();
            }
            else
            {
                lbl_minutes.Text = "0" + minutes.ToString();
            }

            if (rst_m <= 0)
            {
                FinishRest();
            }
        }

        /// <summary>休息结束：解锁输入并通知外部，绝不自己创建下一个窗口。</summary>
        private void FinishRest()
        {
            if (_finished)
            {
                return;
            }
            _finished = true;
            timerRst.Enabled = false;
            timerRst.Stop();

            if (input_flag)
            {
                KeyboardBlocker.on();
            }

            Post(() => Finished?.Invoke(this, EventArgs.Empty));
        }

        /// <summary>由 TimerController 调用：真正关闭窗口并停止计时。</summary>
        public void Dismiss()
        {
            _closing = true;
            _finished = true;
            timerRst.Stop();
            if (input_flag)
            {
                KeyboardBlocker.on();
            }
            if (IsDisposed)
            {
                return;
            }
            Close();
        }

        private void Post(Action action)
        {
            // 放到消息队列里执行，避免在窗口自身的计时器回调中销毁窗口
            try
            {
                if (IsHandleCreated && !IsDisposed)
                {
                    BeginInvoke(action);
                }
            }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }

        private void RestFrm_FormClosed(object sender, FormClosedEventArgs e)
        {

        }

        private void RestFrm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_closing)
            {
                timerRst.Stop();
                if (input_flag)
                {
                    KeyboardBlocker.on();
                }
                return;
            }
            e.Cancel = true;
            this.Hide();
            if (input_flag)
            {
                KeyboardBlocker.on();
            }
        }

        private void lblText_Click(object sender, EventArgs e)
        {

        }
    }
}
