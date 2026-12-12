using AK_Exusiai.Characters;
using Godot;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Patching.Models;

namespace AK_Exusiai.Patches;

internal sealed class ExusiaiPlayerVisualsPatch : IPatchMethod
{
    public static string PatchId => "exusiai_player_appearance";
    public static string Description => "Bind each combat or game-over skeleton to its player";

    public static ModPatchTarget[] GetTargets() =>
    [
        PatchTarget.Method<Creature>(nameof(Creature.CreateVisuals)),
    ];

    public static void Postfix(Creature __instance, NCreatureVisuals? __result)
    {
        if (__instance.Player is not Player { Character: Exusiai } player || __result is null ||
            ExusiaiAppearanceManager.FindSpineSprite(__result) is not Node sprite)
            return;

        var look = ExusiaiAppearanceSync.For(player);
        if (look != ExusiaiAppearanceManager.Local)
            ExusiaiAppearanceManager.ApplyCombatSkinToSprite(sprite, look);

        __result.TreeEntered += () => ExusiaiAppearanceSync.Watch(__result, player, updated =>
        {
            if (__instance.IsDead || !ExusiaiAppearanceManager.ApplyCombatSkinToSprite(sprite, updated))
                return;
            new MegaSprite(sprite).GetAnimationState().SetAnimation("Idle", true);
        });
    }
}

internal sealed class ExusiaiNewCovenantCombatAnimationPatch : IPatchMethod
{
    public static string PatchId => "exusiai_new_covenant_combat_animation_reset";
    public static string Description =>
        "Reset New Covenant Spine state before optimized attack and cast animations";

    public static ModPatchTarget[] GetTargets() =>
    [
        PatchTarget.Method<NCreature>(
            nameof(NCreature.SetAnimationTrigger),
            [typeof(string)]),
    ];

    public static void Prefix(NCreature __instance, string trigger)
    {
        if (trigger is not ("Attack" or "Cast")
            || __instance.Entity.Player?.Character is not Exusiai
            || !__instance.HasSpineAnimation)
        {
            return;
        }

        MegaSprite? sprite = __instance.Visuals.SpineBody;
        if (sprite is null || !sprite.HasAnimation("Skill_3_Skill"))
            return;

        using MegaAnimationState? animationState = sprite.TryGetAnimationState();
        using MegaSkeleton? skeleton = sprite.GetSkeleton();
        animationState?.BoundObject.Call("clear_tracks");
        skeleton?.BoundObject.Call("set_to_setup_pose");
    }
}
