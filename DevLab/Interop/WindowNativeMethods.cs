using System;
using System.Text;

namespace DevLab.Interop;

public class WindowNativeMethods
{
    #region 1. 结构体与委托定义 (Structures & Delegates)

    /// <summary>
    /// 定义窗口子类过程（Subclass Procedure）的函数签名。
    /// 用于被系统底层调用来拦截和处理特定的窗口消息。
    /// </summary>
    public delegate IntPtr WndSubclassProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam, UIntPtr uIdSubclass, IntPtr dwRefData);

    /// <summary>
    /// 定义回调函数的委托签名
    /// </summary>
    /// <param name="hWnd"></param>
    /// <param name="lParam"></param>
    /// <returns></returns>
    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    /// <summary>
    /// Win32 坐标点结构体 (POINT)
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int X;
        public int Y;
    }

    /// <summary>
    /// Win32 矩形区域结构体 (RECT)
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    // 用于传输数据的 Win32 结构体
    [StructLayout(LayoutKind.Sequential)]
    public struct COPYDATASTRUCT
    {
        public IntPtr dwData;    // 任意自定义标志
        public int cbData;       // 数据大小（字节数）
        public IntPtr lpData;    // 指向数据的指针
    }

    /// <summary>
    /// 包含显示器参数的结构体 (MONITORINFO)
    /// 专门用于在无边框窗口最大化时，安全获取扣除任务栏后的工作区尺寸。
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    public struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public int dwFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct WINDOWPLACEMENT
    {
        public int length;
        public uint flags;
        public uint showCmd;
        public POINT ptMinPosition;
        public POINT ptMaxPosition;
        public RECT rcNormalPosition;
    }

    /// <summary>
    /// 包含窗口尺寸和位置限制的结构体 (MINMAXINFO)
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct MINMAXINFO
    {
        public POINT ptReserved;
        public POINT ptMaxSize;        // 窗口最大化时的尺寸
        public POINT ptMaxPosition;    // 窗口最大化时的左上角坐标
        public POINT ptMinTrackSize;   // 窗口拖动时的最小尺寸
        public POINT ptMaxTrackSize;   // 窗口拖动时的最大尺寸
    }

    #endregion

    #region 2. 窗口子类化 API (ComCtl32.dll)

    /// <summary>
    /// 为窗口设置一个子类过程（Subclass Procedure），相比标准的 GWL_WNDPROC 钩子更安全，不易导致消息链断裂。
    /// </summary>
    [DllImport("comctl32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetWindowSubclass(IntPtr hwnd, WndSubclassProc pfnSubclass, UIntPtr uIdSubclass, IntPtr dwRefData);

    /// <summary>
    /// 移除已经挂载的窗口子类过程。
    /// </summary>
    [DllImport("comctl32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool RemoveWindowSubclass(IntPtr hwnd, WndSubclassProc pfnSubclass, UIntPtr uIdSubclass);

    /// <summary>
    /// 将捕获的消息安全传递给默认或链条中的下一个窗口子类过程，确保系统默认动画和核心行为能够正常执行。
    /// </summary>
    [DllImport("comctl32.dll")]
    public static extern IntPtr DefSubclassProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    #endregion

    #region 3. 窗体状态与消息控制 API (User32.dll)

    /// <summary>
    /// 调用 Windows 底层 user32.dll 中的 IsWindow 函数
    /// </summary>
    /// <param name="hWnd">目标窗口的句柄（即窗口在系统中的唯一身份证号）</param>
    /// <returns>如果窗口存在且有效，返回 true；如果窗口不存在或已被销毁，返回 false</returns>
    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    // 将 Win32 原生的布尔值（4字节），正确翻译（封送）为 C# 的 bool 类型（1字节）
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool IsWindow(IntPtr hWnd);

    /// <summary>
    /// 控制窗口的显示状态（如最大化、最小化、正常显示），用它来触发系统原生转场动画。
    /// </summary>
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    /// <summary>
    /// 向指定窗口同步发送消息。
    /// </summary>
    [DllImport("user32.dll")]
    public static extern IntPtr SendMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    /// <summary>
    /// 将跨进程通信数据结构（COPYDATASTRUCT）同步发送到指定的窗口。
    /// </summary>
    /// <param name="hWnd">接收数据的目标窗口句柄。</param>
    /// <param name="Msg">必须为 <c>WindowNativeConstants.WM_COPYDATA</c> (0x004A)。</param>
    /// <param name="wParam">发送数据的窗口句柄（通常传入当前进程的主窗体句柄，或传入 <c>IntPtr.Zero</c>）。</param>
    /// <param name="lParam">引用包含要传递的数据和大小的 <see cref="WindowNativeConstants.COPYDATASTRUCT"/> 结构体。</param>
    /// <returns>如果接收方应用程序成功处理了数据，则返回 <c>1</c> (True)；否则返回 <c>0</c> (False)。</returns>
    /// <remarks>
    /// 在发送 <c>WM_COPYDATA</c> 消息时，必须使用 <c>ref</c> 传递结构体。
    /// Windows 会在底层自动将该结构体指向的内存映射复制到目标进程的地址空间中。
    /// 这是一个阻塞同步方法，在目标进程的 WndProc 返回之前，源进程申请的非托管内存绝对不能被提前释放。
    /// </remarks>
    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    public static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, ref COPYDATASTRUCT lParam);

    /// <summary>
    /// 获取当前鼠标在屏幕上的全局绝对物理坐标。
    /// </summary>
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetCursorPos(out POINT lpPoint);

    /// <summary>
    /// 获取系统范围内的各种度量或配置信息（如屏幕物理边框宽度、标题栏默认高度等）。
    /// </summary>
    [DllImport("user32.dll")]
    public static extern int GetSystemMetrics(int nIndex);

    /// <summary>
    /// 注册一个在整个系统中唯一的特殊 Windows 消息。
    /// </summary>
    /// <param name="lpString">定义消息的字符串。</param>
    /// <returns>返回注册的消息标识符（Message ID）。如果失败则返回 0。</returns>
    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    public static extern uint RegisterWindowMessage(string lpString);

    /// <summary>
    /// 将指定的消息投递到系统的所有顶层窗口中。
    /// 该方法是非阻塞的（Post），消息丢给系统队列后立即返回，绝不等待目标进程响应，因此新进程绝不会卡死。
    /// </summary>
    /// <param name="hWnd">接收消息的窗口句柄。使用 HWND_BROADCAST (0xFFFF) 表示广播给所有顶层窗口。</param>
    /// <param name="Msg">要发送的消息标识符（Message ID）。</param>
    /// <param name="wParam">其他的消息特定信息。</param>
    /// <param name="lParam">其他的消息特定信息。</param>
    /// <returns>如果函数成功，返回 <c>true</c>；如果失败，返回 <c>false</c>。</returns>
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    #endregion

    #region 4. 窗口样式与坐标控制 API (User32.dll)

    /// <summary>
    /// 获取指定窗口的属性/扩展样式标志。
    /// </summary>
    [DllImport("user32.dll", SetLastError = true)]
    public static extern uint GetWindowLong(IntPtr hWnd, int nIndex);

    /// <summary>
    /// 动态改变指定窗口的属性/样式，例如一键找回系统边框阴影、剥离或者附加标题栏样式等。
    /// </summary>
    [DllImport("user32.dll", SetLastError = true)]
    public static extern int SetWindowLong(IntPtr hWnd, int nIndex, uint dwNewLong);

    /// <summary>
    /// 改变指定窗口的位置、大小和 Z 轴物理顺序。通常配合 SWP_FRAMECHANGED 标志强制让 DWM 重新计算无边框尺寸。
    /// </summary>
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetWindowPlacement(IntPtr hwnd, ref WINDOWPLACEMENT placement);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetWindowPlacement(IntPtr hwnd, in WINDOWPLACEMENT placement);

    /// <summary>
    /// 异步设置指定窗口的显示状态。该函数不会阻塞调用线程。
    /// </summary>
    /// <param name="hWnd">目标窗口的句柄（IntPtr）。</param>
    /// <param name="nCmdShow">指定窗口如何显示。控制宏：9 表示还原并激活窗口。</param>
    /// <returns>如果窗口之前是可见的，返回 <c>true</c>；如果窗口之前是被隐藏的，返回 <c>false</c>。</returns>
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool ShowWindowAsync(IntPtr hWnd, int nCmdShow);

    /// <summary>
    /// 将指定窗口的线程带到前台，并激活该窗口。
    /// 键盘输入将转向该窗口，并为用户更改各种视觉标记。
    /// </summary>
    /// <param name="hWnd">将被激活并带到前台的窗口句柄。</param>
    /// <returns>如果窗口被带到前台，返回 <c>true</c>；如果失败，返回 <c>false</c>。</returns>
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    /// <summary>
    /// 枚举屏幕上的所有顶层窗口。该函数将每个窗口的句柄传递给应用程序定义的回调函数。
    /// </summary>
    /// <param name="lpEnumFunc">指向应用程序定义的回调函数的指针（委托）。</param>
    /// <param name="lParam">指定要传递给回调函数的应用程序定义的值。</param>
    /// <returns>如果函数成功，返回 <c>true</c>；如果失败，返回 <c>false</c>。</returns>
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    /// <summary>
    /// 检索创建指定窗口的线程的标识符，以及创建该窗口的进程的标识符（PID）。
    /// </summary>
    /// <param name="hWnd">窗口的句柄。</param>
    /// <param name="lpdwProcessId">指向接收进程标识符（PID）的变量的指针。</param>
    /// <returns>返回创建窗口的线程的标识符。</returns>
    [DllImport("user32.dll", SetLastError = true)]
    public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    /// <summary>
    /// 检索指定窗口所属的类的名称。
    /// </summary>
    /// <param name="hWnd">窗口的句柄，以及（间接地）窗口所属的类。</param>
    /// <param name="lpClassName">接收类名称字符串的缓冲区。</param>
    /// <param name="nMaxCount">缓冲区的大小（以字符为单位），包含终止空字符。</param>
    /// <returns>如果函数成功，返回复制到缓冲区的字符数（不包括终止空字符）；如果失败，返回 0。</returns>
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);


    /// <summary>
    /// 确定指定窗口的可见性状态。
    /// </summary>
    /// <param name="hWnd">要测试的窗口的句柄。</param>
    /// <returns>如果指定的窗口、其父窗口、其父父窗口等具有 WS_VISIBLE 样式，返回 <c>true</c>；否则返回 <c>false</c>。</returns>
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool IsWindowVisible(IntPtr hWnd);

    /// <summary>
    /// 在指定窗口的属性列表中添加一个新条目，或修改现有条目。
    /// 该函数将指定的字符串标签（属性名）与数据句柄相关联。
    /// </summary>
    /// <param name="hWnd">要接收新属性的窗口句柄。</param>
    /// <param name="lpString">指向以 null 结尾的字符串的指针，指定属性的名称。</param>
    /// <param name="hData">要与属性名关联的数据句柄。可以是任何 32 位或 64 位的值。</param>
    /// <returns>如果该属性条目成功添加到窗口中，返回 <c>true</c>；如果失败，返回 <c>false</c>。</returns>
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetPropW(IntPtr hWnd, string lpString, IntPtr hData);

    /// <summary>
    /// 从指定窗口的属性列表中检索数据句柄。该属性名必须事先通过 <c>SetProp</c> 添加。
    /// 该操作完全由操作系统窗口管理器在内核级别响应，不会向目标窗口发送任何消息，因此绝不阻塞。
    /// </summary>
    /// <param name="hWnd">要搜索属性列表的窗口句柄。</param>
    /// <param name="lpString">指定要检索的属性名称的字符串。</param>
    /// <returns>如果属性列表包含该字符串，则返回关联的数据句柄；如果未找到，则返回 <c>IntPtr.Zero</c>。</returns>
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr GetPropW(IntPtr hWnd, string lpString);

    /// <summary>
    /// 从指定窗口的属性列表中移除一个条目。
    /// 应用程序在销毁通过 <c>SetProp</c> 创建的属性条目时，必须使用该函数显式将其移除。
    /// </summary>
    /// <param name="hWnd">要更改其属性列表的窗口句柄。</param>
    /// <param name="lpString">指定要移除的属性名称的字符串。</param>
    /// <returns>返回从属性列表中移除的数据句柄。如果未找到指定的属性名，则返回 <c>IntPtr.Zero</c>。</returns>
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr RemovePropW(IntPtr hWnd, string lpString);

    #endregion

    #region 进程方面

    /// <summary>
    /// 向全局原子表中添加一个 Unicode 字符串，并返回一个唯一标识该字符串的 16 位原子 ID。
    /// </summary>
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern ushort GlobalAddAtom(string lpString);

    /// <summary>
    /// 从全局原子表中检索与指定原子 ID 关联的字符串。
    /// </summary>
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern uint GlobalGetAtomName(ushort nAtom, System.Text.StringBuilder lpBuffer, int nSize);

    /// <summary>
    /// 减少指定全局原子的引用计数。当引用计数归零时，该字符串将从全局原子表中彻底从内存中销毁。
    /// </summary>
    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern ushort GlobalDeleteAtom(ushort nAtom);

    #endregion

    #region 5. 多显示器适配 API (User32.dll)

    /// <summary>
    /// 获取指定窗口目前所在（或最贴近）的物理显示器句柄 (HMONITOR)。
    /// </summary>
    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr MonitorFromWindow(IntPtr hwnd, int dwFlags);

    /// <summary>
    /// 获取指定显示器的相关参数（包含屏幕总物理尺寸、扣除任务栏后的工作区尺寸等）。
    /// </summary>
    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    #endregion
}
