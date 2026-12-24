using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;

namespace BusyBees;

/// <summary>Asks Windows which processes exist right now.</summary>
static class LiveProcesses
{
    /// <summary>Fails when Windows doesn't answer, because an empty list would look like "nobody is running".</summary>
    public static ProcessTable Look()
    {
        var snapshot = CreateToolhelp32Snapshot(SnapProcess, 0);
        if (snapshot == new IntPtr(-1)) throw new Win32Exception();
        try
        {
            var entries = new Dictionary<int, ProcessTable.Entry>();
            var process = new ProcessEntry { Size = Marshal.SizeOf(typeof(ProcessEntry)) };
            if (!Process32First(snapshot, ref process)) throw new Win32Exception();
            do entries[process.Id] = new ProcessTable.Entry(process.Parent, Path.GetFileNameWithoutExtension(process.File).ToLowerInvariant());
            while (Process32Next(snapshot, ref process));

            var starts = new Dictionary<int, DateTime?>();
            return new ProcessTable(entries, pid => starts.TryGetValue(pid, out var known) ? known : (starts[pid] = Start(pid)), CommandLine);
        }
        finally { CloseHandle(snapshot); }
    }

    private static DateTime? Start(int pid)
    {
        var process = OpenProcess(QueryLimited, false, pid);
        if (process == IntPtr.Zero) return null;
        try { return GetProcessTimes(process, out var start, out _, out _, out _) && start > 0 ? DateTime.FromFileTimeUtc(start) : null; }
        finally { CloseHandle(process); }
    }

    private static string? CommandLine(int pid)
    {
        var process = OpenProcess(QueryLimited, false, pid);
        if (process == IntPtr.Zero) return null;
        const int size = 128 * 1024; // the text itself can't be longer than 64 KB
        var answer = Marshal.AllocHGlobal(size);
        try
        {
            // The answer is a text's length in bytes, then a pointer to the text, which lies behind it.
            if (NtQueryInformationProcess(process, CommandLineInformation, answer, size, out _) != 0) return null;
            var length = (ushort)Marshal.ReadInt16(answer) / 2;
            var text = Marshal.ReadIntPtr(answer, IntPtr.Size);
            return text == IntPtr.Zero ? null : Marshal.PtrToStringUni(text, length);
        }
        finally
        {
            Marshal.FreeHGlobal(answer);
            CloseHandle(process);
        }
    }

    private const int SnapProcess = 2, QueryLimited = 0x1000, CommandLineInformation = 60;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ProcessEntry
    {
        public int Size;
        public int Usage;
        public int Id;
        public IntPtr Heap;
        public int Module;
        public int Threads;
        public int Parent;
        public int Priority;
        public int Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string File;
    }

    [DllImport("kernel32.dll", SetLastError = true)] private static extern IntPtr CreateToolhelp32Snapshot(int what, int pid);
    [DllImport("kernel32.dll", EntryPoint = "Process32FirstW", SetLastError = true)] private static extern bool Process32First(IntPtr snapshot, ref ProcessEntry entry);
    [DllImport("kernel32.dll", EntryPoint = "Process32NextW")] private static extern bool Process32Next(IntPtr snapshot, ref ProcessEntry entry);
    [DllImport("kernel32.dll")] private static extern IntPtr OpenProcess(int access, bool inherit, int pid);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll")] private static extern bool GetProcessTimes(IntPtr process, out long start, out long exit, out long kernel, out long user);
    [DllImport("ntdll.dll")] private static extern int NtQueryInformationProcess(IntPtr process, int what, IntPtr answer, int size, out int needed);
}
