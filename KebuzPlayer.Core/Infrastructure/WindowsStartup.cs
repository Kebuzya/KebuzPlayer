using Microsoft.Win32;

namespace KebuzPlayer.Infrastructure;

public static class WindowsStartup
{
    private const string EntryName = "KebuzPlayer";
    private const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ApprovalPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    public static bool IsEnabled(string exePath) => IsEnabled(Registry.CurrentUser, exePath);

    public static void SetEnabled(string exePath, bool enabled) => SetEnabled(Registry.CurrentUser, exePath, enabled);

    internal static bool IsEnabled(RegistryKey root, string exePath)
    {
        using var run = root.OpenSubKey(RunPath);
        if (!TargetsExecutable(run, exePath)) return false;

        using var approvals = root.OpenSubKey(ApprovalPath);
        return !IsDisabledByWindows(approvals);
    }

    internal static void SetEnabled(RegistryKey root, string exePath, bool enabled)
    {
        if (!enabled)
        {
            using var run = root.OpenSubKey(RunPath, writable: true);
            if (run != null && TargetsExecutable(run, exePath))
                run.DeleteValue(EntryName, throwOnMissingValue: false);
            return;
        }

        var command = ExecutableCommand(exePath);
        if (command.Length > 260)
            throw new ArgumentException("Windows startup commands are limited to 260 characters.", nameof(exePath));

        using var approvals = root.OpenSubKey(ApprovalPath);
        using var writableApprovals = IsDisabledByWindows(approvals)
            ? root.OpenSubKey(ApprovalPath, writable: true)
            : null;
        using var registration = root.CreateSubKey(RunPath);
        registration.SetValue(EntryName, command, RegistryValueKind.String);
        writableApprovals?.DeleteValue(EntryName, throwOnMissingValue: false);
    }

    private static bool TargetsExecutable(RegistryKey? run, string exePath) =>
        string.Equals(run?.GetValue(EntryName) as string, ExecutableCommand(exePath), StringComparison.OrdinalIgnoreCase);

    private static string ExecutableCommand(string exePath) => $"\"{exePath}\"";

    private static bool IsDisabledByWindows(RegistryKey? approvals) =>
        approvals?.GetValue(EntryName) is byte[] { Length: 12 } value && (value[0] & 1) != 0;
}
