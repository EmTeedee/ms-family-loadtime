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

    [StructLayout(LayoutKind.Sequential)]
    struct USER_INFO_24
    {
        public int InternetIdentity;
        public uint Flags;
        public IntPtr ProviderName;
        public IntPtr PrincipalName; // the account e-mail
        public IntPtr Sid;
    }

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    static extern int NetUserGetInfo(string? server, string user, int level, out IntPtr buffer);

    [DllImport("netapi32.dll")]
    static extern int NetApiBufferFree(IntPtr buffer);

    // The Microsoft account a local Windows user signs in with, or null.
    static string? LinkedAccount(string name)
    {
        var parts = name.Split('\\');
        if (parts.Length != 2 || !parts[0].Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase))
            return null;
        if (NetUserGetInfo(null, parts[1], 24, out var buffer) != 0)
            return null;
        try
        {
            var info = Marshal.PtrToStructure<USER_INFO_24>(buffer);
            return info.InternetIdentity != 0 ? Marshal.PtrToStringUni(info.PrincipalName) : null;
        }
        finally { NetApiBufferFree(buffer); }
    }

    // Who owns the game process, and which Microsoft account is that?
    // Asked from Windows, or read from HKLM, which a standard user cannot edit.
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
            return (id.Name, LinkedAccount(id.Name) ?? key?.GetValue("UserName") as string);
        }
    }
}
