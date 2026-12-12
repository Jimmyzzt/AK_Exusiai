using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using STS2RitsuLib.Networking.Sidecar;
using Appearance = AK_Exusiai.Characters.ExusiaiAppearanceManager.Appearance;

namespace AK_Exusiai.Characters;

internal static class ExusiaiAppearanceSync
{
    private static readonly Dictionary<ulong, Appearance> Remote = [];
    private static RitsuLibSidecarEndpointHandle? _endpoint;
    private static event Action<ulong, Appearance>? Changed;

    internal static void Initialize()
    {
        _endpoint = RitsuLibSidecarEndpoints.Register(new(
            Entry.ModId, "appearance", 1, 1,
            RitsuLibSidecarDeliveryProfile.Control,
            RitsuLibSidecarEndpointTopology.RelayGroup,
            maxPayloadBytes: 3,
            dispatchMode: RitsuLibSidecarEndpointDispatchMode.GodotMainLoop), Receive);
        _endpoint.ParticipantsChanged += e =>
        {
            foreach (ulong id in Remote.Keys.Except(e.ParticipantNetIds).ToArray())
                Remote.Remove(id);
            Publish(requestReply: true);
        };
        RitsuLibSidecarEvents.OnSessionUnbound(_ => Remote.Clear());
    }

    internal static void Publish(bool requestReply = false)
    {
        if (_endpoint is null || _endpoint.GetParticipantsSnapshot().Count < 2)
            return;

        Appearance look = ExusiaiAppearanceManager.Local;
        // The host can publish before a new client acknowledges its route snapshot.
        // Each participant therefore requests a direct reply when its route changes.
        if (requestReply)
            _endpoint.Broadcast([look.Family, look.Outfit, 1]);
        else
            _endpoint.Broadcast([look.Family, look.Outfit]);
    }

    private static void Receive(RitsuLibSidecarEndpointMessage message)
    {
        // Protocol 1 uses the existing family/outfit indices. Never accept a player ID from the payload.
        ReadOnlySpan<byte> payload = message.Payload.Span;
        if (payload is not ([_, _] or [_, _, 1]))
            return;

        Appearance look = new(payload[0], payload[1]);
        ulong id = message.OriginalSenderNetId;
        if (!look.IsValid)
            return;

        if (payload.Length == 3)
        {
            Appearance local = ExusiaiAppearanceManager.Local;
            _endpoint!.SendToPeer(id, [local.Family, local.Outfit]);
        }

        if (Remote.TryGetValue(id, out Appearance previous) && previous == look)
            return;

        Remote[id] = look;
        Changed?.Invoke(id, look);
    }

    internal static Appearance For(Player? player) =>
        player is null || LocalContext.IsMe(player) || player.RunState.Players.Count == 1
            ? ExusiaiAppearanceManager.Local
            : Remote.GetValueOrDefault(player.NetId);

    // Late lobby messages and reconnects can arrive after the room is visible.
    internal static void Watch(Node node, Player player, Action<Appearance> apply)
    {
        if (LocalContext.IsMe(player) || player.RunState.Players.Count == 1)
            return;

        void OnChange(ulong id, Appearance look)
        {
            if (id == player.NetId)
                apply(look);
        }

        Changed += OnChange;
        node.TreeExiting += () => Changed -= OnChange;
    }
}
