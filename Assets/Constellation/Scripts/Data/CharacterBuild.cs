using System;
using System.Collections.Generic;
using UnityEngine;

namespace Constellation.Data
{
    [Serializable]
    public sealed class CharacterAppearance
    {
        public string headPartId = "placeholder_head";
        public string hairPartId = "placeholder_hair";
        public string torsoPartId = "placeholder_torso";
        public string armsPartId = "placeholder_arms";
        public string legsPartId = "placeholder_legs";
        public string weaponPartId = "placeholder_weapon";
        public string accessoryPartId = "";
        [Range(-1f, 1f)] public float height;
        [Range(-1f, 1f)] public float build;
        [Range(-1f, 1f)] public float face;
    }

    [Serializable]
    public sealed class CharacterBuildData
    {
        public string caminhoId;
        public List<string> aspectoIds = new List<string>();
        public List<string> equipmentIds = new List<string>();
        public CharacterAppearance appearance = new CharacterAppearance();
    }

    /// <summary>Runtime build references definitions; the DTO stores stable IDs and is JSON-safe.</summary>
    public sealed class CharacterBuild
    {
        public Caminho Caminho { get; }
        public IReadOnlyList<Aspecto> Aspectos { get; }
        public IReadOnlyList<string> EquipmentIds { get; }
        public CharacterAppearance Appearance { get; }
        public CharacterBuild(Caminho caminho, IList<Aspecto> aspectos, IList<string> equipmentIds, CharacterAppearance appearance)
        {
            Caminho = caminho ?? throw new ArgumentNullException(nameof(caminho));
            Aspectos = new List<Aspecto>(aspectos ?? new List<Aspecto>());
            EquipmentIds = new List<string>(equipmentIds ?? new List<string>());
            Appearance = appearance ?? new CharacterAppearance();
        }
        public string ToJson()
        {
            var dto = new CharacterBuildData { caminhoId = Caminho.Id, appearance = Appearance };
            foreach (var aspecto in Aspectos) if (aspecto != null) dto.aspectoIds.Add(aspecto.Id);
            dto.equipmentIds.AddRange(EquipmentIds);
            return JsonUtility.ToJson(dto);
        }
        public static CharacterBuild FromJson(string json, IBuildContentResolver resolver)
        {
            if (resolver == null) throw new ArgumentNullException(nameof(resolver));
            var dto = JsonUtility.FromJson<CharacterBuildData>(json);
            var path = resolver.FindCaminho(dto.caminhoId);
            if (path == null) throw new InvalidOperationException("Unknown Caminho ID: " + dto.caminhoId);
            var aspects = new List<Aspecto>();
            foreach (var id in dto.aspectoIds) { var aspect = resolver.FindAspecto(id); if (aspect != null) aspects.Add(aspect); }
            return new CharacterBuild(path, aspects, dto.equipmentIds, dto.appearance);
        }
    }

    public interface IBuildContentResolver
    {
        Caminho FindCaminho(string id);
        Aspecto FindAspecto(string id);
    }

    [CreateAssetMenu(menuName = "Constelação/Inimigo", fileName = "Inimigo")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public BaseStats stats = new BaseStats();
        public Domain domain;
        public int initiative = 8;
        [Min(1)] public int attackRange = 1;
    }
}
