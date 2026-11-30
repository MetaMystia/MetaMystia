using System;
using System.Collections.Generic;
using System.Linq;

using GameData.Core.Collections;
using GameData.CoreLanguage.Collections;

using MetaMystia.ResourceEx.Mappers;
using MetaMystia.ResourceEx.Models;

namespace MetaMystia.ResourceEx.Registries;

/// <summary>
/// 任务节点领域注册器：持有任务节点配置，负责注册与语言注册。
/// </summary>
public static class MissionNodeRegistry
{
    private static readonly List<MissionNodeConfig> MissionNodeConfigs = new();

    internal static void Merge(ResourceConfig config, string packageName)
    {
        if (config?.missionNodes == null) return;

        foreach (var missionNodeConfig in config.missionNodes)
        {
            MissionNodeConfigs.Add(missionNodeConfig);
            Log.Debug($"[{packageName}] Loaded config for mission node {missionNodeConfig.title}");
        }
    }

    internal static void RegisterAllMissionNodeLanguages() => MissionNodeConfigs.ToList().ForEach(RegisterMissionNodeLanguage);
    private static void RegisterMissionNodeLanguage(MissionNodeConfig config)
    {
        var lang = config.ToMissionLanguage();
        DataBaseLanguage.Missions.TryAdd(config.label, lang);
    }


    internal static void RegisterAllMissionNodes() => MissionNodeConfigs.ToList().ForEach(RegisterMissionNode);
    private static void RegisterMissionNode(MissionNodeConfig config)
    {
        Log.Debug($"Registering MissionNode {config.title}({config.debugLabel})");
        var missionNode = config.ToMissionNode();
        // 事件和任务共用 allNodes，同名时后注册的不生效。
        if (DataBaseScheduler.allNodes.TryAdd(missionNode.label, missionNode))
            Log.Info($"Registered MissionNode {config.title}({config.label})");
        else
            Log.Error($"MissionNode {config.title}({config.label}) not registered: label already used by another event or mission");
    }
    internal static void RegisterAllMissionNodesMapping() => MissionNodeConfigs.ToList().ForEach(RegisterMissionNodeMapping);
    private static void RegisterMissionNodeMapping(MissionNodeConfig config)
    {
        try
        {
            DataBaseScheduler.AllNodesMapping[config.label] = "ResourceEx";
        }
        catch (Exception ex)
        {
            Log.Error($"Failed to register MissionNode mapping for {config.label}: {ex}");
        }
    }

    public static List<string> GetAllMissionNodeLabels() => MissionNodeConfigs.Select(config => config.label).ToList();
}
