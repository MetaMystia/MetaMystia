using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using UnityEngine.UI;

namespace MetaMystia.UI;

public enum Language
{
    ChineseSimplified,
    ChineseTraditional,
    English,
    Japanese,
    Korean,
}

public enum TextId
{
    PlayerListOnline,
    PlayerListLastPosition,
    PlayerListMainMenu,
    PlayerListDay,
    PlayerListPreparation,
    PlayerListWork,
    PlayerListResult,
    PlayerListLoading,
    PlayerListStaff,
    PlayerListUnknown,
    HotkeyOpenChat,
    HotkeyOpenCommand,
    HotkeyPlayerList,
    HotkeyToggleStatus,
    HotkeyLogBreak,
    HotkeyEmoteWheel,
    BusinessStartWaiting,
    NetworkVersionDetails,
    NetworkProtocolMismatch,
    NetworkServerFull,
    NetworkRoomFull,
    NetworkRoomCodeInvalid,
    NetworkRoomCreated,
    NetworkRoomJoined,
    NetworkPreparing,
    NetworkFlowInterrupted,
    NetworkJoinUnavailable,
    NetworkPlayerUnavailable,
    NetworkRoomEnded,
    NetworkLimit,
    NetworkDuplicateName,
    ServerChatName,
    NetworkKickedByServer,
    NetworkChatFiltered,
    NetworkInvalidChat,
    NetworkResources,
    NetworkTimeout,
    NetworkOverload,
    NetworkLost,
    NetworkFailure,
    NetworkVersionUnavailable,
    NetworkServerRetiring,
    NetworkUpdateNotice,
    NetworkLeaveRoomFirst,
    NetworkWorldFirst,
    NetworkRoomLine,
    NetworkRoomOpen,
    NetworkRoomClosed,
    NetworkConnecting,
    NetworkOffline,
    NetworkStatus,
    DayMapList,
    DayMapUnavailable,
    DayMapInvalid,
    DayMapNoReturn,
    DayMapRequested,
    DestinationBusiness,
    DestinationFinalTrial,
    DestinationFinalTrialAgain,
    DestinationBusinessReady,
    DestinationFinalTrialReady,
    DestinationFinalTrialAgainReady,
    DestinationJoiningBlocked,
    DestinationBusinessConfirmed,
    DestinationFinalTrialConfirmed,
    DestinationFinalTrialAgainConfirmed,
    // 资源包礼物邮箱
    GiftMailboxTitle,
    GiftMailboxInvalidGift,

    // Multiplayer Connection & Commands
    ConnectCommand,
    ConnectCommandConnected,
    ConnectCommandFail,

    // Multiplayer Usage & Help
    MpUsageHelp,
    MpUsageRoot,
    MpSubcommandHelp,
    MpUsageSetId,

    // Multiplayer Status & Responses
    MpAlreadyStarted,
    MpStartedAsHost,
    MpSwitchingToHost,
    MpStopped,
    MpRestarted,
    MpPlayerIdSet,
    MpPlayerIdInvalid,
    PeerPlayerIdChanged,
    MpNoActiveConnection,
    MpConnecting,
    MpDisconnected,
    MpUnknownSubcommand,
    MpStatusOnlinePlayers,

    // Network Error Messages
    ModVersionMismatch,
    GameVersionMismatch,
    GameResourcesNotLoaded,
    MpMainSceneRequired,
    SceneMismatchDisconnected,

    // Connection Status Notifications
    MultiplayerConnected,
    MultiplayerDisconnected,
    MpConnected,
    PeerJoined,
    PeerLeft,
    PeerConnected,
    PeerDisconnected,
    NetworkRoomLeft,
    ChallengeWarning,

    // Peer Disconnect & Continue
    PeerDisconnectedAllReady,
    PeerDisconnectedWaiting,
    MpContinueHostOnly,
    MpKickHostOnly,
    MpKickNoTarget,
    MpKickSelf,
    MpKickNotFound,
    MpKickSuccess,
    MpContinueUsage,
    MpContinueSuccess,
    MpContinueFailed,
    PrepWorkReconnectBlocked,

    // Business/Shop Related
    TodayBusinessHours,
    PeerAlreadyInScene,
    SelectedIzakaya,
    SelectedIzakayaMismatch,
    WaitingForHostConfirm,
    PeerSelectedIzakaya,
    MystiaReadyForWork,
    ReadyForWork,
    YuyukoTimedNegativeSpellDisabled,
    YuyukoPhase3PatientExtended,
    AllReadyTransition,
    PeerClosedIzakaya,

    // Chat System
    ChatMessagePeer,
    ChatMessageSelf,

    // Version & Update Info
    ModVersionUnavailable,
    ModVersionLatest,
    ModVersionOutdated,

    // Resource Management
    SignatureVerificationDisabled,
    ResourcePackageValidationFailed,
    ResourcePackageDependencyMissing,
    ResourcePackageDependencyMissingReason,
    ResourcePackageLoaded,
    IgnoreDlcDependencyCheckWarning,
    DlcMissingDependencyNotice,

    // DLC Availability Checks
    DLCPeerRecipeNotAvailable,
    DLCPeerBeverageNotAvailable,
    DLCPeerFoodNotAvailable,
    DLCPeerIngredientNotAvailable,
    DLCPeerCookerNotAvailable,

    // System Messages
    ModPatchFailure,

    // Console UI & Formatting
    PeerMessagePrefix,
    ConsoleNewMessages,
    CommandPrompt,

    // Console Command Help & Usage
    AvailableCommands,
    GetUsage,
    AvailableFields,
    CallUsage,
    AvailableMethods,
    MoveCharacterUsage,
    SceneMoveUsage,

    // Console Status & Queries
    NotInDayScene,
    MapInfoDisplay,
    CurrentMapLabel,
    MystiaPosition,
    UnknownField,

    // Map labels
    MapLabel_Unknown,
    MapLabel_Home,
    MapLabel_Basement,
    MapLabel_BeastForest,
    MapLabel_HumanVillage,
    MapLabel_HakureiShrine,
    MapLabel_ScarletMansion,
    MapLabel_BambooForest,
    MapLabel_PartyStage,
    MapLabel_Hakugyokurou,
    MapLabel_DLC1_MagicForest,
    MapLabel_DLC1_YoukaiMountain,
    MapLabel_DLC2_FormerHell,
    MapLabel_DLC2_EarthSpiritsPalace,
    MapLabel_DLC3_MyourenTemple,
    MapLabel_DLC3_DivineSpiritMausoleum,
    MapLabel_DLC3_HakureiFestival,
    MapLabel_DLC4_GardenOfTheSun,
    MapLabel_DLC4_ShiningNeedleCastle,
    MapLabel_DLC4_ScarletMansionBasement,
    MapLabel_DLC5_Makai,
    MapLabel_DLC5_LunarCapital,

    // Izakaya map levels
    MapLevel_Cart,
    MapLevel_Cabin,
    MapLevel_Izakaya,
    MapLevel_Unknown,
    PeerIzakayaNotSelected,

    // Console Error Messages
    UnknownCommand,
    UnknownMethod,

    // Console Results & Feedback
    MessageSent,

    // Skin Commands
    SkinUsage,
    SkinEnabled,
    SkinDisabled,
    SkinAlreadyDisabled,
    SkinSetMystia,
    SkinSetNpc,
    SkinInvalidType,
    SkinInvalidIndex,
    SkinNpcNotFound,
    SkinListHeader,
    SkinListItem,
    SkinListNpcHint,
    SkinStatus,
    SkinStatusDisabled,

    // Help & Command Descriptions (L10N)
    HelpHeader,
    CmdDescHelp,
    CmdDescClear,
    CmdDescClearHistory,
    CmdDescGet,
    CmdDescMp,
    CmdDescSkin,
    CmdDescDebug,
    CmdDescWhereami,

    // Subcommand help headers

    // Subcommand descriptions (short)
    MpDescStart,
    MpDescStop,
    MpDescRestart,
    MpDescStatus,
    MpDescId,
    MpDescConnect,
    MpDescDisconnect,
    MpDescKick,
    MpDescKickId,
    MpDescKickUid,
    MpDescContinue,
    SkinDescSet,
    SkinDescNet,
    SkinDescRot,
    SkinDescOff,
    SkinDescList,

    // Skin command runtime messages
    SkinMsgInvalidType,
    SkinMsgSetOk,
    SkinMsgResetOk,
    SkinMsgNetClearOk,
    SkinMsgInvalidName,
    SkinMsgNetRequesting,
    SkinMsgNetRefreshing,
    SkinMsgNetRefreshNoSkin,
    SkinMsgNetLoaded,
    SkinMsgNetFailed,
    SkinMsgRotOn,
    SkinMsgRotOff,
    SkinMsgRotClear,

    // Console startup & link
    ConsoleStarPrompt,
    ConsoleHelpHint,
    ConsoleTestServerWelcome,
    CmdDescLink,
    LinkDescMetaMystia,
    LinkDescIzakaya,

    // ResourceEx Console Messages & Commands
    ResourceExConsoleLoaded,
    ResourceExConsoleLoadedNoInfo,
    ResourceExConsoleRejected,
    CmdDescResourceEx,
    ResourceExDescList,
    ResourceExDescInfo,
    ResourceExListHeader,
    ResourceExListItem,
    ResourceExListEmpty,
    ResourceExInfoHeader,
    ResourceExInfoName,
    ResourceExInfoLabel,
    ResourceExInfoVersion,
    ResourceExInfoAuthors,
    ResourceExInfoDescription,
    ResourceExInfoLicense,
    ResourceExInfoIdRange,
    ResourceExInfoContents,
    ResourceExInfoNotFound,
    ResourceExRejectedHeader,
    ResourceExRejectedItem,

    // Version Mismatch
    GameVersionMismatchNotify,

    // Il2CppInterop Patch

    // Max Players / Reject
    RoomFull,
    RoomFullHostNotify,
    DuplicatePeerId,
    DuplicatePeerIdHostNotify,
    MpMaxPlayersCurrent,
    MpMaxPlayersSet,
    MpMaxPlayersHostOnly,
    MpMaxPlayersRange,
    MpDescMaxPlayers,
    MpStartDeprecated,
    MpStartedOnPort,
    MpPortRange,
    MpConnectInProgress,
    MpAlreadyConnected,

    // IPv6
    MpIpv6Enabled,
    MpIpv6Disabled,
    MpIpv6Restarted,
    MpIpv6RejectConnected,
    MpDescIpv6,

    // Cheat commands
    CmdDescCheat,
    CheatDescFever,
    CheatInvalidMode,
    CheatFeverApplied,
    CheatFeverPending,
    CheatFeverDisabled,
    CheatDescFlowRate,
    CheatFlowRateInvalid,
    CheatFlowRateApplied,
    CheatFlowRateActive,

    // Live streaming mode
    CmdDescLive,
    LiveUsage,
    LiveEmergencyFull,
    LiveInvalidMode,
    LiveModeOff,
    LiveModePartial,
    LiveModeFull,
    LivePartialReminder,

    // Emote
    CmdDescEmote,
    EmoteNoCharacter,
    EmoteUnavailable,
    EmoteNameFire,
    EmoteNameShake,
    EmoteNameJump,
    EmoteNameHenshin,
    EmoteNameSparkle,
    EmoteNameSmoke,
    EmoteNameExGood,
    EmoteNameGood,
    EmoteNameNormal,
    EmoteNameBad,
    EmoteNameExBad,
    EmoteNameHeart,
    EmoteNameHeartbreak,
    EmoteNameExclaim,

    ConnectionVersionMismatch,
    ConnectionHandshakeTimeout,
    ConnectionHandshakeFailed,

    // Console
    MpDescPlay,
    MpDescRooms,
    MpDescCreate,
    MpDescJoin,
    MpDescLeave,
    DebugDescKill,
    DebugDescClose,
    DebugClosed,
    DebugCloseNotInBusiness,
    ResourceExDescMap,
    DayMapDescList,
    DayMapDescGoto,
    DayMapDescBack,
    ArgDescCommand,
    ArgDescField,
    ArgDescPort,
    ArgDescPlayerName,
    ArgDescAddress,
    ArgDescPlayerCount,
    ArgDescRoomCode,
    ArgDescUid,
    ArgDescCharacterId,
    ArgDescSkinType,
    ArgDescSkinIndex,
    ArgDescNetSkin,
    ArgDescGuestId,
    ArgDescPackage,
    ArgDescMapId,
    ArgDescSpawnMarker,
    ArgDescLiveMode,
    ArgDescFlowRate,
    ConsoleInputPlaceholder,
    ConsoleKeyHints,
    ConsoleUsage,
    ConsoleUnknownCommand,
    ConsoleErrUnrecognized,
    ConsoleErrInvalidValue,
    ConsoleErrMissingArgument,
    ConsoleErrBadFormat,
    ConsoleErrExtraArgument,
    ConsoleErrMissingSubcommand,
    PlayerListTitle,
    NetworkSendQueueFull,
    NetworkReceiveQueueFull,
    NetworkServerQueueFull,
    NetworkPendingRequestsFull,
    NetworkQueueActivity,
    DestinationVersus,
    DestinationVersusReady,
    DestinationVersusConfirmed,
    VersusTeamRed,
    VersusTeamBlue,
    VersusTeamWatch,
    VersusTeamNone,
    VersusTempoSlow,
    VersusTempoNormal,
    VersusTempoFast,
    VersusInvited,
    VersusJoinTeam,
    VersusChosen,
    VersusDecline,
    VersusDlc3Required,
    VersusHostOnly,
    VersusDayRequired,
    VersusCanceled,
    VersusNoInvite,
    VersusRosterLine,
    VersusStatusChosen,
    VersusStatusPending,
    VersusStatusNoDlc3,
    MpDescVersus,
    MpDescVersusCancel,
    ArgDescVersusTempo,
    MpDescTeam,
    VersusTitle,
    VersusTempoItem,
    ArgDescVersusTeam,
    VersusDraw,
    VersusWinner,
}

public static class L10n
{
    private static Dictionary<TextId, Dictionary<Language, string>> Table = new();

    /// <summary>
    /// Load translations from embedded JSON resources.
    /// Call once during plugin initialization.
    /// </summary>
    public static void Initialize()
    {
        var asm = Assembly.GetExecutingAssembly();
        LoadLanguageFromResource(asm, Language.ChineseSimplified, "MetaMystia.UI.Locales.zh-CN.json");
        LoadLanguageFromResource(asm, Language.ChineseTraditional, "MetaMystia.UI.Locales.zh-TW.json");
        LoadLanguageFromResource(asm, Language.English, "MetaMystia.UI.Locales.en.json");
        LoadLanguageFromResource(asm, Language.Japanese, "MetaMystia.UI.Locales.ja.json");
        LoadLanguageFromResource(asm, Language.Korean, "MetaMystia.UI.Locales.ko.json");
    }

    private static void LoadLanguageFromResource(Assembly asm, Language lang, string resourceName)
    {
        using var stream = asm.GetManifestResourceStream(resourceName);
        if (stream == null)
        {
            Log.Warning($"L10n resource not found: {resourceName}");
            return;
        }
        using var reader = new StreamReader(stream, System.Text.Encoding.UTF8);
        MergeJson(lang, reader.ReadToEnd());
    }

    private static void LoadLanguageFromFile(Language lang, string path, bool warnIfMissing = false)
    {
        if (!File.Exists(path))
        {
            if (warnIfMissing)
                Log.Warning($"L10n override not found: {path}");
            return;
        }
        try
        {
            MergeJson(lang, File.ReadAllText(path, System.Text.Encoding.UTF8));
            Log.Info($"L10n override loaded ({lang}): {path}");
        }
        catch (Exception ex)
        {
            Log.Warning($"L10n override failed: {path} — {ex.Message}");
        }
    }

    private static string ResolveLocalePath(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var path = raw.Trim().Trim('"');
        if (!Path.IsPathRooted(path))
        {
            var pluginDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            path = Path.Combine(pluginDir, path);
        }
        return path;
    }

    private static void LoadLocaleOverride()
    {
        var path = ResolveLocalePath(ConfigManager.LocaleOverride?.Value);
        if (path == null) return;

        if (File.Exists(path))
        {
            LoadLanguageFromFile(Language, path, warnIfMissing: true);
            return;
        }

        if (Directory.Exists(path))
        {
            LoadLanguageFromFile(Language.ChineseSimplified, Path.Combine(path, "zh-CN.json"));
            LoadLanguageFromFile(Language.ChineseTraditional, Path.Combine(path, "zh-TW.json"));
            LoadLanguageFromFile(Language.English, Path.Combine(path, "en.json"));
            LoadLanguageFromFile(Language.Japanese, Path.Combine(path, "ja.json"));
            LoadLanguageFromFile(Language.Korean, Path.Combine(path, "ko.json"));
            return;
        }

        Log.Warning($"L10n override path not found: {path}");
    }

    private static void MergeJson(Language lang, string json)
    {
        var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
        if (dict == null) return;

        foreach (var (key, text) in dict)
        {
            if (!Enum.TryParse<TextId>(key, out var textId)) continue;
            if (!Table.ContainsKey(textId))
                Table[textId] = new Dictionary<Language, string>();
            Table[textId][lang] = text;
        }
    }

    public static void PostInitializeTable()
    {
        PostInitialized = true;
        LoadLocaleOverride();
    }

    public static string Get(this TextId key, params object[] args)
    {
        if (!Table.TryGetValue(key, out var langMap))
            return $"[L10N_MISSING:{key}]";

        if (!langMap.TryGetValue(Language, out var text) || string.IsNullOrEmpty(text))
            text = langMap.GetValueOrDefault(Language.ChineseSimplified);
        if (string.IsNullOrEmpty(text))
            text = langMap.GetValueOrDefault(Language.English);
        if (string.IsNullOrEmpty(text))
            return $"[L10N_MISSING:{key}]";

        return args.Length > 0
            ? string.Format(text, args)
            : text;
    }

    public static Language GetLanguage(this GameData.MultiLanguageTextMesh.LoadLanguageType loadLanguageType) => loadLanguageType switch
    {
        GameData.MultiLanguageTextMesh.LoadLanguageType.Chinese => Language.ChineseSimplified,
        GameData.MultiLanguageTextMesh.LoadLanguageType.CNT => Language.ChineseTraditional,
        GameData.MultiLanguageTextMesh.LoadLanguageType.English => Language.English,
        GameData.MultiLanguageTextMesh.LoadLanguageType.Japanese => Language.Japanese,
        GameData.MultiLanguageTextMesh.LoadLanguageType.Korean => Language.Korean,
        _ => Language.English,
    };

    public static Language Language
    {
        get
        {
            return PostInitialized ? Common.UI.EscapeUtility.EscConfigPannel.CurrentSettings.CurrentLanguage.GetLanguage() : Language.English;
        }
    }
    private static bool PostInitialized = false;
}
