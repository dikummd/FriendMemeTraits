using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace FriendMemeTraits.Features.OneVsFive;

/// <summary>
/// 兜底：保证「有看我剑魔一打五特性的人身上一定有对应的主动技能」。
/// 角色编辑器直接改特性列表，不会走原版 TraitSet.GainTrait 里的「给特性附带技能」逻辑；
/// 用角色编辑器补特性，或者旧存档里缺了技能时，每半秒补一次（暂停时也会运行）。
/// 特性被去掉或被压制时，也顺手把技能摘掉。
/// </summary>
public sealed class OneVsFiveAbilityReconciler : GameComponent
{
    private const int SweepIntervalMs = 500;
    private const string TraitDefName = "FRIENDMEME_OneVsFive";
    private const string AbilityDefName = "FRIENDMEME_Ability_OneVsFive";

    private int nextSweepAt;
    private TraitDef traitDef;
    private AbilityDef abilityDef;

    public OneVsFiveAbilityReconciler(Game game)
    {
    }

    public override void GameComponentUpdate()
    {
        base.GameComponentUpdate();

        int now = Environment.TickCount;
        if (now < nextSweepAt)
        {
            return;
        }
        nextSweepAt = now + SweepIntervalMs;
        ReconcileAllPawns();
    }

    private void ReconcileAllPawns()
    {
        if (traitDef == null)
        {
            traitDef = DefDatabase<TraitDef>.GetNamedSilentFail(TraitDefName);
        }
        if (abilityDef == null)
        {
            abilityDef = DefDatabase<AbilityDef>.GetNamedSilentFail(AbilityDefName);
        }
        if (traitDef == null || abilityDef == null)
        {
            return;
        }

        List<Map> maps = Find.Maps;
        if (maps != null)
        {
            for (int i = 0; i < maps.Count; i++)
            {
                Map map = maps[i];
                if (map?.mapPawns == null)
                {
                    continue;
                }
                IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
                for (int j = 0; j < pawns.Count; j++)
                {
                    EnsurePawn(pawns[j]);
                }
            }
        }

        WorldPawns worldPawns = Find.WorldPawns;
        if (worldPawns != null)
        {
            List<Pawn> pawns = worldPawns.AllPawnsAlive;
            for (int i = 0; i < pawns.Count; i++)
            {
                EnsurePawn(pawns[i]);
            }
        }
    }

    private void EnsurePawn(Pawn pawn)
    {
        if (pawn?.story?.traits == null || pawn.abilities == null)
        {
            return;
        }

        bool hasTrait = pawn.story.traits.GetTrait(traitDef) != null;
        bool hasAbility = pawn.abilities.GetAbility(abilityDef) != null;
        if (hasTrait && !hasAbility)
        {
            pawn.abilities.GainAbility(abilityDef);
        }
        else if (!hasTrait && hasAbility)
        {
            pawn.abilities.RemoveAbility(abilityDef);
        }
    }
}
