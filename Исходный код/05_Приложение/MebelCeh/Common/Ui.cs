using System.Windows;
using System.Windows.Markup;

namespace MebelCeh.Common;

public static class Ui
{
    public static void Info(string message, string title = "Сообщение")
        => MessageBox.Show(Owner(), message, title, MessageBoxButton.OK, MessageBoxImage.Information);

    public static void Error(string message, string title = "Ошибка")
        => MessageBox.Show(Owner(), message, title, MessageBoxButton.OK, MessageBoxImage.Error);

    public static bool Confirm(string message, string title = "Подтверждение")
        => MessageBox.Show(Owner(), message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    // Окна подтверждения привязываем к активному окну, чтобы они не терялись
    // за главным окном приложения.
    private static Window? Owner()
    {
        foreach (Window w in Application.Current?.Windows ?? new WindowCollection())
            if (w.IsActive) return w;

        var main = Application.Current?.MainWindow;
        return main?.IsVisible == true ? main : null;
    }

    public static string Money(decimal value) => value.ToString("N2") + " ₽";

    public static string Date(DateTime value) => value.ToLocalTime().ToString("dd.MM.yyyy");

    public static string ErrorText(Exception ex) => ex switch
    {
        AggregateException { InnerExceptions.Count: 1 } agg => ErrorText(agg.InnerExceptions[0]),
        Npgsql.PostgresException pg => pg.SqlState switch
        {
            "23505" => "Такая запись уже существует (нарушена уникальность).\n" +
                       "Например, логин или телефон уже заняты.",
            "23503" => "Нельзя удалить запись: на неё ссылаются другие данные.",
            "23514" => "Значение не прошло проверку ограничений.\n" + pg.ConstraintName,
            "23502" => "Не заполнено обязательное поле.",
            "40001" => "Данные были изменены другим пользователем. Обновите список и повторите.",
            "42P01" => "База не инициализирована: отсутствуют таблицы.\n" +
                       "Запустите приложение из комплекта заново, чтобы создать базу.",
            "28P01" => "Неверный пароль пользователя базы данных.\n" +
                       "Проверьте строку подключения.",
            _ => pg.MessageText
        },
        Npgsql.NpgsqlException => "Нет связи с базой данных.\n" +
                                  "Проверьте, что база запущена (окно «Мебельный цех» в панели задач).",
        XamlParseException => "Ошибка интерфейса: " + ex.Message,
        _ => ex.Message
    };
}

public static class OrderStatuses
{
    public static readonly (string Code, string Name)[] All =
    {
        ("new", "Новый"),
        ("approved", "Согласован"),
        ("in_production", "В производстве"),
        ("ready", "Готов к выдаче"),
        ("completed", "Завершён"),
        ("cancelled", "Отменён")
    };

    public static string Name(string? code)
    {
        foreach (var s in All)
            if (s.Code == code) return s.Name;
        return code ?? "";
    }

    /// <summary>
    /// Допустимые переходы: new → approved → in_production → ready → completed.
    /// Отмена возможна из любого статуса, кроме «Завершён».
    /// </summary>
    public static bool CanMove(string from, string to)
    {
        if (from == to) return true;
        if (from == "completed") return false;
        if (to == "cancelled") return true;

        string[] chain = { "new", "approved", "in_production", "ready", "completed" };
        var fromIndex = Array.IndexOf(chain, from);
        var toIndex = Array.IndexOf(chain, to);
        if (fromIndex < 0 || toIndex < 0) return false;

        // Только вперёд по цепочке: этапы можно пропускать, но не возвращаться назад.
        return toIndex > fromIndex;
    }
}