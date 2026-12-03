using System;
using System.Collections.Generic;
using UnityEngine;

namespace Constellation.Data
{
    public enum Domain
    {
        [InspectorName("Cósmico")] Cosmic,
        [InspectorName("Vontade")] Will,
        [InspectorName("Lógos")] Logos,
        [InspectorName("Fluxo")] Flow,
        [InspectorName("Ímpeto")] Impulse,
        [InspectorName("Sopro")] Breath,
        [InspectorName("Ocaso")] Dusk,
        [InspectorName("Caos")] Chaos
    }

    public static class DomainWheel
    {
        private static readonly Domain[] Values = (Domain[])Enum.GetValues(typeof(Domain));
        public static IReadOnlyList<Domain> All => Values;
        public static Domain AdjacentClockwise(Domain domain) => Values[((int)domain + 1) % Values.Length];
        public static Domain AdjacentCounterClockwise(Domain domain) => Values[((int)domain + Values.Length - 1) % Values.Length];
        public static Domain Opposite(Domain domain) => Values[((int)domain + Values.Length / 2) % Values.Length];
        public static bool AreAdjacent(Domain a, Domain b) => AdjacentClockwise(a) == b || AdjacentCounterClockwise(a) == b;
        public static bool AreOpposite(Domain a, Domain b) => Opposite(a) == b;
    }

    [Serializable]
    public sealed class BaseStats
    {
        [Min(1)] public int health = 20;
        [Min(0)] public int defense = 10;
        [Min(0)] public int attack = 2;
        [Min(0)] public int movement = 3;
        public BaseStats Copy() => new BaseStats { health = health, defense = defense, attack = attack, movement = movement };
    }

    [Serializable]
    public sealed class StatGrowth
    {
        public float healthPerLevel = 2f;
        public float defensePerLevel;
        public float attackPerLevel = 1f;
        public float movementPerLevel;
    }
}
