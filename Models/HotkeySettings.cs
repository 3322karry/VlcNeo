namespace VlcNeo.Models;

/// <summary>
/// 单个快捷键绑定：动作名称 → 按键 + 修饰键
/// </summary>
public class HotkeyBinding
{
    /// <summary>动作标识符（如 "PlayPause", "SeekForward" 等）</summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>显示名称（如 "播放/暂停"）</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>默认分组（如 "播放控制", "音量"）</summary>
    public string Group { get; set; } = "通用";

    /// <summary>主键 (Windows.System.VirtualKey 数值)</summary>
    public int Key { get; set; }

    /// <summary>是否需要 Ctrl</summary>
    public bool Ctrl { get; set; }

    /// <summary>是否需要 Alt</summary>
    public bool Alt { get; set; }

    /// <summary>是否需要 Shift</summary>
    public bool Shift { get; set; }

    /// <summary>可读的按键名称</summary>
    public string KeyName => ((Windows.System.VirtualKey)Key).ToString();

    /// <summary>完整修饰键 + 按键字符串（如 "Ctrl+Space", "F"）</summary>
    public string DisplayKey
    {
        get
        {
            var parts = new List<string>();
            if (Ctrl) parts.Add("Ctrl");
            if (Alt) parts.Add("Alt");
            if (Shift) parts.Add("Shift");
            parts.Add(KeyName);
            return string.Join("+", parts);
        }
    }

    public HotkeyBinding Clone()
    {
        return new HotkeyBinding
        {
            Action = Action,
            DisplayName = DisplayName,
            Group = Group,
            Key = Key,
            Ctrl = Ctrl,
            Alt = Alt,
            Shift = Shift
        };
    }
}

/// <summary>
/// 所有可配置快捷键的默认值
/// </summary>
public static class DefaultHotkeys
{
    public static List<HotkeyBinding> GetAll()
    {
        return new List<HotkeyBinding>
        {
            new() { Action = "PlayPause",    DisplayName = "播放/暂停",    Group = "播放控制", Key = (int)Windows.System.VirtualKey.Space },
            new() { Action = "Stop",         DisplayName = "停止",        Group = "播放控制", Key = (int)Windows.System.VirtualKey.S, Ctrl = true },
            new() { Action = "SeekForward",  DisplayName = "快进 10 秒",   Group = "跳转",     Key = (int)Windows.System.VirtualKey.Right },
            new() { Action = "SeekBackward", DisplayName = "快退 10 秒",   Group = "跳转",     Key = (int)Windows.System.VirtualKey.Left },
            new() { Action = "Previous",     DisplayName = "上一曲",      Group = "播放控制", Key = (int)Windows.System.VirtualKey.Left, Ctrl = true },
            new() { Action = "Next",         DisplayName = "下一曲",      Group = "播放控制", Key = (int)Windows.System.VirtualKey.Right, Ctrl = true },
            new() { Action = "VolumeUp",     DisplayName = "音量加",      Group = "音量",     Key = (int)Windows.System.VirtualKey.Up },
            new() { Action = "VolumeDown",   DisplayName = "音量减",      Group = "音量",     Key = (int)Windows.System.VirtualKey.Down },
            new() { Action = "ToggleMute",   DisplayName = "静音/取消",    Group = "音量",     Key = (int)Windows.System.VirtualKey.M },
            new() { Action = "ToggleFullScreen", DisplayName = "全屏",    Group = "视图",     Key = (int)Windows.System.VirtualKey.F },
            new() { Action = "NextFrame",    DisplayName = "逐帧播放",     Group = "播放控制", Key = (int)Windows.System.VirtualKey.E },
            new() { Action = "ToggleRepeatOne",  DisplayName = "单曲循环", Group = "播放控制", Key = (int)Windows.System.VirtualKey.R, Ctrl = true },
            new() { Action = "ToggleRepeatAll",  DisplayName = "列表循环", Group = "播放控制", Key = (int)Windows.System.VirtualKey.T, Ctrl = true },
            new() { Action = "ToggleShuffle",    DisplayName = "随机播放", Group = "播放控制", Key = (int)Windows.System.VirtualKey.U, Ctrl = true },
        };
    }
}
