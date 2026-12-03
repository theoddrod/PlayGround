using System.Collections.Generic;
using UnityEngine;
using Constellation.Combat;

namespace Constellation.Data
{
    [CreateAssetMenu(menuName = "Constelação/Aspecto", fileName = "Aspecto")]
    public sealed class Aspecto : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [TextArea] [SerializeField] private string description;
        [SerializeField] private Branch branch;
        [Min(0)] [SerializeField] private int cost = 1;
        [SerializeField] private List<string> tags = new List<string>();
        [SerializeField] private Domain domain;
        [SerializeField] private List<EffectDefinition> effects = new List<EffectDefinition>();
        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public Branch Branch => branch;
        public int Cost => cost;
        public IReadOnlyList<string> Tags => tags;
        public Domain Domain => domain;
        public IReadOnlyList<EffectDefinition> Effects => effects;

        public void Apply(EffectContext context)
        {
            // Effect assets compose in list order; adding a new effect never changes this dispatcher.
            foreach (var effect in effects) if (effect != null) effect.Apply(context);
        }
    }

    public abstract class EffectDefinition : ScriptableObject
    {
        public abstract void Apply(EffectContext context);
    }

    [CreateAssetMenu(menuName = "Constelação/Efeitos/Dano")]
    public sealed class DamageEffect : EffectDefinition
    {
        [Min(0)] public int amount = 5;
        public override void Apply(EffectContext context) => context.Target?.ReceiveDamage(amount);
    }

    [CreateAssetMenu(menuName = "Constelação/Efeitos/Cura")]
    public sealed class HealEffect : EffectDefinition
    {
        [Min(0)] public int amount = 5;
        public override void Apply(EffectContext context) => context.Target?.RestoreHealth(amount);
    }

    [CreateAssetMenu(menuName = "Constelação/Efeitos/Modificador de atributo")]
    public sealed class StatModifierEffect : EffectDefinition
    {
        public StatKind stat;
        public int amount = 1;
        [Min(1)] public int duration = 1;
        public override void Apply(EffectContext context) => context.Target?.AddModifier(stat, amount, duration);
    }

    [CreateAssetMenu(menuName = "Constelação/Efeitos/Movimento")]
    public sealed class MovementEffect : EffectDefinition
    {
        [Min(0)] public int distance = 1;
        public override void Apply(EffectContext context) => context.Target?.GrantMovement(distance);
    }

    [CreateAssetMenu(menuName = "Constelação/Efeitos/Invocação")]
    public sealed class SummonEffect : EffectDefinition
    {
        public string summonDefinitionId;
        [Min(1)] public int duration = 1;
        public override void Apply(EffectContext context) => context.Commands?.Summon(summonDefinitionId, context.Target, duration);
    }

    [CreateAssetMenu(menuName = "Constelação/Efeitos/Modificar outro Aspecto")]
    public sealed class ModifyAspectoEffect : EffectDefinition
    {
        public string targetAspectId;
        public int powerDelta = 1;
        public override void Apply(EffectContext context) => context.Commands?.ModifyAspecto(targetAspectId, powerDelta);
    }

}
