using System;
using System.Collections.Generic;
using UnityEngine;

namespace Constellation.Data
{
    [CreateAssetMenu(menuName = "Constelação/Caminho", fileName = "Caminho")]
    public sealed class Caminho : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [TextArea] [SerializeField] private string description;
        [SerializeField] private BaseStats baseStats = new BaseStats();
        [SerializeField] private StatGrowth growth = new StatGrowth();
        [SerializeField] private Domain affinity;
        [SerializeField] private Constelacao constellation;
        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public BaseStats BaseStats => baseStats;
        public StatGrowth Growth => growth;
        public Domain Affinity => affinity;
        public Constelacao Constellation => constellation;

        public BaseStats StatsAtLevel(int level)
        {
            int levels = Mathf.Max(0, level - 1);
            return new BaseStats {
                health = baseStats.health + Mathf.RoundToInt(growth.healthPerLevel * levels),
                defense = baseStats.defense + Mathf.RoundToInt(growth.defensePerLevel * levels),
                attack = baseStats.attack + Mathf.RoundToInt(growth.attackPerLevel * levels),
                movement = baseStats.movement + Mathf.RoundToInt(growth.movementPerLevel * levels)
            };
        }
    }

    public enum Branch { Centelha, Órbita, Nébula }

    [Serializable]
    public sealed class AspectoSlot
    {
        public string slotId;
        public Branch branch;
        public Aspecto aspecto;
        [Min(1)] public int requiredLevel = 1;
        [Min(0)] public int requiredPoints;
        [Tooltip("Optional prerequisite Aspecto IDs; slots are otherwise independent.")]
        public List<string> prerequisiteAspectIds = new List<string>();
    }

    [CreateAssetMenu(menuName = "Constelação/Constelação", fileName = "Constelacao")]
    public sealed class Constelacao : ScriptableObject
    {
        [SerializeField] private List<AspectoSlot> slots = new List<AspectoSlot>();
        public IReadOnlyList<AspectoSlot> Slots => slots;
        public IEnumerable<AspectoSlot> SlotsIn(Branch branch)
        {
            foreach (var slot in slots) if (slot.branch == branch) yield return slot;
        }
        public bool CanLearn(AspectoSlot slot, int level, int points, ISet<string> learned)
        {
            if (slot == null || slot.aspecto == null || level < slot.requiredLevel || points < slot.requiredPoints) return false;
            foreach (string id in slot.prerequisiteAspectIds) if (!learned.Contains(id)) return false;
            return !learned.Contains(slot.aspecto.Id);
        }
    }
}
