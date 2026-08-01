using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using System.IO;

namespace PromenadeSpeedrunMode;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "com.cmnemoi.furi.promenadespeedrunmode";
    public const string PluginName = "Promenade Speedrun and Practice Mode";
    public const string PluginVersion = "1.1.0";

    internal static ManualLogSource Log { get; private set; } = null!;
    internal static RecordCompletedRun RecordRun { get; private set; } = null!;
    internal static FindPersonalBest FindBest { get; private set; } = null!;

    private void Awake()
    {
        Log = Logger;
        TextPromenadeRecordStore store = new TextPromenadeRecordStore(
            Path.Combine(Paths.ConfigPath, "PromenadeSpeedrunMode.records.txt"),
            message => Log.LogWarning(message),
            message => Log.LogError(message));
        RecordRun = new RecordCompletedRun(store);
        FindBest = new FindPersonalBest(store);

        new Harmony(PluginGuid).PatchAll();
        Log.LogInfo($"{PluginName} {PluginVersion} loaded.");
    }
}
