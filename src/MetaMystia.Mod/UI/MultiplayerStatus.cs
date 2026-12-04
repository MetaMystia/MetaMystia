using System;
using System.Linq;


using MetaMystia.Multiplayer;
using MetaMystia.Network;

namespace MetaMystia.UI;

public static class MultiplayerStatus
{
    public static string RoleTag => GameSession.IsRoomHost ? "[H]" : GameSession.IsRoomClient ? "[C]" : GameSession.IsOnline ? "[W]" : "[O]";
    public static string RoleName => GameSession.IsRoomHost ? "Host" : GameSession.IsRoomClient ? "Client" : GameSession.IsOnline ? "World" : "Offline";
    public static string BriefStatus => !Plugin.AllPatched ? TextId.ModPatchFailure.Get()
        : GameSession.IsConnecting ? TextId.NetworkConnecting.Get()
        : !GameSession.IsOnline ? TextId.NetworkOffline.Get()
        : TextId.NetworkStatus.Get(RoleTag, GameSession.Client.Uid, GameSession.State.World.Length, GameSession.State.MaxPlayers,
            GameSession.Room is { } room ? RoomCode.Format(room.Id) : "—", GameSession.Room?.Members.Length ?? 0, GameSession.Client.Latency);
    public static string DebugText => $"{Plugin.GameVersion}: {Plugin.ModVersion}, {System.Runtime.InteropServices.RuntimeInformation.OSDescription}, {DateTimeOffset.Now}\n{BriefStatus}";
    public static string GetStatus()
    {
        if (!GameSession.IsOnline) return BriefStatus;
        var world = GameSession.State.World;
        string header = TextId.MpStatusOnlinePlayers.Get(world.Length);
        return world.Length == 0
            ? $"{BriefStatus}\n{header}"
            : $"{BriefStatus}\n{header}\n{string.Join("\n", world.Select(p => $"  {p.Uid}: {p.Name} ({p.Scene})"))}";
    }
}
