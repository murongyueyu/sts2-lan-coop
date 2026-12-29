using System.Collections;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Connection;
using Sts2LanCoop.Core;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Lobby;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Managers;
namespace Sts2LanCoop.Mod;

internal static class GameBuild
{
    private static readonly PropertyInfo? CounterProperty = AccessTools.Property(typeof(MegaCrit.Sts2.Core.Random.Rng), "Counter");
    private static readonly FieldInfo? CounterField = AccessTools.Field(typeof(MegaCrit.Sts2.Core.Random.Rng), "_counter");
    public static int RngCounter(MegaCrit.Sts2.Core.Random.Rng rng) => (int)(CounterProperty?.GetValue(rng) ?? CounterField?.GetValue(rng)
        ?? throw new MissingMemberException("Rng counter"));
    public static IEnumerable<MegaCrit.Sts2.Core.Models.CharacterModel> StartCharacters(object lobby) =>
        ((IEnumerable)AccessTools.Property(lobby.GetType(), "Players").GetValue(lobby)!).Cast<object>().Select(p =>
            (MegaCrit.Sts2.Core.Models.CharacterModel)(AccessTools.Field(p.GetType(), "character")?.GetValue(p) ?? AccessTools.Property(p.GetType(), "character").GetValue(p))!);
    public static string Version=>"v"+(MegaCrit.Sts2.Core.Debug.ReleaseInfoManager.Instance.ReleaseInfo?.Version??"unknown").TrimStart('v');
    public static bool Supported=>SupportedGameVersions.Contains(Version);

    // Dread mode (added in newer builds) is detected purely at runtime so this single DLL stays loadable on older versions.
    private static readonly GameMode? DreadModeValue = Enum.TryParse<GameMode>("Dread", false, out var parsed) ? parsed : null;
    private static readonly Type? DreadScreenType = AccessTools.TypeByName("MegaCrit.Sts2.Core.Nodes.Screens.Dread.NDreadScreen");
    private static readonly Type? DreadEpochType = AccessTools.TypeByName("MegaCrit.Sts2.Core.Timeline.Epochs.DreadEpoch");
    private static readonly MethodInfo? DreadInitHost = DreadScreenType?.GetMethod("InitializeMultiplayerAsHost", [typeof(INetGameService), typeof(int)]);
    private static readonly MethodInfo? DreadInitClient = DreadScreenType?.GetMethod("InitializeMultiplayerAsClient", [typeof(INetGameService), typeof(ClientLobbyJoinResponseMessage)]);
    private static readonly MethodInfo? DreadRemoteDisconnected = DreadScreenType?.GetMethod("RemotePlayerDisconnected", [typeof(StartRunLobbyPlayer)]);
    private static readonly MethodInfo? DreadStartNewMultiplayerRun = DreadScreenType?.GetMethod("StartNewMultiplayerRun", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    private static readonly MethodInfo? IsEpochRevealedGeneric = typeof(SaveManager).GetMethods(BindingFlags.Public | BindingFlags.Instance)
        .FirstOrDefault(m => m.Name == "IsEpochRevealed" && m.IsGenericMethodDefinition && m.GetParameters().Length == 0);
    private static readonly MethodInfo? GetSubmenuGeneric = typeof(NSubmenuStack).GetMethods(BindingFlags.Public | BindingFlags.Instance)
        .FirstOrDefault(m => m.Name == nameof(NSubmenuStack.GetSubmenuType) && m.IsGenericMethodDefinition && m.GetParameters().Length == 0);

    public static bool SupportsDread => DreadModeValue.HasValue && DreadScreenType != null && DreadEpochType != null &&
        DreadInitHost != null && DreadInitClient != null && IsEpochRevealedGeneric != null && GetSubmenuGeneric != null;
    public static MethodInfo? DreadRemoteDisconnectedMethod => DreadRemoteDisconnected;
    public static MethodInfo? DreadStartNewMultiplayerRunMethod => DreadStartNewMultiplayerRun;
    public static bool IsDread(GameMode mode) => DreadModeValue.HasValue && mode == DreadModeValue.Value;
    public static bool IsLanArchiveMode(GameMode mode) => mode == GameMode.Standard || IsDread(mode);
    public static bool IsDreadEntry(RunEntry entry) => string.Equals(entry.GameMode, "Dread", StringComparison.OrdinalIgnoreCase);
    public static string ModeDisplayName(string gameMode) => string.Equals(gameMode, "Dread", StringComparison.OrdinalIgnoreCase) ? "恐惧模式（Dread）" : "普通合作";
    public static bool IsDreadUnlocked()
    {
        if (!SupportsDread) return false;
        return (bool)IsEpochRevealedGeneric!.MakeGenericMethod(DreadEpochType!).Invoke(SaveManager.Instance, null)!;
    }
    public static string? GetDreadHostBlockReason()
    {
        if (!SupportsDread) return "当前游戏版本不支持恐惧模式（Dread）。";
        if (!IsDreadUnlocked()) return "尚未解锁恐惧模式（需先在时间线中揭示恐惧模式节点）。";
        return null;
    }
    public static NSubmenu OpenDreadHost(NSubmenuStack stack, INetGameService host, int maxPlayers)
    {
        if (!SupportsDread) throw new InvalidOperationException("当前游戏版本不支持恐惧模式（Dread）。");
        var screen = (NSubmenu)GetSubmenuGeneric!.MakeGenericMethod(DreadScreenType!).Invoke(stack, null)!;
        DreadInitHost!.Invoke(screen, [host, maxPlayers]);
        stack.Push(screen);
        return screen;
    }
    public static NSubmenu OpenDreadClient(NSubmenuStack stack, INetGameService client, ClientLobbyJoinResponseMessage message)
    {
        if (!SupportsDread) throw new InvalidOperationException("当前游戏版本不支持恐惧模式（Dread）。");
        var screen = (NSubmenu)GetSubmenuGeneric!.MakeGenericMethod(DreadScreenType!).Invoke(stack, null)!;
        DreadInitClient!.Invoke(screen, [client, message]);
        stack.Push(screen);
        return screen;
    }
    private static object Construct(Type type)
    {
        var empty=type.GetConstructor(Type.EmptyTypes);if(empty!=null)return empty.Invoke(null);
        var ctor=type.GetConstructors().Single(c=>c.GetParameters() is [{ParameterType.Name:"PeerVersionInfo"}]);
        var info=ctor.GetParameters()[0].ParameterType.GetMethod("LocalDefault",BindingFlags.Public|BindingFlags.Static)!.Invoke(null,null);
        return ctor.Invoke([info]);
    }
    public static NetHostGameService Host()=>(NetHostGameService)Construct(typeof(NetHostGameService));
    private static readonly MethodInfo? LegacyJoinBegin = typeof(JoinFlow).GetMethod(
        nameof(JoinFlow.Begin), [typeof(IClientConnectionInitializer), typeof(SceneTree)]);

    public static JoinFlow Join(IClientConnectionInitializer initializer)
    {
        var empty = typeof(JoinFlow).GetConstructor(Type.EmptyTypes);
        if (empty != null) return (JoinFlow)empty.Invoke(null);
        var client = Construct(typeof(NetClientGameService));
        return (JoinFlow)(LegacyJoinBegin != null
            ? Activator.CreateInstance(typeof(JoinFlow), client)!
            : Activator.CreateInstance(typeof(JoinFlow), client, initializer)!);
    }

    public static Task<JoinResult> BeginJoin(JoinFlow flow, IClientConnectionInitializer initializer, SceneTree tree)
    {
        var method = LegacyJoinBegin ?? typeof(JoinFlow).GetMethod(nameof(JoinFlow.Begin), [typeof(SceneTree)])
            ?? throw new MissingMethodException(nameof(JoinFlow), nameof(JoinFlow.Begin));
        return (Task<JoinResult>)method.Invoke(flow, LegacyJoinBegin != null ? [initializer, tree] : [tree])!;
    }
    public static INetClientGameService Service(JoinFlow flow)=>(INetClientGameService)typeof(JoinFlow).GetProperty("NetService")!.GetValue(flow)!;
    public static IEnumerable<Assembly> Assemblies(MegaCrit.Sts2.Core.Modding.Mod mod)
    {
        if(AccessTools.Field(mod.GetType(),"assemblies")?.GetValue(mod) is IEnumerable<Assembly> list)return list;
        return AccessTools.Field(mod.GetType(),"assembly")?.GetValue(mod) is Assembly assembly?[assembly]:[];
    }
    public static HashSet<ulong> Connected(object lobby)=>((IEnumerable<ulong>)
        (AccessTools.Property(lobby.GetType(),"ConnectedPlayerIds")??AccessTools.Property(lobby.GetType(),"PlayerIds")??throw new MissingMemberException("Lobby player IDs")).GetValue(lobby)!).ToHashSet();
    public static List<ulong> StartIds(object lobby)=>((IEnumerable)AccessTools.Property(lobby.GetType(),"Players").GetValue(lobby)!).Cast<object>()
        .Select(p=>(ulong)(AccessTools.Field(p.GetType(),"id")?.GetValue(p)??AccessTools.Property(p.GetType(),"id").GetValue(p))!).ToList();
    public static void AddReloadPlayers(LoadRunLobby lobby,IEnumerable<ulong> ids)
    {
        if(AccessTools.Property(lobby.GetType(),"ConnectedPlayerIds")?.GetValue(lobby) is HashSet<ulong> old)
        {foreach(var id in ids)old.Add(id);return;}
        var players=(IList)AccessTools.Property(lobby.GetType(),"Players").GetValue(lobby)!;
        var type=players.GetType().GetGenericArguments()[0];
        foreach(var id in ids)
        {
            var player=Activator.CreateInstance(type)!;
            type.GetField("id")!.SetValue(player,id);type.GetField("isModded")!.SetValue(player,true);type.GetField("isReady")!.SetValue(player,true);players.Add(player);
        }
    }
    public static string ProgressPath(int profile)=>(string)Optional(typeof(ProgressSaveManager),null,"GetProgressPathForProfile",profile)!;
    public static string ScopedPath(string relative)=>(string)Optional(typeof(SaveManager),SaveManager.Instance,"GetProfileScopedPath",relative)!;
    private static object? Optional(Type type,object? target,string name,object first)
    {
        var method=type.GetMethods().Single(m=>m.Name==name);
        return method.Invoke(target,method.GetParameters().Select((p,i)=>i==0?first:p.DefaultValue).ToArray());
    }
    public static ILoadRunLobbyListener ReloadListener(Action<string> disconnect)
    {
        var result=DispatchProxy.Create(typeof(ILoadRunLobbyListener),typeof(AdaptiveLoadListener));
        ((AdaptiveLoadListener)result).Disconnected=disconnect;return (ILoadRunLobbyListener)result;
    }
}

public class AdaptiveLoadListener:DispatchProxy
{
    internal Action<string>? Disconnected;
    protected override object? Invoke(MethodInfo? targetMethod,object?[]? args)=>targetMethod?.Name switch
    {
        "PlayerConnected" or "PlayerReadyChanged"=>null,
        "ShouldAllowRunToBegin"=>Task.FromResult(false),
        "RemotePlayerDisconnected"=>Notify("重载时有玩家退出。"),
        "LocalPlayerDisconnected"=>Notify("主机连接已断开。"),
        "BeginRun"=>throw new InvalidOperationException("快速SL由加载屏障启动。"),
        _=>throw new MissingMethodException("未知读档大厅回调："+targetMethod?.Name)
    };
    private object? Notify(string reason){Disconnected?.Invoke(reason);return null;}
}
