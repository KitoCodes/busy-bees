using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

namespace BusyBees;

/// <summary>One bee near the clock is enough. A second copy asks the first one to show itself, and closes.</summary>
sealed class OneCopy : IDisposable
{
    private const string Name = @"Local\KitoCodes.BusyBees.";
    private const int PathSize = 64 * 1024;
    private readonly Mutex mutex;
    private readonly EventWaitHandle knock;
    private readonly MemoryMappedFile path; // tells the second copy where the first one is

    private RegisteredWaitHandle? waiting;

    private OneCopy(Mutex mutex)
    {
        this.mutex = mutex;
        knock = new EventWaitHandle(false, EventResetMode.AutoReset, Name + "Show");
        path = MemoryMappedFile.CreateOrOpen(Name + "Path", PathSize);
        using var writer = new BinaryWriter(path.CreateViewStream());
        writer.Write(ThisApp);
    }

    private static string ThisApp => Assembly.GetExecutingAssembly().Location;

    /// <summary>null when another copy is open.</summary>
    public static OneCopy? Claim()
    {
        try
        {
            var mutex = new Mutex(true, Name + "Open", out var isFirst);
            if (isFirst) return new OneCopy(mutex);
            mutex.Dispose();
        }
        catch (UnauthorizedAccessException) { } // the first copy runs as administrator
        return null;
    }

    public void WhenAnotherOpens(Action show) =>
        waiting = ThreadPool.RegisterWaitForSingleObject(knock, (_, _) => show(), null, Timeout.Infinite, false);

    /// <summary>Shows the open copy. Returns its place when that isn't this same file.</summary>
    public static string? ShowTheOther()
    {
        try
        {
            using (var path = MemoryMappedFile.OpenExisting(Name + "Path", MemoryMappedFileRights.Read))
            using (var reader = new BinaryReader(path.CreateViewStream(0, 0, MemoryMappedFileAccess.Read)))
            {
                var other = reader.ReadString();
                if (!string.Equals(other, ThisApp, StringComparison.OrdinalIgnoreCase)) return other;
            }
            AllowSetForegroundWindow(-1);
            using var knock = EventWaitHandle.OpenExisting(Name + "Show");
            knock.Set();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or WaitHandleCannotBeOpenedException) { }
        return null;
    }

    public void Dispose()
    {
        waiting?.Unregister(null);
        path.Dispose();
        knock.Dispose();
        mutex.Dispose();
    }

    [DllImport("user32.dll")] private static extern bool AllowSetForegroundWindow(int pid);
}
