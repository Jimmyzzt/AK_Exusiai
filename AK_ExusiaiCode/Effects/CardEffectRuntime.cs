using System.Runtime.CompilerServices;
using AK_Exusiai.Cards;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace AK_Exusiai.Effects;

internal static class CardEffectRuntime
{
    internal static readonly AccessTools.FieldRef<AttackCommand, Func<Task>?> BeforeDamageCallback =
        AccessTools.FieldRefAccess<AttackCommand, Func<Task>?>("_beforeDamage");

    private static readonly AccessTools.FieldRef<AttackCommand, string?> AttackerVfx =
        AccessTools.FieldRefAccess<AttackCommand, string?>("_attackerVfx");
    private static readonly AccessTools.FieldRef<AttackCommand, string?> AttackerSfx =
        AccessTools.FieldRefAccess<AttackCommand, string?>("_attackerSfx");
    private static readonly AccessTools.FieldRef<AttackCommand, string?> TmpAttackerSfx =
        AccessTools.FieldRefAccess<AttackCommand, string?>("_tmpAttackerSfx");
    private static readonly AccessTools.FieldRef<AttackCommand, bool> ShouldPlayAnimation =
        AccessTools.FieldRefAccess<AttackCommand, bool>("_shouldPlayAnimation");
    private static readonly AccessTools.FieldRef<AttackCommand, string?> AttackerAnimName =
        AccessTools.FieldRefAccess<AttackCommand, string?>("_attackerAnimName");
    private static readonly AccessTools.FieldRef<AttackCommand, float> AttackerAnimDelay =
        AccessTools.FieldRefAccess<AttackCommand, float>("_attackerAnimDelay");

    private sealed class PlayState(CardEffectConfig config)
    {
        internal readonly CardEffectConfig Config = config;
        internal readonly EffectPlayback Playback = new();
    }
    private static readonly ConditionalWeakTable<CardPlay, PlayState> States = new();

    internal static float RemainingInterval(float interval, double elapsedSeconds) =>
        (float)Math.Max(0, interval - Math.Max(0, elapsedSeconds));

    // Only replace the final visual pause of this card's powered attack damage.
    // Reflections, enemies, other cards and unpowered secondary damage keep
    // their original timing; no global wait/speed setting is modified.
    internal static bool TryGetRemainingInterval(CardPlay? play, CardModel? source, Creature? dealer, ValueProp props, out float remaining)
    {
        remaining = 0;
        if (play == null || source != play.Card || dealer != play.Player.Creature ||
            source is not ExusiaiCardTemplate || source.Type != CardType.Attack || !props.IsPoweredAttack() ||
            !States.TryGetValue(play, out var state) || !state.Config.UsesCustomInterval || state.Playback.AttackStartedAt == null)
            return false;
        remaining = RemainingInterval(state.Config.HitInterval,
            System.Diagnostics.Stopwatch.GetElapsedTime(state.Playback.AttackStartedAt.Value).TotalSeconds);
        return true;
    }

    internal static async Task BeforeCard(CardPlay play)
    {
        if (play.Card is not ExusiaiCardTemplate) return;
        EffectBinding? binding = CardEffectStore.Find(play.Card.Id.Entry, play.Player.RunState.Players.Count == 1);
        if (binding == null) return;
        // Snapshot once per CardPlay; hot reload never mutates an in-flight play.
        var config = binding.Base;
        States.Remove(play);
        var state = new PlayState(config);
        States.Add(play, state);
        if (play.Card.Type != CardType.Attack && config.Phase == "start") await PlayNonAttack(play, state);
    }

    internal static async Task AfterCard(CardPlay play)
    {
        if (!States.TryGetValue(play, out var state)) return;
        try
        {
            if (play.Card.Type != CardType.Attack && state.Config.Phase == "end") await PlayNonAttack(play, state);
        }
        finally { States.Remove(play); }
        // Nodes finish their own visual tails; do not cut off the effect when the card leaves play.
    }

    private static async Task PlayNonAttack(CardPlay play, PlayState state)
    {
        try { await CardEffectPlayer.Play(state.Playback, state.Config, CardEffectPlayer.Resolve(state.Config, new() { Animation = "" }), play.Player.Creature, [play.Target ?? play.Player.Creature], animate: state.Config.Animation != "inherit"); }
        catch (Exception e) { Entry.Logger.Warn($"Card effect skipped: {e.Message}"); }
    }

    internal static void Configure(AttackCommand command)
    {
        if (command.CardPlay == null || !States.TryGetValue(command.CardPlay, out var state)) return;
        if (command.ModelSource is not ExusiaiCardTemplate || command.Attacker != command.CardPlay.Player.Creature) return;
        string Visual(string? s) => s == null ? "" : "scene:" + s;
        string Audio(string? s, string? t) => s != null ? "event:" + s : t != null ? "audio:" + t : "";
        var fallback = new EffectRecipe
        {
            Launch = Visual(AttackerVfx(command)), Hit = Visual(command.HitVfx),
            LaunchSound = Audio(AttackerSfx(command), TmpAttackerSfx(command)), HitSound = Audio(command.HitSfx, command.TmpHitSfx),
            Animation = ShouldPlayAnimation(command) ? AttackerAnimName(command) ?? "" : "",
            AnimationDelay = AttackerAnimDelay(command),
        };
        EffectRecipe recipe = CardEffectPlayer.Resolve(state.Config, fallback);
        if (state.Config.UsesCustomInterval) command.WithWaitBeforeHit(0, 0);
        // Capture the actual target chosen by AttackCommand, including random targeting.
        // Never draw another RNG value for a visual effect.
        List<Creature> actualTargets = [];
        command.WithHitVfxNode(target => { actualTargets.Add(target); return null; });
        command.WithHitFx().WithAttackerFx().WithNoAttackerAnim();
        Func<Task>? original = BeforeDamageCallback(command);
        command.BeforeDamage(async () =>
        {
            try { await CardEffectPlayer.Play(state.Playback, state.Config, recipe, command.Attacker!, actualTargets.ToArray(), attack: true); }
            catch (Exception e) { Entry.Logger.Warn($"Attack effect skipped: {e.Message}"); }
            finally { actualTargets.Clear(); }
            // Always execute the original callback, including ammunition consumption.
            if (original != null) await original();
        });
    }
}
