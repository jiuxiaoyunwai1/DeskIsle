using Microsoft.Win32;

namespace DeskIsleWin;

public interface ILoginStartupStore
{
    string? ReadCommand();
    void WriteCommand(string command);
    void DeleteCommand();
}

/// <summary>Stores the opt-in DeskIsle auto-start command under HKCU Run.</summary>
public sealed class RegistryLoginStartupStore : ILoginStartupStore
{
    public const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string ValueName = "DeskIsle";

    public string? ReadCommand()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        return key?.GetValue(ValueName) as string;
    }

    public void WriteCommand(string command)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
            ?? throw new InvalidOperationException("无法打开当前用户启动项注册表键。");
        key.SetValue(ValueName, command, RegistryValueKind.String);
    }

    public void DeleteCommand()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
        if (key?.GetValue(ValueName) != null)
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }
}

/// <summary>In-memory startup store used by unit tests and --check-ui so the user's real Registry is never touched.</summary>
public sealed class MemoryLoginStartupStore : ILoginStartupStore
{
    public string? StoredCommand { get; set; }
    public Exception? NextError { get; set; }

    public string? ReadCommand() => StoredCommand;

    public void WriteCommand(string command)
    {
        if (NextError != null)
        {
            var ex = NextError;
            NextError = null;
            throw ex;
        }

        StoredCommand = command;
    }

    public void DeleteCommand()
    {
        if (NextError != null)
        {
            var ex = NextError;
            NextError = null;
            throw ex;
        }

        StoredCommand = null;
    }
}

/// <summary>Manages opt-in launch-at-login for DeskIsle on Windows.</summary>
public sealed class LoginItem
{
    private readonly ILoginStartupStore _store;
    private readonly string _executablePath;

    public bool Enabled { get; private set; }
    public string? LastError { get; private set; }
    public event Action? Changed;

    public LoginItem(ILoginStartupStore? store = null, string? executablePath = null)
    {
        _store = store ?? new RegistryLoginStartupStore();
        _executablePath = executablePath ?? ResolveExecutablePath();
        Refresh();
    }

    public static string ResolveExecutablePath()
    {
        var processPath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(processPath))
        {
            return processPath;
        }

        return IOPath.Combine(AppContext.BaseDirectory, "DeskIsle.exe");
    }

    public static string BuildCommand(string executablePath)
    {
        var trimmed = executablePath.Trim().Trim('"');
        return $"\"{trimmed}\" --login";
    }

    public void Refresh()
    {
        try
        {
            var cmd = _store.ReadCommand();
            Enabled = !string.IsNullOrWhiteSpace(cmd);
        }
        catch (Exception ex)
        {
            Enabled = false;
            LastError = "无法读取登录启动项：" + ex.Message;
        }
    }

    public bool SetEnabled(bool enabled)
    {
        try
        {
            if (enabled)
            {
                if (string.IsNullOrWhiteSpace(_executablePath))
                {
                    throw new InvalidOperationException("找不到当前程序的可执行文件路径。");
                }

                _store.WriteCommand(BuildCommand(_executablePath));
            }
            else
            {
                _store.DeleteCommand();
            }

            LastError = null;
            Refresh();
            Changed?.Invoke();
            return Enabled == enabled;
        }
        catch (Exception ex)
        {
            Refresh();
            LastError = "无法更新登录启动项：" + ex.Message;
            Changed?.Invoke();
            return false;
        }
    }
}
