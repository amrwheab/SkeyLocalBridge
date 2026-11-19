using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;

namespace SaaSLocalBridge.Helpers;

/// <summary>
/// Windows services run as LocalSystem in Session 0. User printers and GDI/Stimulsoft
/// print APIs need the interactive user's token and an STA thread.
/// </summary>
internal static class WindowsPrintSession
{
    private const uint TokenAllAccess = 0xF01FF;
    private const int SecurityImpersonation = 2;
    private const int TokenImpersonation = 2;
    private const uint InvalidSessionId = 0xFFFFFFFF;

    public static T Run<T>(Func<T> action)
    {
        T? result = default;
        Exception? error = null;

        var thread = new Thread(() =>
        {
            try
            {
                result = RunImpersonatedIfService(action);
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Name = "POS-Print";
        thread.Start();
        thread.Join();

        if (error is not null)
            throw error;

        return result!;
    }

    private static T RunImpersonatedIfService<T>(Func<T> action)
    {
        if (!OperatingSystem.IsWindows())
            return action();

        using var current = WindowsIdentity.GetCurrent();
        if (!current.IsSystem)
            return action();

        if (!TryGetInteractiveUserToken(out var token))
            return action();

        using (token)
        {
            return WindowsIdentity.RunImpersonated(token, action);
        }
    }

    private static bool TryGetInteractiveUserToken(out SafeAccessTokenHandle handle)
    {
        handle = SafeAccessTokenHandle.InvalidHandle;

        var sessionId = WTSGetActiveConsoleSessionId();
        if (sessionId == 0 || sessionId == InvalidSessionId)
            return false;

        if (!WTSQueryUserToken(sessionId, out var userToken) || userToken == IntPtr.Zero)
            return false;

        try
        {
            if (!DuplicateTokenEx(
                    userToken,
                    TokenAllAccess,
                    IntPtr.Zero,
                    SecurityImpersonation,
                    TokenImpersonation,
                    out var impersonationToken) ||
                impersonationToken == IntPtr.Zero)
            {
                return false;
            }

            handle = new SafeAccessTokenHandle(impersonationToken);
            return true;
        }
        finally
        {
            CloseHandle(userToken);
        }
    }

    [DllImport("kernel32.dll")]
    private static extern uint WTSGetActiveConsoleSessionId();

    [DllImport("wtsapi32.dll", SetLastError = true)]
    private static extern bool WTSQueryUserToken(uint sessionId, out IntPtr phToken);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool DuplicateTokenEx(
        IntPtr hExistingToken,
        uint dwDesiredAccess,
        IntPtr lpTokenAttributes,
        int impersonationLevel,
        int tokenType,
        out IntPtr phNewToken);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);
}
