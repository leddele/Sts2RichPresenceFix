using HarmonyLib;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Combat; 
using Steamworks; 
using Godot;
using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace Sts2RichPresenceFix;

[HarmonyPatch]
public static class SteamPatch
{
    // 原版更新方法
    [HarmonyPatch(typeof(RunManager), "UpdateRichPresence")]
    [HarmonyPostfix]
    public static void PostfixRP(RunManager __instance) => ForceUpdate(__instance);

    // 位置变动后（进入房间、选择路线）
    [HarmonyPatch(typeof(RunManager), "AfterLocationChanged")]
    [HarmonyPostfix]
    public static void PostfixLocation() => ForceUpdate(RunManager.Instance);

    // 战斗正式开始时
    [HarmonyPatch(typeof(CombatManager), "SetUpCombat")]
    [HarmonyPostfix]
    public static void PostfixCombat() => ForceUpdate(RunManager.Instance);

  
    public static void ForceUpdate(RunManager rm)
    {
        try 
        {
            if (rm == null || rm.State == null) return;
            var state = rm.State;
            var me = LocalContext.GetMe(state);
            if (me == null || me.Creature == null) return;

            // 使用原版角色 ID 绕过 Steam 锁定
            string charId = me.Character.Id.Entry;
            bool isVanilla = charId == "IRONCLAD" || charId == "SILENT" || charId == "DEFECT" || 
                             charId == "WATCHER" || charId == "NECROBINDER" || charId == "REGENT";
            
            SteamFriends.SetRichPresence("Character", isVanilla ? charId : "DEFECT");
            SteamFriends.SetRichPresence("Act", state.Act.Id.Entry);

            
            string charName = StripBBCode(me.Character.Title.GetFormattedText());
            string hpInfo = $"HP:{(int)me.Creature.CurrentHp}/{(int)me.Creature.MaxHp}";
            
            // 如果 ActFloor 为 0 且在地图上有坐标，则使用坐标深度
            int fNum = state.ActFloor;
            if (fNum == 0 && state.CurrentMapCoord.HasValue) fNum = state.CurrentMapCoord.Value.row;
            string floor = $"L{fNum}";
            
            string asc = state.AscensionLevel.ToString();

            // 判定具体活动
            string activity = "探索中";
            if (state.CurrentMapPoint != null)
            {
                activity = state.CurrentMapPoint.PointType switch
                {
                    MapPointType.Monster => "战斗:小怪",
                    MapPointType.Elite => "战斗:精英",
                    MapPointType.Boss => "决战:BOSS",
                    MapPointType.RestSite => "正在:休息",
                    MapPointType.Shop => "正在:购物",
                    MapPointType.Treasure => "开宝箱",
                    MapPointType.Unknown => "事件",
                    _ => "探索中"
                };

                // 直接获取遭遇战名字
                if (state.CurrentRoom is CombatRoom combatRoom && combatRoom.Encounter != null)
                {
                    
                    string encTitle = StripBBCode(combatRoom.Encounter.Title.GetFormattedText());
                    if (!string.IsNullOrEmpty(encTitle))
                    {
                        activity = $"对战:{encTitle}";
                    }
                }
            }

            
            // 样式：[进阶] [L楼层|角色名|血量|活动详情]
            string smuggledData = $"{asc} [{floor}|{charName}|{hpInfo}|{activity}]";
            
     
            if (smuggledData.Length > 120) smuggledData = smuggledData.Substring(0, 117) + "...";

            // 推送给 Steam 客户端
            SteamFriends.SetRichPresence("Ascension", smuggledData);
            SteamFriends.SetRichPresence("steam_display", "#IN_RUN");
            
            // 同步设置状态栏（直接显示在好友列表）
            SteamFriends.SetRichPresence("status", $"{charName} - {activity} ({hpInfo})");

         
        }
        catch (Exception) { }
    }

    private static string StripBBCode(string input)
    {
        if (string.IsNullOrEmpty(input)) return "";
       
        return Regex.Replace(input, @"\[.*?\]", "");
    }
}