using MebelCeh.Models;

namespace MebelCeh.Services;

public static class Session
{
    public static User? CurrentUser { get; set; }

    public static string RoleCode => CurrentUser?.Role ?? "";

    public static bool IsAdmin => RoleCode == "admin";
    public static bool IsManager => RoleCode is "admin" or "manager";
    public static bool IsMaster => RoleCode == "master";

    public static string DisplayName => CurrentUser?.FullName ?? "Гость";
    public static string RoleName => CurrentUser?.RoleName ?? "";
}
