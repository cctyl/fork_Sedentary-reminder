# Sedentary-reminder 久坐提醒小工具
一款轻量级的桌面久坐提醒工具，帮助你按设定周期切换 **坐姿工作 → 休息** 模式，告别久坐危害，养成健康办公习惯。

> 本项目基于开源项目 [Sedentary-reminder](https://github.com/wjbgis/Sedentary-reminder) fork 进行二次修改开发，原作者为 Wei Junbo。

## 📥 下载
[最新版本下载](https://github.com/janu-hwh/Sedentary-reminder/releases)

## ✨ 核心功能
1.  **智能循环提醒**
    遵循固定倒计时流程循环：`坐姿工作 → 休息 → 坐姿工作 → …`
2.  **灵活模式配置**
    若无需休息，可将休息时间设为 `0`，软件将自动跳过该阶段（本版本已移除站立办公功能）
3.  **贴心倒计时提示**
    坐姿工作倒计时剩余 `15秒` 时，弹窗提醒即将进入休息阶段
4.  **强制休息机制**
    倒计时结束后自动弹出遮罩层，屏蔽鼠标与键盘操作
    > 🔐 安全兜底：未屏蔽 `Ctrl+Alt+Del` 组合键，可通过该快捷键执行关机等应急操作（无法打开任务管理器）

## 🔧 本 fork 修改说明
本版本基于原项目进行了以下修改：

### 功能调整
- **移除站立办公功能**：简化流程，现在只有工作 → 休息 → 工作循环
- **休息时间改为分钟单位**：主界面休息时间输入改为分钟，更方便设置（如 5分钟、10分钟）
- 移除了 Settings 中的 StandTime 配置项
- 移除了 StandFrm 相关文件

### 焦点行为优化
- **全屏休息窗口强制获取焦点**：休息弹窗出现时会自动获取焦点，确保用户看到提醒
- **倒计时窗口不抢焦点**：右下角工作倒计时窗口显示时不会干扰用户当前操作

### 倒计时重置（提前休息）
提前起身活动后，可以随时把倒计时从头开始，不必等这一轮走完：

- **倒计时窗口里直接重置**：右下角绿色倒计时窗口右侧新增「重置」按钮，**双击**才生效（单击只提示，避免误点）
- **托盘菜单保留**：右键托盘图标 →「重置计时」仍然可用，与窗口内按钮等效
- **重置参数不变**：重置会沿用当前这一轮的工作/休息时长，并保持窗口位置

> 同时修复了重置后旧倒计时没有真正停止、时间到了又弹一次休息窗口（后台重复计时）的问题：
> 现在由 `TimerController` 统一创建/销毁倒计时窗口，任何时刻只允许存在一个倒计时，
> 开始、重置、停止都会先彻底结束上一个倒计时。

### 技术实现
- RestFrm 使用 Windows API + 模拟鼠标点击方式强制激活窗口
- WorkFrm 使用 `WS_EX_NOACTIVATE` 扩展样式防止窗口激活
- `TimerController` 统一调度「工作 → 休息 → 工作」循环，窗口只负责显示和计时，不再自己创建下一个窗口

## 🚀 改版新增功能（本fork）
1.  休息时间改为按分钟设置，更符合实际使用习惯
2.  全屏休息窗口强制获取焦点（使用模拟鼠标点击方式）
3.  右下角倒计时窗口不获取焦点，不影响用户工作
4.  移除站立办公相关代码，简化流程
5.  倒计时窗口内新增「重置」按钮（双击重置），托盘「重置计时」保留
6.  修复重置后旧倒计时仍在后台运行、重复弹出休息窗口的问题

## 💻 支持系统
- Windows 10 / Windows 11

## 🖼️ 界面展示
| 功能界面 | 截图展示 |
|----------|----------|
| 设置界面 | ![设置界面](https://github.com/janu-hwh/Sedentary-reminder/blob/master/ScreenShot/1.png) |
| 坐姿工作倒计时 | ![坐姿工作倒计时](https://github.com/janu-hwh/Sedentary-reminder/blob/master/ScreenShot/2.1.png) |
| 倒计时窗口内的重置按钮（双击） | ![重置按钮](https://github.com/janu-hwh/Sedentary-reminder/blob/master/ScreenShot/reset-in-widget.png) |
| 休息倒计时提醒（剩余15秒） | ![休息提醒](https://github.com/janu-hwh/Sedentary-reminder/blob/master/ScreenShot/4.png) |
| 强制休息遮罩层 | ![强制休息遮罩层](https://github.com/janu-hwh/Sedentary-reminder/blob/master/ScreenShot/3.png) |

## 🤝 贡献指南
欢迎提交 Issue 反馈 Bug 或提出新功能建议，也可以直接 Fork 仓库提交 Pull Request 参与开发。
