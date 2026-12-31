// Battery Guard - Copyright (C) 2026 Dion Fabian. Free software under the GNU General Public License v3.0; see LICENSE.
// The installer's system work, through Windows' own APIs: the service (Service Control Manager)
// and the data folder's permissions.
using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;

namespace BatteryGuard
{
    static class ServiceSetup
    {
        const uint ScManagerAllAccess = 0xF003F, ServiceAllAccess = 0xF01FF, DeleteAccess = 0x10000;
        const uint OwnProcess = 0x10, AutoStart = 2, ErrorNormal = 1;
        const uint ConfigDescription = 1, ConfigFailureActions = 2, ConfigFailureActionsFlag = 4;
        const int ServiceExists = 1073, ServiceMarkedForDelete = 1072;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct ServiceDescription { public string Text; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct FailureActions { public int ResetSeconds; public string RebootMessage; public string Command; public int Count; public IntPtr Actions; }

        [StructLayout(LayoutKind.Sequential)]
        struct ScAction { public int Type; public int DelayMs; }

        [StructLayout(LayoutKind.Sequential)]
        struct FailureActionsFlag { public int OnNonCrashFailures; }

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern IntPtr OpenSCManager(string machine, string database, uint access);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern IntPtr CreateService(IntPtr scm, string name, string displayName, uint access, uint type, uint start, uint errorControl,
            string path, string group, IntPtr tag, string dependencies, string account, string password);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern IntPtr OpenService(IntPtr scm, string name, uint access);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool ChangeServiceConfig(IntPtr service, uint type, uint start, uint errorControl, string path, string group, IntPtr tag,
            string dependencies, string account, string password, string displayName);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool ChangeServiceConfig2(IntPtr service, uint level, ref ServiceDescription info);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool ChangeServiceConfig2(IntPtr service, uint level, ref FailureActions info);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool ChangeServiceConfig2(IntPtr service, uint level, ref FailureActionsFlag info);

        [DllImport("advapi32.dll", SetLastError = true)]
        static extern bool DeleteService(IntPtr service);

        [DllImport("advapi32.dll", SetLastError = true)]
        static extern bool CloseServiceHandle(IntPtr handle);

        static Exception Failed(string what)
        {
            return new Exception(what + ": " + new Win32Exception(Marshal.GetLastWin32Error()).Message);
        }

        // An automatic-start service running as LocalSystem (made, or brought up to date), with its
        // description, and restarts after 2, 5 and 10 seconds if it ever stops unexpectedly.
        public static void CreateOrUpdate(string name, string displayName, string command, string description)
        {
            IntPtr scm = OpenSCManager(null, null, ScManagerAllAccess);
            if (scm == IntPtr.Zero) throw Failed("Windows refused access to its services");
            try
            {
                IntPtr service = CreateService(scm, name, displayName, ServiceAllAccess, OwnProcess, AutoStart, ErrorNormal,
                    command, null, IntPtr.Zero, null, null /* LocalSystem */, null);
                if (service == IntPtr.Zero)
                {
                    if (Marshal.GetLastWin32Error() != ServiceExists) throw Failed("Windows refused the background service");
                    service = OpenService(scm, name, ServiceAllAccess);
                    if (service == IntPtr.Zero) throw Failed("Windows refused the background service");
                    if (!ChangeServiceConfig(service, OwnProcess, AutoStart, ErrorNormal, command, null, IntPtr.Zero, null, "LocalSystem", "", displayName))
                    {
                        CloseServiceHandle(service);
                        throw Failed("Windows refused to update the background service");
                    }
                }
                try
                {
                    var text = new ServiceDescription { Text = description };
                    ChangeServiceConfig2(service, ConfigDescription, ref text);

                    var steps = new[] { new ScAction { Type = 1, DelayMs = 2000 }, new ScAction { Type = 1, DelayMs = 5000 }, new ScAction { Type = 1, DelayMs = 10000 } };
                    int size = Marshal.SizeOf(typeof(ScAction));
                    IntPtr buffer = Marshal.AllocHGlobal(size * steps.Length);
                    try
                    {
                        for (int i = 0; i < steps.Length; i++) Marshal.StructureToPtr(steps[i], new IntPtr(buffer.ToInt64() + i * size), false);
                        var actions = new FailureActions { ResetSeconds = 86400, Count = steps.Length, Actions = buffer };
                        if (!ChangeServiceConfig2(service, ConfigFailureActions, ref actions)) throw Failed("Windows refused the service's restart settings");
                    }
                    finally { Marshal.FreeHGlobal(buffer); }

                    var flag = new FailureActionsFlag { OnNonCrashFailures = 1 };
                    ChangeServiceConfig2(service, ConfigFailureActionsFlag, ref flag);
                }
                finally { CloseServiceHandle(service); }
            }
            finally { CloseServiceHandle(scm); }
        }

        // Null when done (or already marked for removal), else what went wrong.
        public static string Delete(string name)
        {
            IntPtr scm = OpenSCManager(null, null, ScManagerAllAccess);
            if (scm == IntPtr.Zero) return new Win32Exception(Marshal.GetLastWin32Error()).Message;
            try
            {
                IntPtr service = OpenService(scm, name, DeleteAccess);
                if (service == IntPtr.Zero) return new Win32Exception(Marshal.GetLastWin32Error()).Message;
                try
                {
                    if (DeleteService(service)) return null;
                    int error = Marshal.GetLastWin32Error();
                    return error == ServiceMarkedForDelete ? null : new Win32Exception(error).Message;
                }
                finally { CloseServiceHandle(service); }
            }
            finally { CloseServiceHandle(scm); }
        }
    }

    // The data folder belongs to administrators: SYSTEM and Administrators may change it, users
    // may only read it (the inbox gets its own rule afterwards). Links inside are never followed.
    static class DataSecurity
    {
        static readonly SecurityIdentifier System = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
        static readonly SecurityIdentifier Admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
        static readonly SecurityIdentifier Users = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);

        public static bool OwnedByAdmins(string path)
        {
            var owner = Directory.GetAccessControl(path, AccessControlSections.Owner).GetOwner(typeof(SecurityIdentifier)) as SecurityIdentifier;
            return owner != null && (owner == Admins || owner == System);
        }

        // The folder gets exactly these rules (nothing inherited from ProgramData); everything in
        // it goes back to inheriting from the folder, with explicit rules removed. setOwner is off
        // only for the tests (taking ownership needs administrator rights).
        public static void Lock(string dir, bool setOwner)
        {
            // Start from the folder's own rules and clear them (a blank security object can be
            // written as "everyone may do anything"), then set exactly these three.
            DirectorySecurity top = Directory.GetAccessControl(dir);
            foreach (FileSystemAccessRule r in top.GetAccessRules(true, false, typeof(SecurityIdentifier))) top.RemoveAccessRuleSpecific(r);
            top.SetAccessRuleProtection(true, false);
            const InheritanceFlags all = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
            top.AddAccessRule(new FileSystemAccessRule(System, FileSystemRights.FullControl, all, PropagationFlags.None, AccessControlType.Allow));
            top.AddAccessRule(new FileSystemAccessRule(Admins, FileSystemRights.FullControl, all, PropagationFlags.None, AccessControlType.Allow));
            top.AddAccessRule(new FileSystemAccessRule(Users, FileSystemRights.ReadAndExecute, all, PropagationFlags.None, AccessControlType.Allow));
            if (setOwner) top.SetOwner(Admins);
            Directory.SetAccessControl(dir, top);
            ResetInside(dir, setOwner);
        }

        static void ResetInside(string dir, bool setOwner)
        {
            foreach (string path in Directory.GetFileSystemEntries(dir))
            {
                FileAttributes a;
                try { a = File.GetAttributes(path); }
                catch { continue; }
                if ((a & FileAttributes.ReparsePoint) != 0) continue; // a link: leave it, never follow it
                try
                {
                    // Like "icacls /reset": explicit rules removed, inheriting from the folder again.
                    if ((a & FileAttributes.Directory) != 0)
                    {
                        DirectorySecurity s = Directory.GetAccessControl(path);
                        foreach (FileSystemAccessRule r in s.GetAccessRules(true, false, typeof(SecurityIdentifier))) s.RemoveAccessRuleSpecific(r);
                        s.SetAccessRuleProtection(false, false);
                        if (setOwner) s.SetOwner(Admins);
                        Directory.SetAccessControl(path, s);
                        ResetInside(path, setOwner);
                    }
                    else
                    {
                        FileSecurity s = File.GetAccessControl(path);
                        foreach (FileSystemAccessRule r in s.GetAccessRules(true, false, typeof(SecurityIdentifier))) s.RemoveAccessRuleSpecific(r);
                        s.SetAccessRuleProtection(false, false);
                        if (setOwner) s.SetOwner(Admins);
                        File.SetAccessControl(path, s);
                    }
                }
                catch { } // in use or vanished: the next install fixes it
            }
        }
    }
}
