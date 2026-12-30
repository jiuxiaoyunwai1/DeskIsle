using System.Windows;

namespace DeskIsleWin;

public sealed class LaunchOptions
{
    public string? ConfigPath { get; private set; }
    public bool CheckUi { get; private set; }
    public bool CheckUiClick { get; private set; }
    public string OutDir { get; private set; } = IOPath.Combine(Environment.CurrentDirectory, "check-output");
    public bool NoManager { get; private set; }
    public bool LoginLaunch { get; private set; }

    public static LaunchOptions Parse(string[] args)
    {
        var options = new LaunchOptions();
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            switch (arg)
            {
                case "--config":
                    if (i + 1 < args.Length)
                    {
                        options.ConfigPath = IOPath.GetFullPath(args[++i]);
                    }

                    break;
                case "--out":
                    if (i + 1 < args.Length)
                    {
                        options.OutDir = IOPath.GetFullPath(args[++i]);
                    }

                    break;
                case "--check-ui":
                    options.CheckUi = true;
                    break;
                case "--click-test":
                    options.CheckUiClick = true;
                    break;
                case "--no-manager":
                    options.NoManager = true;
                    break;
                case "--login":
                    options.LoginLaunch = true;
                    break;
            }
        }

        options.CheckUi |= options.CheckUiClick;
        return options;
    }
}

public static class Program
{
    private static EventWaitHandle? _showManagerEvent;
    private static Thread? _listenerThread;

    [STAThread]
    public static int Main(string[] args)
    {
        var options = LaunchOptions.Parse(args);
        var app = new Application
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown
        };

        AppController? controller = null;
        try
        {
            app.Startup += (_, _) =>
            {
                try
                {
                    controller = Boot(app, options);
                }
                catch (Exception ex)
                {
                    LogStartupError(ex);
                    try
                    {
                        MessageBox.Show("启动失败：" + ex.Message, "桌屿", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                    catch
                    {
                    }

                    app.Shutdown(1);
                }
            };
            app.Exit += (_, _) =>
            {
                controller?.Dispose();
                _showManagerEvent?.Dispose();
                _showManagerEvent = null;
            };

            return app.Run();
        }
        catch (Exception ex)
        {
            LogStartupError(ex);
            try
            {
                MessageBox.Show("启动失败：" + ex.Message, "桌屿", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch
            {
            }

            return 1;
        }
    }

    private static void LogStartupError(Exception ex)
    {
        try
        {
            var path = IOPath.Combine(IOPath.GetTempPath(), "DeskIsle-startup.log");
            File.AppendAllText(path, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch
        {
        }
    }

    private static AppController? Boot(Application app, LaunchOptions options)
    {
        AppController? controller = null;

        if (options.CheckUi)
        {
            return SelfCheck.Run(app, options);
        }

        if (options.ConfigPath == null)
        {
            _showManagerEvent = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\DeskIsleWin.ShowManager", out var createdNew);
            if (!createdNew)
            {
                if (!options.LoginLaunch)
                {
                    _showManagerEvent.Set();
                }

                _showManagerEvent.Dispose();
                _showManagerEvent = null;
                app.Shutdown(0);
                return null;
            }

            _listenerThread = new Thread(() =>
            {
                var handle = _showManagerEvent;
                if (handle == null)
                {
                    return;
                }

                try
                {
                    while (handle.WaitOne())
                    {
                        try
                        {
                            app.Dispatcher.BeginInvoke(new Action(() => controller?.ShowManager()));
                        }
                        catch (InvalidOperationException)
                        {
                            break;
                        }
                        catch (TaskCanceledException)
                        {
                            break;
                        }
                    }
                }
                catch (ObjectDisposedException)
                {
                }
                catch (ThreadInterruptedException)
                {
                }
            })
            {
                IsBackground = true,
                Name = "DeskIsle single-instance listener"
            };
            _listenerThread.Start();
        }

        var configPath = options.ConfigPath ?? IOPath.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DeskIsle", "widgets.json");

        var store = new WidgetStore(configPath, DefaultLibrary.Create);
        var testMode = options.ConfigPath != null;
        var loginItem = testMode ? new LoginItem(new MemoryLoginStartupStore()) : new LoginItem();
        controller = new AppController(store, testMode, loginItem);
        controller.Start(openManager: !options.NoManager && !options.LoginLaunch);
        return controller;
    }
}
