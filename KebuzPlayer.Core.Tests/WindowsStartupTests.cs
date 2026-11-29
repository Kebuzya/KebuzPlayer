using KebuzPlayer.Infrastructure;
using Microsoft.Win32;

namespace KebuzPlayer.Core.Tests;

public sealed class WindowsStartupTests : IDisposable
{
    private const string EntryName = "KebuzPlayer";
    private const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ApprovalPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    private const string ExePath = @"C:\Program Files\KebuzPlayer\KebuzPlayer.exe";
    private const string OtherExePath = @"D:\Portable\KebuzPlayer.exe";

    private readonly string _testPath = $@"Software\KebuzTests_{Guid.NewGuid():N}";
    private readonly RegistryKey _root;

    public WindowsStartupTests() => _root = Registry.CurrentUser.CreateSubKey(_testPath);

    [Fact]
    public void SetEnabled_WritesQuotedCommandAndRemovesOnlyTheMatchingExecutable()
    {
        Assert.False(WindowsStartup.IsEnabled(_root, ExePath));
        Assert.Null(_root.OpenSubKey(RunPath));

        WindowsStartup.SetEnabled(_root, ExePath, true);
        Assert.True(WindowsStartup.IsEnabled(_root, ExePath));
        Assert.False(WindowsStartup.IsEnabled(_root, OtherExePath));
        using var run = _root.OpenSubKey(RunPath);
        Assert.Equal($"\"{ExePath}\"", run?.GetValue(EntryName));

        WindowsStartup.SetEnabled(_root, OtherExePath, false);
        Assert.True(WindowsStartup.IsEnabled(_root, ExePath));
        WindowsStartup.SetEnabled(_root, ExePath.ToLowerInvariant(), false);
        Assert.False(WindowsStartup.IsEnabled(_root, ExePath));
        Assert.Null(run?.GetValue(EntryName));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(7)]
    public void IsEnabled_ReflectsWindowsDisableUntilExplicitlyEnabled(int disabledState)
    {
        WindowsStartup.SetEnabled(_root, ExePath, true);
        using var approvals = _root.CreateSubKey(ApprovalPath);
        byte[] disabled = new byte[12];
        disabled[0] = (byte)disabledState;
        approvals.SetValue(EntryName, disabled, RegistryValueKind.Binary);

        Assert.False(WindowsStartup.IsEnabled(_root, ExePath));
        Assert.Equal(disabled, Assert.IsType<byte[]>(approvals.GetValue(EntryName)));

        WindowsStartup.SetEnabled(_root, ExePath, true);
        Assert.True(WindowsStartup.IsEnabled(_root, ExePath));
        Assert.Null(approvals.GetValue(EntryName));
    }

    public void Dispose()
    {
        _root.Dispose();
        Registry.CurrentUser.DeleteSubKeyTree(_testPath, throwOnMissingSubKey: false);
    }
}
