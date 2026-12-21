using StardewModdingAPI;

namespace HomeTogether.DevHarness;

public sealed class CommandFile
{
    private const string FileName = "commands.txt";
    private const string HomeTogetherCommand = "hometogether_run";

    private readonly string path;
    private readonly IMonitor monitor;
    private readonly HomeTogetherBridge bridge;
    private readonly IReadOnlyDictionary<string, Action<string, string[]>> handlers;

    public CommandFile(IModHelper helper, IMonitor monitor, HomeTogetherBridge bridge, IReadOnlyDictionary<string, Action<string, string[]>> handlers)
    {
        this.monitor = monitor;
        this.bridge = bridge;
        this.handlers = handlers;
        path = Path.Combine(helper.DirectoryPath, FileName);
    }

    public void Poll()
    {
        if (!File.Exists(path))
            return;

        string[] lines = File.ReadAllLines(path);
        File.Delete(path);

        foreach (string line in lines.Select(line => line.Trim()).Where(line => line.Length > 0))
        {
            string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            monitor.Log($"> {line}", LogLevel.Info);
            Dispatch(parts[0], parts.Skip(1).ToArray());
        }
    }

    private void Dispatch(string command, string[] args)
    {
        if (handlers.TryGetValue(command, out Action<string, string[]>? handler))
        {
            handler(command, args);
            return;
        }

        if (command == HomeTogetherCommand)
        {
            bridge.TryRun(args);
            return;
        }

        monitor.Log($"Unknown command '{command}'.", LogLevel.Warn);
    }
}
