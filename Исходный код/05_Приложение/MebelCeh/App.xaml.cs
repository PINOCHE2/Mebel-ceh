using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;

namespace MebelCeh;

public partial class App : Application
{
    private Mutex? _singleInstance;

    static App()
    {
        // Чтобы StringFormat в таблицах использовал русский формат чисел
        // (158 500,00), а не американский (158,500.00).
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(
                XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        // Одна копия приложения: иначе два окна входа и две сессии к базе.
        _singleInstance = new Mutex(true, @"Global\MebelCeh_SingleInstance", out var isFirst);
        if (!isFirst)
        {
            MessageBox.Show("ИС «Мебельный цех» уже запущена.", "Мебельный цех",
                MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandled;

        var login = new LoginWindow();
        MainWindow = login;
        login.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { _singleInstance?.ReleaseMutex(); } catch { /* мьютекс уже освобождён */ }
        _singleInstance?.Dispose();
        base.OnExit(e);
    }

    private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            "Непредвиденная ошибка:\n\n" + e.Exception.Message,
            "Ошибка",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }
}
