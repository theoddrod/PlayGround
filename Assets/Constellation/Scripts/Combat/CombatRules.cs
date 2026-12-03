using System;
using System.Collections.Generic;
using UnityEngine;

namespace Constellation.Combat
{
    public enum EffectivenessGrade { CriticalFailure, Failure, Partial, Success, Critical }

    [Serializable]
    public sealed class GradeRule
    {
        public EffectivenessGrade grade;
        [Tooltip("Minimum attack total minus Defense required for this grade.")]
        public int minimumMargin;
        [Range(0f, 3f)] public float effectMultiplier = 1f;
    }

    [CreateAssetMenu(menuName = "Constelação/Combate/Graus de efetividade", fileName = "CombatTiers")]
    public sealed class EffectivenessConfig : ScriptableObject
    {
        [SerializeField] private int criticalFailureRoll = 1;
        [SerializeField] private int criticalRoll = 20;
        [SerializeField] private List<GradeRule> rules = new List<GradeRule> {
            new GradeRule { grade = EffectivenessGrade.CriticalFailure, minimumMargin = int.MinValue, effectMultiplier = 0f },
            new GradeRule { grade = EffectivenessGrade.Failure, minimumMargin = -100, effectMultiplier = 0f },
            new GradeRule { grade = EffectivenessGrade.Partial, minimumMargin = -5, effectMultiplier = .5f },
            new GradeRule { grade = EffectivenessGrade.Success, minimumMargin = 0, effectMultiplier = 1f },
            new GradeRule { grade = EffectivenessGrade.Critical, minimumMargin = 10, effectMultiplier = 1.5f }
        };
        public EffectivenessResult Resolve(int dieRoll, int modifier, int defense)
        {
            int total = dieRoll + modifier;
            if (dieRoll <= criticalFailureRoll) return new EffectivenessResult(dieRoll, total, defense, Find(EffectivenessGrade.CriticalFailure));
            if (dieRoll >= criticalRoll) return new EffectivenessResult(dieRoll, total, defense, Find(EffectivenessGrade.Critical));
            int margin = total - defense;
            GradeRule match = null;
            foreach (var rule in rules) if (rule.grade != EffectivenessGrade.CriticalFailure && rule.grade != EffectivenessGrade.Critical && margin >= rule.minimumMargin && (match == null || rule.minimumMargin > match.minimumMargin)) match = rule;
            return new EffectivenessResult(dieRoll, total, defense, match ?? Find(EffectivenessGrade.Failure));
        }
        private GradeRule Find(EffectivenessGrade grade)
        {
            foreach (var rule in rules) if (rule.grade == grade) return rule;
            return new GradeRule { grade = grade, effectMultiplier = grade == EffectivenessGrade.Success ? 1f : 0f };
        }
    }

    public readonly struct EffectivenessResult
    {
        public readonly int DieRoll, Total, Defense;
        public readonly EffectivenessGrade Grade;
        public readonly float EffectMultiplier;
        public EffectivenessResult(int roll, int total, int defense, GradeRule rule)
        { DieRoll = roll; Total = total; Defense = defense; Grade = rule.grade; EffectMultiplier = rule.effectMultiplier; }
    }

    /// <summary>Pure resolver boundary: a deterministic die value can be supplied by tests or a seeded source.</summary>
    public static class AttackResolver
    {
        public static EffectivenessResult Resolve(int dieRoll, int modifier, int defense, EffectivenessConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (dieRoll < 1 || dieRoll > 20) throw new ArgumentOutOfRangeException(nameof(dieRoll));
            return config.Resolve(dieRoll, modifier, defense);
        }
    }

    public enum StatKind { Health, Defense, Attack, Movement }
    public sealed class TimedModifier { public StatKind Stat; public int Amount, TurnsRemaining; }
    public sealed class Combatant
    {
        public string Id { get; }
        public int Health { get; private set; }
        public int MaximumHealth { get; }
        public int Defense { get; }
        public int Attack { get; }
        public int Movement { get; private set; }
        public bool IsAlive => Health > 0;
        private readonly List<TimedModifier> modifiers = new List<TimedModifier>();
        public Combatant(string id, int health, int defense, int attack, int movement)
        { Id = id; Health = MaximumHealth = health; Defense = defense; Attack = attack; Movement = movement; }
        public void ReceiveDamage(int amount) => Health = Math.Max(0, Health - Math.Max(0, amount));
        public void RestoreHealth(int amount) => Health = Math.Min(MaximumHealth, Health + Math.Max(0, amount));
        public void AddModifier(StatKind stat, int amount, int duration) => modifiers.Add(new TimedModifier { Stat = stat, Amount = amount, TurnsRemaining = Math.Max(1, duration) });
        public void GrantMovement(int distance) => Movement += Math.Max(0, distance);
        public void TickStatuses()
        {
            for (int i = modifiers.Count - 1; i >= 0; --i) { if (--modifiers[i].TurnsRemaining <= 0) modifiers.RemoveAt(i); }
        }
    }

    public interface ICombatCommands
    {
        void Summon(string definitionId, Combatant source, int duration);
        void ModifyAspecto(string aspectoId, int powerDelta);
    }
    public sealed class EffectContext
    {
        public Combatant Source { get; }
        public Combatant Target { get; }
        public ICombatCommands Commands { get; }
        public EffectContext(Combatant source, Combatant target, ICombatCommands commands = null) { Source = source; Target = target; Commands = commands; }
    }
}
