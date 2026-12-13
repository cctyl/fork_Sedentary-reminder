using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Reminder
{
    public partial class WorkFrm : Form
    {
        private int wrk_minutes;//工作时间(分)
        private int wrk_seconds;//工作时间(秒)
        private bool strong_reminder_flag;//是否启用强提醒
        private bool left_flag;//鼠标左键是否点击
        private bool allow_move = true;//是否允许移动窗体
        private bool _closing = false;//窗体是否正在关闭
        private bool _finished = false;//本轮倒计时是否已经结束
        private DateTime _lastResetClick = DateTime.MinValue;//上一次点击“重置”的时间
        private const int ResetDoubleClickMs = 600;//双击判定时间(毫秒)
        private Point mouseoff;
        private System.Windows.Forms.Timer blinkTimer;//闪烁计时器
        private System.Windows.Forms.Timer shakeTimer;//抖动计时器
        private System.Windows.Forms.Timer colorTimer;//颜色变换计时器
        private int center_x;//窗体中心X坐标
        private int center_y;//窗体中心Y坐标
        private Random rand = new Random();
        private Color[] reminderColors = new Color[]
        {
            Color.Orange, Color.Brown,
            Color.Green, Color.Blue, Color.Indigo, Color.Violet,
            Color.Pink, Color.Cyan, Color.Magenta
        };

        /// <summary>本轮工作倒计时结束（由 TimerController 接管休息阶段）。</summary>
        public event EventHandler? Finished;

        /// <summary>用户在倒计时窗口内双击“重置”按钮。</summary>
        public event EventHandler? ResetRequested;

        /// <summary>当前窗口位置是否可以沿用（用户手动拖动过，且不在倒计时结束时的居中状态）。</summary>
        public bool AllowRelocation => allow_move && !_finished && !_closing;

        public WorkFrm()
        {
            InitializeComponent();
        }

        //定义一个构造函数，接受前一个窗体传来的参数
        public WorkFrm(int wrk_minutes, bool strong_reminder_flag)
        {
            InitializeComponent();
            this.wrk_minutes = Math.Max(1, wrk_minutes);
            this.strong_reminder_flag = strong_reminder_flag;

            center_x = (System.Windows.Forms.Screen.PrimaryScreen.WorkingArea.Size.Width) / 2 - this.Width / 2;
            center_y = (System.Windows.Forms.Screen.PrimaryScreen.WorkingArea.Size.Height) / 2 - this.Height / 2;

            // 初始化强提醒Timer
            blinkTimer = new System.Windows.Forms.Timer();
            blinkTimer.Interval = 150; // 150ms闪烁一次
            blinkTimer.Tick += BlinkTimer_Tick;

            shakeTimer = new System.Windows.Forms.Timer();
            shakeTimer.Interval = 30; // 30ms抖动一次
            shakeTimer.Tick += ShakeTimer_Tick;

            colorTimer = new System.Windows.Forms.Timer();
            colorTimer.Interval = 200; // 200ms变换一次颜色
            colorTimer.Tick += ColorTimer_Tick;

            int x = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea.Size.Width - this.Width;
            int y = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea.Size.Height - this.Height - 1;
            Point p = new Point(x, y);
            this.Location = p;

        }

        private void Form1_Load(object sender, EventArgs e)
        {
            wrk_seconds = 0;
            UpdateTimeLabels();
        }

        private void Timer1_Tick(object sender, EventArgs e)
        {
            timing();
        }

        /// <summary>
        /// 倒计时：每秒走一格，分钟用尽后结束本轮工作
        /// </summary>
        public void timing()
        {
            if (_finished || _closing)
            {
                return;
            }

            if (wrk_seconds > 0)
            {
                wrk_seconds--;
            }
            else
            {
                wrk_minutes--;
                if (wrk_minutes < 0)
                {
                    // 工作时间结束，交给 TimerController 打开休息窗口
                    FinishWork();
                    return;
                }
                wrk_seconds = 59;
            }

            UpdateTimeLabels();
            Warn();
        }

        private void UpdateTimeLabels()
        {
            lblMin.Text = wrk_minutes.ToString("00");
            lblSecond.Text = wrk_seconds.ToString("00");
        }

        /// <summary>本轮工作结束：停掉所有计时器并通知外部，绝不再自己创建下一个窗口。</summary>
        private void FinishWork()
        {
            if (_finished)
            {
                return;
            }
            _finished = true;
            _closing = true;
            StopAllTimers();
            Post(() => Finished?.Invoke(this, EventArgs.Empty));
        }

        /// <summary>
        /// 工作的最后 15 秒提醒
        /// </summary>
        private void Warn()
        {
            if (wrk_minutes == 0 && wrk_seconds <= 16)
            {
                if (wrk_seconds == 16)
                {
                    this.BackColor = Color.Red;
                    lblWarn.ForeColor = Color.Yellow;
                    lblWarn.Text = "该休息了！";
                    Point p = new Point(center_x, center_y);
                    this.Location = p;
                    allow_move = false;
                }

                // 强提醒
                if (strong_reminder_flag)
                {
                    // 结束前15秒：闪烁
                    if (!blinkTimer.Enabled && wrk_seconds == 16)
                    {
                        blinkTimer.Start();
                    }
                    if (wrk_seconds == 6)
                    {
                        // 停止闪烁
                        blinkTimer.Stop();
                        // 确保文字可见
                        lblWarn.Visible = true;
                        int flag = rand.Next(2);
                        // 结束前5秒：抖动或变换颜色
                        if (flag == 0 && !shakeTimer.Enabled)
                        {
                            shakeTimer.Start();
                        }
                        else if (flag == 1 && !colorTimer.Enabled)
                        {
                            colorTimer.Start();
                        }
                    }
                    // 最后0秒停止强提醒
                    if (wrk_seconds == 0)
                    {
                        blinkTimer.Stop();
                        shakeTimer.Stop();
                        colorTimer.Stop();
                        // 确保文字可见
                        lblWarn.Visible = true;
                        this.BackColor = Color.Red;
                    }
                }
            }
        }

        /// <summary>
        /// 让程序不显示在alt+Tab视图窗体中，并且不获取焦点
        /// </summary>
        protected override CreateParams CreateParams
        {
            get
            {
                const int WS_EX_APPWINDOW = 0x40000;
                const int WS_EX_TOOLWINDOW = 0x80;
                const int WS_EX_NOACTIVATE = 0x08000000;
                CreateParams cp = base.CreateParams;
                cp.ExStyle &= (~WS_EX_APPWINDOW);    // 不显示在TaskBar
                cp.ExStyle |= WS_EX_TOOLWINDOW;      // 不显示在Alt+Tab
                cp.ExStyle |= WS_EX_NOACTIVATE;      // 不激活窗口，不获取焦点
                return cp;
            }
        }

        // 重写 ShowWithoutActivation，确保显示时不获取焦点
        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        /// <summary>由 TimerController 调用：真正关闭窗口并停止所有计时器。</summary>
        public void Dismiss()
        {
            _closing = true;
            _finished = true;
            StopAllTimers();
            if (IsDisposed)
            {
                return;
            }
            Close();
        }

        private void StopAllTimers()
        {
            timerWrk.Stop();
            blinkTimer?.Stop();
            shakeTimer?.Stop();
            colorTimer?.Stop();
        }

        private void Post(Action action)
        {
            // 放到消息队列里执行，避免在窗口自身的事件/计时器回调中销毁窗口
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

        private void WorkFrm_FormClosing(object sender, FormClosingEventArgs e)
        {
            _closing = true;
            StopAllTimers();
        }

        private void LblSecond_Click(object sender, EventArgs e)
        {

        }

        private void Label1_Click(object sender, EventArgs e)
        {

        }

        /// <summary>
        /// 窗口内的“重置”按钮：必须双击才生效，避免误点
        /// </summary>
        private void BtnReset_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || _finished || _closing)
            {
                return;
            }

            DateTime now = DateTime.UtcNow;
            if (_lastResetClick != DateTime.MinValue &&
                (now - _lastResetClick).TotalMilliseconds <= ResetDoubleClickMs)
            {
                // 双击：重置倒计时
                _lastResetClick = DateTime.MinValue;
                Post(() => ResetRequested?.Invoke(this, EventArgs.Empty));
                return;
            }

            // 第一下：只提示，不重置
            _lastResetClick = now;
            toolTip1.Show("再点一次即可重置计时", btnReset, 0, -28, 1500);
        }

        private void mouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                mouseoff = new Point(e.X, e.Y);
                left_flag = true;

            }
        }
        private void mouseMove()
        {
            if (left_flag && allow_move)
            {
                Point mouseSet = Control.MousePosition;
                mouseSet.Offset(-mouseoff.X, -mouseoff.Y);//这里注意下-的用意，offset
                Location = mouseSet;
            }
        }
        private void mouseUp()
        {
            if (left_flag)
            {
                left_flag = false;
            }
        }
        private void WorkFrm_MouseDown(object sender, MouseEventArgs e)
        {
            mouseDown(e);
        }

        private void WorkFrm_MouseMove(object sender, MouseEventArgs e)
        {
            mouseMove();
        }

        private void WorkFrm_MouseUp(object sender, MouseEventArgs e)
        {
            mouseUp();
        }

        private void LblWarn_MouseDown(object sender, MouseEventArgs e)
        {

        }

        private void LblWarn_MouseMove(object sender, MouseEventArgs e)
        {

        }

        private void LblWarn_MouseUp(object sender, MouseEventArgs e)
        {

        }

        private void BlinkTimer_Tick(object sender, EventArgs e)
        {
            // 检查窗体是否已经被释放
            if (this.IsDisposed || !this.IsHandleCreated)
            {
                blinkTimer.Stop();
                return;
            }
            // 切换可见状态
            lblWarn.Visible = !lblWarn.Visible;
        }

        private void ColorTimer_Tick(object sender, EventArgs e)
        {
            // 检查窗体是否已经被释放
            if (this.IsDisposed || !this.IsHandleCreated)
            {
                colorTimer.Stop();
                return;
            }
            // 随机变换背景颜色
            this.BackColor = reminderColors[rand.Next(reminderColors.Length)];
        }

        private void ShakeTimer_Tick(object sender, EventArgs e)
        {
            // 检查窗体是否已经被释放
            if (this.IsDisposed || !this.IsHandleCreated)
            {
                shakeTimer.Stop();
                return;
            }

            // 抖动逻辑
            int offset = 1;
            if (this.Location.X == center_x && this.Location.Y == center_y)
            {
                this.Location = new Point(center_x + offset, center_y - offset);
            }
            else if (this.Location.X == center_x + offset && this.Location.Y == center_y - offset)
            {
                this.Location = new Point(center_x - offset, center_y - offset);
            }
            else if (this.Location.X == center_x - offset && this.Location.Y == center_y - offset)
            {
                this.Location = new Point(center_x + offset, center_y + offset);
            }
            else if (this.Location.X == center_x + offset && this.Location.Y == center_y + offset)
            {
                this.Location = new Point(center_x - offset, center_y + offset);
            }
            else if (this.Location.X == center_x - offset && this.Location.Y == center_y + offset)
            {
                this.Location = new Point(center_x - offset, center_y - offset);
            }
        }
    }
}
