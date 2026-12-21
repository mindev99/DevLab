using System;

namespace DevLab.Interop;

public class WindowNativeConstants
{
    #region 1. 核心窗口消息枚举 (WM_XXXX) - 用于 WndProc / Subclass 拦截判断

    /// <summary>
    /// Windows 消息枚举，包含核心的窗口生命周期、输入事件、系统命令等消息类型。
    /// </summary>
    public enum WM : uint
    {
        /// <summary>
        /// [0x0001] 窗口正在创建 (Window is being created)
        /// </summary>
        CREATE = 0x0001,

        /// <summary>
        /// [0x0002] 窗口正在被销毁 (Window is being destroyed)
        /// </summary>
        DESTROY = 0x0002,

        /// <summary>
        /// [0x00A3] 非客户区（标题栏、边框等）左键双击
        /// </summary>
        NCLBUTTONDBLCLK = 0x00A3,

        /// <summary>
        /// [0x0005] 窗口大小已发生改变 (Window size has changed)
        /// </summary>
        SIZE = 0x0005,

        /// <summary>
        /// [0x0006] 窗口激活状态发生改变：获得或失去焦点 (Window activation state changed)
        /// </summary>
        ACTIVATE = 0x0006,

        /// <summary>
        /// [0x0007] 窗口获得键盘输入焦点 (Window gained keyboard focus)
        /// </summary>
        SETFOCUS = 0x0007,

        /// <summary>
        /// [0x0008] 窗口失去键盘输入焦点 (Window lost keyboard focus)
        /// </summary>
        KILLFOCUS = 0x0008,

        /// <summary>
        /// [0x0010] 用户点击了关闭按钮或发出关闭指令 (Window is requested to close)
        /// </summary>
        CLOSE = 0x0010,

        /// <summary>
        /// [0x0024] 窗口即将改变大小或最大化 (Query min/max size and position info)
        /// 核心用途：拦截此消息可精准控制无边框窗口最大化时的尺寸，防止画面盖住 Windows 任务栏。
        /// </summary>
        GETMINMAXINFO = 0x0024,

        /// <summary>
        /// [0x0083] 计算非客户区大小 (Calculate non-client area size)
        /// 核心用途：在完全自定义无边框架构中，用于裁剪或保留系统原生边框阴影。
        /// </summary>
        NCCALCSIZE = 0x0083,

        /// <summary>
        /// [0x0084] 鼠标命中测试 (Mouse hit-test)
        /// 核心用途：向系统汇报鼠标正处于窗口的哪个具体区域（如标题栏、左边缘、右下角角边缘等），以此实现无边框拖拽和缩放。
        /// </summary>
        NCHITTEST = 0x0084,

        /// <summary>
        /// [0x0086] 激活或停用非客户区 (Activate or deactivate non-client area)
        /// 核心用途：控制窗口失去焦点时，标题栏是否应该变灰变淡。
        /// </summary>
        NCACTIVATE = 0x0086,

        /// <summary>
        /// [0x00A0] 鼠标在非客户区（标题栏/边框）内移动 (Mouse moves in non-client area)
        /// </summary>
        NCMOUSEMOVE = 0x00A0,

        /// <summary>
        /// [0x00A1] 鼠标在非客户区按下左键 (Mouse left button down in non-client area)
        /// </summary>
        NCLBUTTONDOWN = 0x00A1,

        /// <summary>
        /// [0x00A2] 鼠标在非客户区抬起左键 (Mouse left button up in non-client area)
        /// </summary>
        NCLBUTTONUP = 0x00A2,

        /// <summary>
        /// [0x0112] 系统命令消息 (System Command Message)
        /// 核心用途：当用户点击窗口右上角、双击标题栏、或者使用快捷键触发最大化、最小化、还原时发送。
        /// </summary>
        SYSCOMMAND = 0x0112,

        /// <summary>
        /// [0x0200] 鼠标在普通客户区（WPF的主布局内容区）内移动 (Mouse moves in client area)
        /// </summary>
        MOUSEMOVE = 0x0200,

        /// <summary>
        /// [0x02A2] 鼠标彻底离开非客户区 (Mouse leaves non-client area)
        /// </summary>
        NCMOUSELEAVE = 0x02A2,

        /// <summary>
        /// [0x02A3] 鼠标彻底离开普通客户区 (Mouse leaves client area)
        /// </summary>
        MOUSELEAVE = 0x02A3,

        /// <summary>
        /// Windows 消息常量：当一个应用程序向另一个应用程序传递数据时发送此消息。
        /// </summary>
        /// <remarks>
        /// 这是 Win32 中最常用于跨进程通信（IPC）传递字符串、结构体等复杂数据的同步消息。
        /// 接收方必须在消息处理函数（WndProc）返回前完成数据读取，否则数据所占用的共享内存会被系统回收。
        /// </remarks>
        COPYDATA = 0x004A,

        #region 💡 额外扩展的高级核心消息 (Custom Window Extension Messages)

        /// <summary>
        /// [0x001A] 系统全局配置或环境变量发生改变 (System settings changed)
        /// 核心用途：监听此消息可以实时捕获 Windows 11 系统的“深色/浅色模式”切换。
        /// </summary>
        SETTINGCHANGE = 0x001A,

        /// <summary>
        /// [0x001E] 全局系统时间或日期被用户或网络同步修改
        /// </summary>
        TIMECHANGE = 0x001E,

        /// <summary>
        /// [0x0026] 系统的输入法语言（键盘布局）发生切换（如中英文输入法切换）
        /// </summary>
        INPUTLANGCHANGE = 0x0026,

        /// <summary>
        /// [0x003A] 系统的字体资源库发生改变（如安装或卸载了新的字体）
        /// </summary>
        FONTCHANGE = 0x003A,

        /// <summary>
        /// [0x0211] 关联的打印队列或打印机设备状态发生改变
        /// </summary>
        SPOOLERSTATUS = 0x0211,

        /// <summary>
        /// [0x02E0] 显示器的 DPI 缩放比例发生改变 (Display DPI changed)
        /// 核心用途：当用户把窗口从 100% 缩放的屏幕拖到 150% 4K 屏幕时，用此消息进行高分辨率文字像素重绘。
        /// </summary>
        DPICHANGED = 0x02E0,

        /// <summary>
        /// [0x0047] 窗口位置、大小或 Z 轴顺序即将发生改变 (Window position or size is changing)
        /// </summary>
        WINDOWPOSCHANGED = 0x0047,

        /// <summary>
        /// [0x031F] DWM 桌面合成状态发生改变 (DWM composition state changed)
        /// </summary>
        DWMCOMPOSITIONCHANGED = 0x031F,

        /// <summary>
        /// [0x031E] DWM 窗口颜色或主题发生改变 (DWM colorization color changed)
        /// </summary>
        DWMCOLORIZATIONCOLORCHANGED = 0x031E,

        #endregion

        #region 设备与硬件变更消息

        /// <summary>
        /// [0x0219] 系统硬件或设备状态发生改变（如网卡插拔、U盘插入、网络启禁用等）
        /// </summary>
        DEVICECHANGE = 0x0219,

        /// <summary>
        /// [0x0218] 系统的电源管理状态发生改变（如电脑进入睡眠、唤醒、电量不足、切换交流电等）
        /// </summary>
        POWERBROADCAST = 0x0218,

        /// <summary>
        /// [0x001B] 打印机或设备模式设置改变
        /// </summary>
        DEVMODECHANGE = 0x001B,

        /// <summary>
        /// [0x007E] 显示器分辨率或屏幕显示配置发生改变（如插拔外接显示器、切换投屏模式）
        /// </summary>
        DISPLAYCHANGE = 0x007E,

        #endregion
    }

    #endregion

    #region 2. 系统指令标志 (SC_XXXX) - 配合 WM_SYSCOMMAND 使用

    /// <summary>
    /// 配合 WM_SYSCOMMAND 消息的特定系统指令参数（需使用 wParam 进行校对判断）
    /// </summary>
    public static class SysCommands
    {
        /// <summary>
        /// [0xF020] 最小化窗口指令 (Minimize Window)
        /// </summary>
        public const int SC_MINIMIZE = 0xF020;

        /// <summary>
        /// [0xF030] 最大化窗口指令 (Maximize Window)
        /// </summary>
        public const int SC_MAXIMIZE = 0xF030;

        /// <summary>
        /// [0xF120] 还原窗口指令：从最大化或最小化恢复正常大小 (Restore Window)
        /// </summary>
        public const int SC_RESTORE = 0xF120;

        /// <summary>
        /// [0xF060] 关闭窗口指令 (Close Window)
        /// </summary>
        public const int SC_CLOSE = 0xF060;

        /// <summary>
        /// [0xF010] 移动窗口指令 (Move Window)
        /// </summary>
        public const int SC_MOVE = 0xF010;

        /// <summary>
        /// [0xF000] 改变窗口大小指令 (Size Window)
        /// </summary>
        public const int SC_SIZE = 0xF000;
    }

    #endregion

    #region 3. 窗口基础样式标志 (GWL_STYLE / WS_XXXX) - 用于 Get/SetWindowLong

    /// <summary>
    /// 窗口常规或扩展属性检索标志
    /// </summary>
    public static class WindowLongIndices
    {
        /// <summary>
        /// [-16] 设置或获取常规窗口样式 (Sets/Gets standard window styles)
        /// </summary>
        public const int GWL_STYLE = -16;

        /// <summary>
        /// [-20] 设置或获取扩展窗口样式 (Sets/Gets extended window styles)
        /// </summary>
        public const int GWL_EXSTYLE = -20;
    }

    /// <summary>
    /// 常规窗口样式常量标志 (Standard Window Styles)
    /// </summary>
    public static class Styles
    {
        /// <summary>
        /// [0x00C00000] 包含原生标题栏的样式 (Window has a title bar caption)
        /// </summary>
        public const uint WS_CAPTION = 0x00C00000;

        /// <summary>
        /// [0x00040000] 包含可拖拽微调大小的粗边框样式 (Window has a sizing border / thick frame)
        /// </summary>
        public const uint WS_THICKFRAME = 0x00040000;

        /// <summary>
        /// [0x00020000] 允许窗口包含最小化功能盒/控制动画 (Window has a minimize button / box)
        /// </summary>
        public const uint WS_MINIMIZEBOX = 0x00020000;

        /// <summary>
        /// [0x00010000] 允许窗口包含最大化功能盒/控制动画 (Window has a maximize button / box)
        /// </summary>
        public const uint WS_MAXIMIZEBOX = 0x00010000;

        /// <summary>
        /// [0x00080000] 包含系统菜单栏样式 (Window has a system menu on its title bar)
        /// </summary>
        public const uint WS_SYSMENU = 0x00080000;
    }

    #endregion

    #region 4. 窗口定位刷新标志 (SWP_XXXX) - 用于 SetWindowPos

    /// <summary>
    /// 用于 SetWindowPos 函数的控制刷新行为的物理标志
    /// </summary>
    public static class SetWindowPosFlags
    {
        /// <summary>
        /// [0x0001] 维持当前大小：忽略 cx 和 cy 参数 (Retains the current size)
        /// </summary>
        public const uint SWP_NOSIZE = 0x0001;

        /// <summary>
        /// [0x0002] 维持当前位置：忽略 X 和 Y 参数 (Retains the current position)
        /// </summary>
        public const uint SWP_NOMOVE = 0x0002;

        /// <summary>
        /// [0x0004] 维持当前 Z 轴物理层级顺序 (Retains the current Z order)
        /// </summary>
        public const uint SWP_NOZORDER = 0x0004;

        /// <summary>
        /// [0x0020] 强制引发帧重算：使窗口应用通过 SetWindowLong 改变的最新样式 (Applies new styles set by SetWindowLong)
        /// 核心用途：修改完窗口无边框样式后，传入此参数能瞬间让系统重新刷新外观，激活原生阴影或转场动画。
        /// </summary>
        public const uint SWP_FRAMECHANGED = 0x0020;
    }

    #endregion

    #region 5. 显示状态与多显示器常量标志 (SW_XXXX / MONITOR_XXXX)

    /// <summary>
    /// 用于 ShowWindow 控制窗口显隐状态的动作标志
    /// </summary>
    public static class ShowWindowCommands
    {
        /// <summary> [3] 强制最大化激活显示 (Maximizes the window) </summary>
        public const int SW_MAXIMIZE = 3;
        /// <summary> [6] 强制最小化隐藏到任务栏 (Minimizes the window) </summary>
        public const int SW_MINIMIZE = 6;
        /// <summary> [9] 激活并从最大化或最小化状态恢复原始尺寸 (Restores the window) </summary>
        public const int SW_RESTORE = 9;
    }

    /// <summary>
    /// 用于 MonitorFromWindow 寻找物理显示器的降级机制标志
    /// </summary>
    public static class MonitorFlags
    {
        /// <summary>
        /// [0x00000002] 如果窗口不在任何显示器上，自动返回距离该窗口中心点最接近的物理显示器句柄。
        /// </summary>
        public const int MONITOR_DEFAULTTONEAREST = 0x00000002;
    }
    #endregion

    #region 6. 鼠标命中测试返回值标志 (HT_XXXX) - 专门用于配合 WM_NCHITTEST 消息

    /// <summary>
    /// 鼠标在 WM_NCHITTEST (0x0084) 消息中向系统汇报的位置返回值代码 (Hit-Test Codes)。
    /// 用于向操作系统宣告鼠标当前正停留在自定义窗口的哪个具体几何区域。
    /// </summary>
    public enum HitTest : int
    {
        /// <summary>
        /// [-1] 发生错误 (Error / Handled as error)
        /// </summary>
        ERROR = -1,

        /// <summary>
        /// [0] 无法确定的区域：交由系统默认或透传处理 (On the screen background or on a dividing line between windows)
        /// </summary>
        TRANSPARENT = -1,

        /// <summary>
        /// [1] 普通客户区 (Client Area)：即 WPF 布局内容区。鼠标在此区域会触发标准的 WPF 控件交互。
        /// </summary>
        HTCLIENT = 1,

        /// <summary>
        /// [2] 窗口标题栏/拖拽区域 (Caption / Title Bar Area)。
        /// 【无边框黄金用途】：只要把你在 XAML 中写的自定义标题栏区域在此消息中返回 2，
        /// 就能瞬间找回所有系统级原生交互：按住鼠标可自由拖拽窗口、双击可自动最大化或还原。
        /// </summary>
        HTCAPTION = 2,

        /// <summary>
        /// [9] 窗口最大化 / 还原控制按钮区域 (Maximize / Restore Button Area)。
        /// 【无边框黄金用途】：将你自定义的最大化按钮对应的物理屏幕坐标映射并在此消息中返回 9，
        /// 操作系统就会直接在你的网页/XAML按钮上【激活 Windows 11 原生的 Snap Layout (贴靠布局) 分屏浮窗控制面板】！
        /// </summary>
        HTMAXBUTTON = 9,

        /// <summary>
        /// [8] 窗口最小化控制按钮区域 (Minimize Button Area)
        /// </summary>
        HTMINBUTTON = 8,

        /// <summary>
        /// [20] 窗口关闭控制按钮区域 (Close Button Area)
        /// </summary>
        HTCLOSE = 20,

        #region 💡 边缘缩放测试标志 (用于完全不使用 WindowChrome 时手动实现拉伸)

        /// <summary> [10] 窗口左边缘 (Left sizing border) </summary>
        HTLEFT = 10,
        /// <summary> [11] 窗口右边缘 (Right sizing border) </summary>
        HTRIGHT = 11,
        /// <summary> [12] 窗口上边缘 (Top sizing border) </summary>
        HTTOP = 12,
        /// <summary> [15] 窗口下边缘 (Bottom sizing border) </summary>
        HTBOTTOM = 15,
        /// <summary> [13] 窗口左上角边缘 (Top-left corner) </summary>
        HTTOPLEFT = 13,
        /// <summary> [14] 窗口右上角边缘 (Top-right corner) </summary>
        HTTOPRIGHT = 14,
        /// <summary> [16] 窗口左下角边缘 (Bottom-left corner) </summary>
        HTBOTTOMLEFT = 16,
        /// <summary> [17] 窗口右下角边缘 (Bottom-right corner) </summary>
        HTBOTTOMRIGHT = 17

        #endregion
    }
    #endregion

    #region 7. Windows 特殊系统窗口

    /// <summary>
    /// Windows 特殊系统窗口句柄常量定义枚举（对应 Win32 的 HWND_XXXX 宏）。
    /// 主要服务于窗口层级查找、纯消息监听以及窗口置顶/非置顶控制。
    /// </summary>
    public enum SpecialWindowHandle : int
    {
        /// <summary>
        /// [HWND_NOTOPMOST] 将窗口放置在所有非置顶窗口之上，但位于置顶窗口之下。
        /// 用于安全解除窗口的“总在最前(Topmost)”状态。
        /// </summary>
        NoTopMost = -2,

        /// <summary>
        /// [HWND_TOPMOST] 将窗口放置在所有非置顶窗口之上。
        /// 即使窗口失去焦点，它也会始终保持在最前端（即 WPF 的 Topmost=true）。
        /// </summary>
        TopMost = -1,

        /// <summary>
        /// [HWND_TOP] 将窗口放置在 Z 序（Z-Order）的最顶层。
        /// 仅在当前瞬间置顶，不具备持续锁定的 Topmost 特性。
        /// </summary>
        Top = 0,

        /// <summary>
        /// [HWND_BOTTOM] 将窗口放置在 Z 序的最底层。
        /// 常用作壁纸、桌面挂件或不想遮挡任何应用的底层面板。
        /// </summary>
        Bottom = 1,

        /// <summary>
        /// [HWND_MESSAGE] 纯消息窗口专属的核心标志。
        /// 将隐形窗口挂载到该链条下，使其仅用于接收/分发系统级全局消息，不占用任何绘制与屏幕资源。
        /// </summary>
        Message = -3,

        /// <summary>
        /// [HWND_BROADCAST] 广播窗口句柄。
        /// 用于向系统中的所有顶层窗口广播自定义的 Win32 消息。
        /// </summary>
        Broadcast = 0xFFFF
    }


    #endregion
}

/// <summary>
/// 针对 SpecialWindowHandle 枚举的语法糖扩展类，实现一键安全转换。
/// </summary>
public static class SpecialWindowHandleExtensions
{
    /// <summary>
    /// 将枚举值安全转换为 Win32 API 所需的 IntPtr 强类型句柄。
    /// </summary>
    public static IntPtr ToIntPtr(this WindowNativeConstants.SpecialWindowHandle handle)
    {
        return new IntPtr((int)handle);
    }
}

