global using System.Runtime.InteropServices;
global using System.Windows.Interop;
using System;

namespace DevLab.Interop;

/// <summary>
/// DwmInterop 类提供了一系列静态方法，用于通过 P/Invoke 调用 Windows DWM (Desktop Window Manager) API 来修改 WPF 窗口的原生外观和行为。
/// </summary>
public static class DwmNativeMethods
{
    #region DWM 窗口属性枚举 (DWMWINDOWATTRIBUTE)

    /// <summary>
    /// 对应 Win32 的 DWMWINDOWATTRIBUTE 枚举，用于 DwmSetWindowAttribute 函数。
    /// </summary>
    public enum DwmWindowAttribute : uint
    {
        /// <summary>
        /// 窗口转场动画类型 (Win10+)
        /// </summary>
        TransitionsForceDisabled = 3,

        /// <summary>
        /// 极老版本 Win10 (1903以下) 的沉浸式深色模式属性代号
        /// </summary>
        UseImmersiveDarkModeOld = 19,

        /// <summary>
        /// 现代 Win10 (1903+) / Win11 的沉浸式深色模式属性代号
        /// </summary>
        UseImmersiveDarkMode = 20,

        /// <summary>
        /// 窗口圆角裁剪偏好 (Win11+)
        /// </summary>
        WindowCornerPreference = 33,

        /// <summary>
        /// [属性 34] 控制 Windows 11 原生窗口最外圈细边框的线条颜色 (Win11 22H2+)
        /// 支持通过 COLORREF 格式写入任意自定义颜色，是实现跟随焦点变色的核心纽带。
        /// </summary>
        BorderColor = 34,

        /// <summary>
        /// 窗口系统后备材质/背景类型，如 Mica 云母、Acrylic 亚克力 (Win11 22H2+)
        /// </summary>
        SystemBackdropType = 38
    }

    #endregion

    #region 属性值枚举 (用于具体特性的参数传入)

    /// <summary>
    /// 窗口圆角裁剪偏好值 (DWM_WINDOW_CORNER_PREFERENCE)
    /// </summary>
    public enum DwmWindowCornerPreference : int
    {
        /// <summary> 保持系统默认裁剪行为 </summary>
        Default = 0,
        /// <summary> 强制直角（不要圆角） </summary>
        DoNotRound = 1,
        /// <summary> 强制优雅的原生大圆角 (Win11 标准窗口) </summary>
        Round = 2,
        /// <summary> 强制小圆角 (类似弹出菜单或小工具) </summary>
        RoundSmall = 3
    }

    /// <summary>
    /// 窗口系统后备背景材质类型 (DWM_SYSTEM_BACKDROP_TYPE)
    /// </summary>
    public enum DwmSystemBackdropType : int
    {
        /// <summary> 自动或不应用任何系统背景，默认不应用任何系统背景（由 WPF 自身负责渲染） </summary>
        Auto = 0,

        /// <summary> 禁用系统背景材质 </summary>
        None = 1,

        /// <summary> 纯正丝滑的云母 (Mica) 随桌面壁纸变色的高级感背景 </summary>
        Mica = 2,

        /// <summary> 亚克力 (Acrylic) 半透明毛玻璃质感，通常用于对话框或临时/瞬态窗口 </summary>
        Acrylic = 3,

        /// <summary> 变奏版云母 (Mica Alt / Tabbed) 材质，具有更强的背景色内敛感，适用于带有标签页的窗口 </summary>
        Tabbed = 4
    }

    /// <summary>
    /// 边框颜色预设枚举，DWM 边框颜色偏好值（DWM_BORDER_COLOR_PREFERENCE，Win11 22H2+）
    /// </summary>
    public enum DwmBorderColorPreference : uint
    {
        /// <summary>
        /// 恢复系统默认托管（即原生的 -1 转为无符号码）
        /// </summary>
        SystemDefault = 0xFFFFFFFF,

        /// <summary>
        /// 彻底隐藏/不绘制原生边框（如果你想要纯扁平化）
        /// </summary>
        SuppressBorder = 0xFFFFFFFE, 
    }

    #endregion

    #region 设置标题栏主题（黑色或默认）

    [StructLayout(LayoutKind.Sequential)]
    private struct OSVERSIONINFOEX
    {
        public int dwOSVersionInfoSize;
        public int dwMajorVersion;
        public int dwMinorVersion;
        public int dwBuildNumber;
        public int dwPlatformId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szCSDVersion;
        public ushort wServicePackMajor;
        public ushort wServicePackMinor;
        public ushort wSuiteMask;
        public byte wProductType;
        public byte wReserved;
    }

    [DllImport("ntdll.dll", SetLastError = true)]
    private static extern int RtlGetVersion(ref OSVERSIONINFOEX versionInfo);

    /// <summary>
    /// 获取真实的 Windows 系统版本号（不受 app.manifest 兼容性清单限制）
    /// </summary>
    private static Version GetRealWindowsVersion()
    {
        OSVERSIONINFOEX osInfo = new OSVERSIONINFOEX
        {
            dwOSVersionInfoSize = Marshal.SizeOf(typeof(OSVERSIONINFOEX))
        };

        if (RtlGetVersion(ref osInfo) == 0)
        {
            return new Version(osInfo.dwMajorVersion, osInfo.dwMinorVersion, osInfo.dwBuildNumber);
        }

        return Environment.OSVersion.Version;
    }

    /// <summary>
    /// 根据 Windows 版本自动获取正确的 DWM 属性常量
    /// </summary>
    private static int GetDarkResourceAttribute()
    {
        Version ver = GetRealWindowsVersion();

        // 检查当前系统是否为 Windows 10 或 Windows 11 (主版本号 >= 10)
        if (ver.Major >= 10)
        {
            // Build >= 18985 (Win10 20H1 预览版 / 2004 正式版 19041+ / Win11 22000+) 使用 20
            if (ver.Build >= 18985)
            {
                return (int)DwmWindowAttribute.UseImmersiveDarkMode; // 返回 20
            }
            // Build 17763 ~ 18363 (Win10 1809 / 1903 / 1909) 使用未公开代号 19
            else if (ver.Build >= 17763)
            {
                return (int)DwmWindowAttribute.UseImmersiveDarkModeOld; // 返回 19
            }
        }

        return (int)DwmWindowAttribute.UseImmersiveDarkMode; // 默认返回 20
    }

    /// <summary>
    /// 修改指定 WPF 窗口的原生标题栏颜色
    /// </summary>
    /// <param name="window">需要修改的目标 WPF 窗口对象</param>
    /// <param name="isDark">true 为黑色标题栏，false 为默认浅色标题栏</param>
    public static void SetTitleBarTheme(System.Windows.Window window, bool isDark)
    {
        // 健壮性检查：防止传入空对象导致崩溃
        if (window == null) return;

        // 通过传入的 window 对象，获取其在操作系统中的原生窗口句柄 (HWND)
        IntPtr hwnd = new WindowInteropHelper(window).Handle;

        // 动态获取当前系统对应的属性代号（19 或 20）
        int attribute = GetDarkResourceAttribute();

        // 检查句柄是否有效（如果窗口未完全初始化或已关闭，句柄可能为零）
        if (hwnd != IntPtr.Zero)
        {
            int value = isDark ? 1 : 0;

            // 调用 Windows API 修改标题栏
            DwmSetWindowAttribute(hwnd, attribute, ref value, sizeof(int));
        }
        else
        {
            // 如果此时句柄还没创建好（比如在 Window 构造函数中提前调用了），
            // 监听窗口的 SourceInitialized 事件，确保在句柄创建完成后自动补调一次
            window.SourceInitialized += (s, e) =>
            {
                IntPtr lateHwnd = new WindowInteropHelper(window).Handle;
                if (lateHwnd != IntPtr.Zero)
                {
                    int value = isDark ? 1 : 0;
                    DwmSetWindowAttribute(lateHwnd, attribute, ref value, sizeof(int));
                }
            };
        }
    }

    /// <summary>
    /// 直接通过窗口句柄修改标题栏颜色的重载方法（适用于已经获取到 HWND 的场景）
    /// </summary>
    /// <param name="hwnd"></param>
    /// <param name="isDark"></param>
    public static void SetTitleBarTheme(IntPtr hwnd, bool isDark)
    {
        // 检查句柄是否有效（如果窗口未完全初始化或已关闭，句柄可能为零）
        if (hwnd != IntPtr.Zero)
        {
            // 动态获取当前系统对应的属性代号（19 或 20）
            int attribute = GetDarkResourceAttribute();

            int value = isDark ? 1 : 0;

            // 调用 Windows API 修改标题栏
            DwmSetWindowAttribute(hwnd, attribute, ref value, sizeof(int));
        }
    }

    #endregion

    #region 设置系统级背景材质（云母、亚克力等）

    /// <summary>
    /// 为窗口启用 Windows 11 的系统级背景材质（如云母或亚克力）
    /// </summary>
    /// <param name="window">WPF 窗口实例（注意：此窗口在 XAML 中的 Background 必须设为 Transparent，否则会挡住材质）</param>
    /// <param name="backdropType">窗体质感枚举</param>
    public static void SetWindowSystemBackdrop(System.Windows.Window window, DwmSystemBackdropType backdropType)
    {
        if (window == null) return;
        IntPtr hwnd = new WindowInteropHelper(window).Handle;

        if (hwnd != IntPtr.Zero)
        {
            int typeValue = (int)backdropType;
            // 调用 DWM 设置窗口背景材质
            DwmSetWindowAttribute(hwnd, DwmWindowAttribute.SystemBackdropType, ref typeValue, sizeof(int));
        }
        else
        {
            // 句柄未创建时延迟调用
            window.SourceInitialized += (s, e) =>
            {
                IntPtr lateHwnd = new WindowInteropHelper(window).Handle;
                if (lateHwnd != IntPtr.Zero)
                {
                    int typeValue = (int)backdropType;
                    DwmSetWindowAttribute(lateHwnd, DwmWindowAttribute.SystemBackdropType, ref typeValue, sizeof(int));
                }
            };
        }
    }

    /// <summary>
    /// 为窗口注入 Windows 11 原生的现代模糊背景材质
    /// </summary>
    /// <param name="window">WPF 窗口实例（注意：此窗口在 XAML 中的 Background 必须设为 Transparent，否则会挡住材质）</param>
    /// <param name="backdropType">0:自动, 1:无(纯色), 2:Mica云母高级雾面, 3:Acrylic亚克力高透玻璃, 4:MicaAlt深邃云母</param>
    public static void SetWindowSystemBackdrop(System.Windows.Window window, int backdropType)
    {
        IntPtr hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd != IntPtr.Zero)
        {
            DwmSetWindowAttribute(hwnd, DwmWindowAttribute.SystemBackdropType, ref backdropType, sizeof(int));
        }
    }

    /// <summary>
    /// 为窗口启用 Windows 11 的系统级背景材质（如云母或亚克力）（适用于已经获取到 HWND 的场景）
    /// </summary>
    /// <param name="hwnd"></param>
    /// <param name="backdropType"></param>
    public static void SetWindowSystemBackdrop(IntPtr hwnd, DwmSystemBackdropType backdropType)
        => TrySetWindowSystemBackdrop(hwnd, backdropType);

    private static bool TrySetWindowSystemBackdrop(IntPtr hwnd, DwmSystemBackdropType backdropType)
    {
        int value = (int)backdropType;
        return hwnd != IntPtr.Zero &&
            DwmSetWindowAttribute(hwnd, DwmWindowAttribute.SystemBackdropType, ref value, sizeof(int)) >= 0;
    }

    /// <summary>将系统材质延伸到整个客户区。仅在成功后才应让 WPF 背景透明。</summary>
    public static bool TrySetFullWindowBackdrop(IntPtr hwnd, DwmSystemBackdropType backdropType)
    {
        if (!TrySetWindowSystemBackdrop(hwnd, backdropType)) return false;

        // 负边距表示将 DWM 窗框扩展至整个窗口，而非只绘制标题栏。
        var margins = new Margins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
        if (DwmExtendFrameIntoClientArea(hwnd, ref margins) >= 0) return true;

        SetWindowSystemBackdrop(hwnd, DwmSystemBackdropType.Auto);
        return false;
    }

    /// <summary>
    /// 为窗口注入 Windows 11 原生的现代模糊背景材质，直接通过窗口句柄设置系统级背景材质的重载方法（适用于已经获取到 HWND 的场景）
    /// </summary>
    /// <param name="hwnd">窗口句柄</param>
    /// <param name="backdropType">0:自动, 1:无(纯色), 2:Mica云母高级雾面, 3:Acrylic亚克力高透玻璃, 4:MicaAlt深邃云母</param>
    public static void SetWindowSystemBackdrop(IntPtr hwnd, int backdropType)
    {
        if (hwnd != IntPtr.Zero)
        {
            DwmSetWindowAttribute(hwnd, DwmWindowAttribute.SystemBackdropType, ref backdropType, sizeof(int));
        }
    }

    #endregion

    #region 设置窗口圆角裁剪偏好

    /// <summary>
    /// 控制无边框窗口的原生圆角裁剪偏好
    /// </summary>
    /// <param name="window">WPF 窗口实例</param>
    /// <param name="preference">0:系统默认, 1:强行纯直角(无圆角), 2:Win11标准大圆角, 3:小圆角</param>
    public static void SetWindowCornerPreference(System.Windows.Window window, int preference)
    {
        IntPtr hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd != IntPtr.Zero)
        {
            DwmSetWindowAttribute(hwnd, DwmWindowAttribute.WindowCornerPreference, ref preference, sizeof(int));
        }
    }

    /// <summary>
    /// 直接通过窗口句柄设置无边框窗口的原生圆角裁剪偏好（适用于已经获取到 HWND 的场景）
    /// </summary>
    /// <param name="hwnd"></param>
    /// <param name="preference"></param>
    public static void SetWindowCornerPreference(IntPtr hwnd, int preference)
    {
        if (hwnd != IntPtr.Zero)
        {
            DwmSetWindowAttribute(hwnd, DwmWindowAttribute.WindowCornerPreference, ref preference, sizeof(int));
        }
    }

    #endregion

    #region 设置窗口边框颜色偏好

    /// <summary>
    /// 强制修改窗口的原生外边框颜色（支持跟随主题变色）
    /// </summary>
    public static void SetWindowBorderColor(IntPtr hwnd, System.Windows.Media.Color color)
    {
        if (hwnd != IntPtr.Zero)
        {
            // 将 WPF 的 Color 转换为 Win32 的 COLORREF 格式 (0x00BBGGRR)
            int colorRef = color.R | (color.G << 8) | (color.B << 16);
            // 调用系统 API 强制修改边框颜色
            DwmSetWindowAttribute(hwnd, DwmWindowAttribute.BorderColor, ref colorRef, sizeof(int));
        }
    }

    /// <summary>
    /// 使用 DWM 特殊控制码来操作窗口边框（支持直接传入 DWM_COLOR_DEFAULT 或 DWM_COLOR_NONE）
    /// </summary>
    /// <param name="hwnd">窗口句柄</param>
    /// <param name="dwmControlCode">底层控制数值常数</param>
    public static void SetWindowBorderColor(IntPtr hwnd, int dwmControlCode)
    {
        if (hwnd != IntPtr.Zero)
        {
            // 直接将整型控制标志码发送给系统 DWM
            DwmSetWindowAttribute(hwnd, DwmWindowAttribute.BorderColor, ref dwmControlCode, sizeof(int));
        }
    }

    /// <summary>
    /// 将窗口边框颜色恢复为 Windows 11 系统原生默认状态（支持失去焦点自动变色）
    /// </summary>
    public static void SetWindowBorderColor(IntPtr hwnd, DwmBorderColorPreference preference)
    {
        if (hwnd != IntPtr.Zero)
        {
            // 关键核心：DWM 规范规定，传入 -1 (即 0xFFFFFFFF 或 DWM_COLOR_DEFAULT) 
            // 会清除当前窗口的自定义边框颜色属性，彻底交回给系统托管。
            // int colorRef = -1;
            // int colorRef = DWM_COLOR_DEFAULT;
            int colorRef = (int)preference;

            // 调用系统 API 移除自定义颜色，恢复默认
            DwmSetWindowAttribute(hwnd, DwmWindowAttribute.BorderColor, ref colorRef, sizeof(int));
        }
    }

    /// <summary>
    /// 开启或强制关闭该窗口的所有原生缩放/过渡动画
    /// </summary>
    /// <param name="hwnd">窗口句柄</param>
    /// <param name="disable">True 表示强行关掉所有过渡动画以杜绝闪烁；False 表示保留系统动画</param>
    public static int SetWindowTransitionsDisabled(IntPtr hwnd, bool disable = false)
    {
        int forceDisable = 0;
        if (hwnd != IntPtr.Zero)
        {
            forceDisable = disable ? 1 : 0;
        }

        return DwmSetWindowAttribute(hwnd, DwmWindowAttribute.TransitionsForceDisabled, ref forceDisable, sizeof(int));
    }

    #endregion

    #region P/Invoke 底层核心 C++ 函数导入

    [StructLayout(LayoutKind.Sequential)]
    private struct Margins
    {
        public int Left, Right, Top, Bottom;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);

    /// <summary>
    /// 向 Windows 系统的 DWM 引擎设置指定窗口的属性。
    /// </summary>
    /// <param name="hwnd">窗口的 Win32 句柄 (Handle)</param>
    /// <param name="dwAttribute">要设置的属性类型（对应 DwmWindowAttribute 枚举）</param>
    /// <param name="pvAttribute">指向属性值的指针（通常是 int 的引用或布尔值的引用）</param>
    /// <param name="cbAttribute">属性值所占的字节大小</param>
    /// <returns>HRESULT 错误码，0 代表成功执行 (S_OK)</returns>
    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, DwmWindowAttribute dwAttribute, ref int pvAttribute, int cbAttribute);

    /// <summary>
    /// 设置 DWM 窗口属性的系统函数
    /// </summary>
    /// <param name="hwnd">目标窗口的句柄 (Window Handle)</param>
    /// <param name="attr">要修改的属性枚举值 (Attribute)</param>
    /// <param name="attrValue">传入属性的具体值 (指针引用，通常是 int 类型的 0 或 1)</param>
    /// <param name="attrSize">传入属性值所占用的内存大小 (字节数)</param>
    /// <returns>返回 HRESULT 错误码，0 代表执行成功</returns>
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    /// <summary>
    /// DWM 控制函数（在自定义最大化悬停时，用来触发和刷新贴靠布局的外观）
    /// </summary>
    [DllImport("dwmapi.dll", PreserveSig = true)]
    public static extern int DwmDefWindowProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam, ref IntPtr plResult);

    #endregion

}




