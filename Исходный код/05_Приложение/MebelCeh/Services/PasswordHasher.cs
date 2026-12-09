using Npgsql;

namespace MebelCeh.Services;

public static class PasswordHasher
{
    /// <summary>Проверка пароля средствами PostgreSQL (pgcrypto/bcrypt).</summary>
    public static bool Verify(string login, string password)
    {
        using var conn = new NpgsqlConnection(Data.DbSettings.ConnectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            "SELECT count(*) FROM users WHERE login = @l " +
            "AND password_hash = crypt(@p, password_hash)", conn);
        cmd.Parameters.AddWithValue("l", login.Trim());
        cmd.Parameters.AddWithValue("p", password);
        var count = Convert.ToInt64(cmd.ExecuteScalar());
        return count > 0;
    }

    /// <summary>Хеширование нового пароля (bcrypt, gen_salt('bf')).</summary>
    public static string Hash(string password)
    {
        using var conn = new NpgsqlConnection(Data.DbSettings.ConnectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("SELECT crypt(@p, gen_salt('bf'))", conn);
        cmd.Parameters.AddWithValue("p", password);
        return (string)cmd.ExecuteScalar()!;
    }
}
