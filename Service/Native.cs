using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

static class Native
{
    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe, out uint pid);

    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool OpenProcessToken(IntPtr process, uint access, out SafeAccessTokenHandle token);

    // Who owns the game process, and which Microsoft account is that?
    // Read from HKLM, which a standard user cannot edit.
    public static (string User, string? Account) Identify(Process p)
    {
        const uint TOKEN_QUERY = 0x0008, TOKEN_DUPLICATE = 0x0002;
        if (!OpenProcessToken(p.Handle, TOKEN_QUERY | TOKEN_DUPLICATE, out var token))
            throw new System.ComponentModel.Win32Exception();
        using (token)
        using (var id = new WindowsIdentity(token.DangerousGetHandle()))
        {
            var sid = id.User!.Value;
            using var key = Registry.LocalMachine.OpenSubKey(
                $@"SOFTWARE\Microsoft\IdentityStore\Cache\{sid}\IdentityCache\{sid}");
            return (id.Name, key?.GetValue("UserName") as string);
        }
    }
}
