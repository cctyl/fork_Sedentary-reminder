using System;
using System.Drawing;

namespace Reminder
{
    /// <summary>
    /// 倒计时调度器：同一时刻只允许存在一个倒计时窗口（工作窗口或休息窗口）。
    /// 开始 / 重置 / 停止 都会先彻底销毁上一个倒计时窗口，再创建新的，
    /// 因此不会出现“重置后旧倒计时还在后台跑、时间到了又弹一次窗”的问题。
    /// </summary>
    internal sealed class TimerController
    {
        private WorkFrm? _workFrm;
        private RestFrm? _restFrm;

        private int _workMinutes;
        private int _restSeconds;
        private bool _blockInput;
        private bool _strongReminder;
        private bool _hasParameters;

        private Point? _workLocation;

        /// <summary>是否有倒计时正在运行。</summary>
        public bool IsRunning => _workFrm != null || _restFrm != null;

        /// <summary>运行状态发生变化（开始、重置、停止、切换阶段）时触发。</summary>
        public event EventHandler? StateChanged;

        /// <summary>用指定参数开始一轮新的倒计时，旧的倒计时会被先销毁。</summary>
        public void Start(int workMinutes, int restSeconds, bool blockInput, bool strongReminder)
        {
            _workMinutes = Math.Max(1, workMinutes);
            _restSeconds = Math.Max(0, restSeconds);
            _blockInput = blockInput;
            _strongReminder = strongReminder;
            _hasParameters = true;
            _workLocation = null;
            StartWorkPhase();
        }

        /// <summary>用当前这一轮的参数重新开始工作倒计时。尚未开始时返回 false。</summary>
        public bool Reset()
        {
            if (!_hasParameters)
            {
                return false;
            }
            StartWorkPhase();
            return true;
        }

        /// <summary>停止全部倒计时。</summary>
        public void Stop()
        {
            CloseRestFrm();
            CloseWorkFrm();
            RaiseStateChanged();
        }

        private void StartWorkPhase()
        {
            // 记录用户手动拖动后的位置，重置时不要跳回屏幕右下角
            if (_workFrm is { IsDisposed: false } old && old.AllowRelocation)
            {
                _workLocation = old.Location;
            }

            // 先销毁旧的倒计时，再创建新的：这是避免重复计时的关键
            CloseRestFrm();
            CloseWorkFrm();

            WorkFrm frm = new WorkFrm(_workMinutes, _strongReminder);
            if (_workLocation.HasValue)
            {
                frm.Location = _workLocation.Value;
            }
            frm.Finished += WorkFrm_Finished;
            frm.ResetRequested += WorkFrm_ResetRequested;
            _workFrm = frm;
            frm.Show();
            RaiseStateChanged();
        }

        /// <summary>进入休息阶段。休息时间设为 0 时直接开始下一轮工作。</summary>
        private void StartRestPhase()
        {
            if (_restSeconds <= 0)
            {
                StartWorkPhase();
                return;
            }

            CloseRestFrm();
            RestFrm frm = new RestFrm(_restSeconds, _workMinutes, _blockInput);
            frm.Finished += RestFrm_Finished;
            _restFrm = frm;
            frm.Show();
            RaiseStateChanged();
        }

        private void WorkFrm_Finished(object? sender, EventArgs e)
        {
            if (!ReferenceEquals(sender, _workFrm))
            {
                return;
            }
            CloseWorkFrm();
            StartRestPhase();
        }

        private void WorkFrm_ResetRequested(object? sender, EventArgs e)
        {
            if (!ReferenceEquals(sender, _workFrm))
            {
                return;
            }
            Reset();
        }

        private void RestFrm_Finished(object? sender, EventArgs e)
        {
            if (!ReferenceEquals(sender, _restFrm))
            {
                return;
            }
            CloseRestFrm();
            StartWorkPhase();
        }

        private void CloseWorkFrm()
        {
            WorkFrm? frm = _workFrm;
            if (frm == null)
            {
                return;
            }
            _workFrm = null;
            frm.Finished -= WorkFrm_Finished;
            frm.ResetRequested -= WorkFrm_ResetRequested;
            frm.Dismiss();
        }

        private void CloseRestFrm()
        {
            RestFrm? frm = _restFrm;
            if (frm == null)
            {
                return;
            }
            _restFrm = null;
            frm.Finished -= RestFrm_Finished;
            frm.Dismiss();
        }

        private void RaiseStateChanged()
        {
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
