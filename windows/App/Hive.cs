using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace BusyBees;

/// <summary>Looks at the running agents every few seconds and shares what the panel should show.</summary>
sealed class Hive
{
    public PanelState Panel { get; private set; } = new();
    public Settings Settings { get; }
    /// <summary>Something to tell you for a few seconds, such as why a chat didn't open.</summary>
    public string? Notice { get; private set; }
    public event Action? Changed;

    private readonly string settingsFile;
    private readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly DispatcherTimer noticeTimer = new() { Interval = TimeSpan.FromSeconds(8) };
    private readonly AgentReader reader = NewReader();
    private readonly ClearedRows cleared = new();
    private List<Agent> agents = new();
    private bool isLooking, lookAgain;

    public Hive(string settingsFile)
    {
        this.settingsFile = settingsFile;
        Settings = Settings.Load(settingsFile);
        timer.Tick += (_, _) => Refresh();
        noticeTimer.Tick += (_, _) => Tell(null);
    }

    public static AgentReader NewReader()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return new AgentReader(Path.Combine(home, ".claude"), home);
    }

    public void Start()
    {
        Refresh();
        timer.Start();
    }

    /// <summary>Looks away from the screen's own thread, so a slow disk can't freeze the window.</summary>
    public void Refresh()
    {
        if (isLooking) { lookAgain = true; return; }
        isLooking = true;
        reader.Detailed = Settings.Detailed;
        Task.Run(() =>
        {
            List<Agent>? found = null;
            // Whatever went wrong, saying "I can't see your agents" is true, and the next look may work.
            try { found = reader.Read(LiveProcesses.Look()); } catch (Exception) { }
            dispatcher.BeginInvoke(new Action(() => Arrived(found)));
        });
    }

    private void Arrived(List<Agent>? found)
    {
        isLooking = false;
        agents = found ?? new List<Agent>();
        Work(found == null ? new PanelState(problem: true) : null);
        if (!lookAgain) return;
        lookAgain = false;
        Refresh();
    }

    private void Work(PanelState? next = null)
    {
        next ??= new PanelState(agents, DateTime.UtcNow, Settings.KeepResting, cleared.Update(agents));
        if (next.Equals(Panel)) return; // no change, no redraw
        Panel = next;
        Changed?.Invoke();
    }

    /// <summary>Changes a setting, keeps it, and shows the result.</summary>
    public void Change(Action<Settings> change)
    {
        change(Settings);
        var isSaved = Settings.Save(settingsFile);
        if (!Panel.Problem) Work();
        Changed?.Invoke();
        Refresh();
        if (!isSaved) Tell("I couldn't save your settings.");
    }

    public void Clear(int id)
    {
        if (agents.FirstOrDefault(agent => agent.Id == id) is not { } agent) return;
        cleared.Clear(agent);
        Work();
    }

    public void Open(int id)
    {
        if (agents.FirstOrDefault(agent => agent.Id == id) is not { } agent) return;
        Tell(null);
        if (agent.ChatLink != null)
        {
            if (!ChatLink.Open(agent.ChatLink)) Tell("Windows can't open this chat for me. Open the Claude app yourself.");
            return;
        }
        var isOpen = false;
        try { isOpen = AgentWindow.BringForward(id, LiveProcesses.Look()); } catch (System.ComponentModel.Win32Exception) { }
        if (!isOpen) Tell("I can't find this agent's window. Go to it yourself.");
    }

    private void Tell(string? notice)
    {
        noticeTimer.Stop();
        if (notice != null) noticeTimer.Start();
        if (notice == Notice) return;
        Notice = notice;
        Changed?.Invoke();
    }
}
