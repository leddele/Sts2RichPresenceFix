using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;

namespace Sts2RichPresenceFix;

[ModInitializer(nameof(Initialize))]
public partial class MainFile : Node
{
    internal const string ModId = "Sts2RichPresenceFix";


    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } = new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    public static void Initialize()
    {
        
        Harmony harmony = new(ModId);
        harmony.PatchAll();
        
        Logger.Info(">>> [SteamRPFix] 详细状态修复补丁已成功挂载。");
    }
}