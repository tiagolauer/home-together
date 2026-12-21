using System.Reflection;
using StardewModdingAPI;

namespace HomeTogether.DevHarness;

public sealed class HomeTogetherBridge
{
    private const string HomeTogetherId = "Alaska.HomeTogether";
    private const string RunCommand = "hometogether_run";
    private const string RunHandler = "OnRunCommand";
    private const string DayStartedHandler = "OnDayStarted";
    private const string ModInstanceProperty = "Mod";

    private readonly IModHelper helper;
    private readonly IMonitor monitor;

    public HomeTogetherBridge(IModHelper helper, IMonitor monitor)
    {
        this.helper = helper;
        this.monitor = monitor;
    }

    public bool TryRun(string[] args) => TryInvoke(RunHandler, RunCommand, args);

    public bool TryStartDay() => TryInvoke(DayStartedHandler, null, null);

    private bool TryInvoke(string handlerName, params object?[] arguments)
    {
        IModInfo? info = helper.ModRegistry.Get(HomeTogetherId);
        object? mod = info?.GetType().GetProperty(ModInstanceProperty)?.GetValue(info);
        MethodInfo? handler = mod?.GetType().GetMethod(handlerName, BindingFlags.Instance | BindingFlags.NonPublic);

        if (mod is null || handler is null)
        {
            monitor.Log($"Could not reach Home Together's {handlerName}.", LogLevel.Warn);
            return false;
        }

        handler.Invoke(mod, arguments);
        return true;
    }
}
