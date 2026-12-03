#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Constellation.Data;
using Constellation.Combat;
using Constellation.Presentation;

namespace Constellation.Editor
{
    /// <summary>Creates reproducible, editable sample assets and the primitive 3-vs-3 test scene.</summary>
    public static class CreateSampleContent
    {
        private const string Root = "Assets/Constellation/Content";
        [MenuItem("Constelação/Generate Sample Content + Test Scene")]
        public static void Generate()
        {
            EnsureFolders();
            var constellation = CreateAsset<Constelacao>("Constelacao_Exemplar.asset");
            var sample = CreateAsset<Caminho>("Caminho_ErranteAstral.asset");
            Set(sample, "id", "errante_astral"); Set(sample, "displayName", "Errante Astral");
            Set(sample, "description", "Caminho de exemplo para validar os sistemas de dados e combate.");
            Set(sample, "affinity", Domain.Cosmic); Set(sample, "constellation", constellation);
            SetNestedInt(sample, "baseStats", "health", 30); SetNestedInt(sample, "baseStats", "defense", 12); SetNestedInt(sample, "baseStats", "attack", 4);
            SetNestedFloat(sample, "growth", "healthPerLevel", 2f); SetNestedFloat(sample, "growth", "attackPerLevel", 1f);
            var slots = new List<AspectoSlot>();
            string[] branches = { "Centelha", "Órbita", "Nébula" };
            string[][] names = {
                new[] {"Pulso Estelar", "Lança de Lógos", "Eco Celeste", "Foco", "Descarga", "Alinhamento"},
                new[] {"Amparo", "Guarda Serena", "Vínculo", "Resguardo", "Recuperação", "Harmonia"},
                new[] {"Ruptura", "Passo Ligeiro", "Bruma", "Avanço", "Desvio", "Impulso"}
            };
            Domain[][] domains = {
                new[] {Domain.Cosmic, Domain.Logos, Domain.Breath, Domain.Will, Domain.Chaos, Domain.Cosmic},
                new[] {Domain.Will, Domain.Flow, Domain.Breath, Domain.Dusk, Domain.Will, Domain.Flow},
                new[] {Domain.Impulse, Domain.Flow, Domain.Dusk, Domain.Impulse, Domain.Chaos, Domain.Breath}
            };
            for (int b = 0; b < branches.Length; b++) for (int i = 0; i < 6; i++)
            {
                string id = branches[b].ToLowerInvariant() + "_" + (i + 1).ToString("00");
                var aspect = CreateAsset<Aspecto>($"Aspecto_{id}.asset");
                Set(aspect, "id", id); Set(aspect, "displayName", names[b][i]);
                Set(aspect, "description", "Aspecto de exemplo. Ajuste efeitos, custo e regras no Inspector.");
                Set(aspect, "branch", (Branch)b); Set(aspect, "domain", domains[b][i]); Set(aspect, "cost", 1);
                var effect = CreateEffect(b, i, id);
                Set(aspect, "effects", new List<EffectDefinition> { effect });
                slots.Add(new AspectoSlot { slotId = id, branch = (Branch)b, aspecto = aspect, requiredLevel = i == 0 ? 1 : 2 + i, requiredPoints = i == 0 ? 0 : i, prerequisiteAspectIds = new List<string>() });
            }
            Set(constellation, "slots", slots); EditorUtility.SetDirty(constellation);
            // Eleven named placeholders retain the same configurable structure and receive their own empty tree.
            string[] placeholderNames = {"Vigia", "Oráculo", "Guardião", "Viajante", "Sentinela", "Condutor", "Artífice", "Portador", "Observador", "Peregrino", "Aspirante"};
            for (int i = 0; i < placeholderNames.Length; i++)
            {
                var tree = CreateAsset<Constelacao>($"Constelacao_{placeholderNames[i]}.asset");
                var path = CreateAsset<Caminho>($"Caminho_{placeholderNames[i]}.asset");
                Set(path, "id", "caminho_placeholder_" + i); Set(path, "displayName", placeholderNames[i]);
                Set(path, "description", "TODO: definir identidade, atributos e Aspectos deste Caminho.");
                Set(path, "constellation", tree); Set(path, "affinity", (Domain)(i % 8));
                EditorUtility.SetDirty(path); EditorUtility.SetDirty(tree);
            }
            var enemyA = CreateAsset<EnemyDefinition>("Inimigo_Sentinela.asset");
            enemyA.id = "sentinela"; enemyA.displayName = "Sentinela"; enemyA.domain = Domain.Dusk; enemyA.initiative = 12; enemyA.attackRange = 1;
            enemyA.stats = new BaseStats { health = 24, defense = 11, attack = 4, movement = 3 }; EditorUtility.SetDirty(enemyA);
            var enemyB = CreateAsset<EnemyDefinition>("Inimigo_Predador.asset");
            enemyB.id = "predador"; enemyB.displayName = "Predador"; enemyB.domain = Domain.Impulse; enemyB.initiative = 10; enemyB.attackRange = 1;
            enemyB.stats = new BaseStats { health = 20, defense = 10, attack = 5, movement = 3 }; EditorUtility.SetDirty(enemyB);
            var tiers = CreateAsset<EffectivenessConfig>("CombatTiers.asset");
            CreateTestScene(sample, enemyA, enemyB, tiers);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("Sample content generated under Assets/Constellation/Content and test scene opened.");
        }

        private static EffectDefinition CreateEffect(int branch, int index, string id)
        {
            EffectDefinition effect;
            if (branch == 1 && index == 0) { effect = CreateAsset<HealEffect>($"Effect_{id}.asset"); ((HealEffect)effect).amount = 7; }
            else if (branch == 2 && index == 1) { effect = CreateAsset<MovementEffect>($"Effect_{id}.asset"); ((MovementEffect)effect).distance = 2; }
            else if (branch == 1 && index == 1) { effect = CreateAsset<StatModifierEffect>($"Effect_{id}.asset"); ((StatModifierEffect)effect).stat = StatKind.Defense; ((StatModifierEffect)effect).amount = 2; }
            else { effect = CreateAsset<DamageEffect>($"Effect_{id}.asset"); ((DamageEffect)effect).amount = 5 + index; }
            EditorUtility.SetDirty(effect); return effect;
        }

        private static void CreateTestScene(Caminho sample, EnemyDefinition enemyA, EnemyDefinition enemyB, EffectivenessConfig tiers)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Camera Isométrica");
            var camera = cameraObject.AddComponent<Camera>(); camera.orthographic = true; camera.orthographicSize = 7.8f;
            camera.transform.position = new Vector3(4, 12, 4); camera.transform.rotation = Quaternion.Euler(55, 45, 0); camera.backgroundColor = new Color(.09f, .12f, .13f);
            cameraObject.AddComponent<AudioListener>();
            var light = new GameObject("Luz").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.15f; light.transform.rotation = Quaternion.Euler(50, -30, 0);
            var root = new GameObject("Test Map · 9 × 7");
            for (int x = 0; x < 9; x++) for (int y = 0; y < 7; y++)
            {
                var tile = GameObject.CreatePrimitive(PrimitiveType.Cube); tile.name = $"Tile_{x}_{y}"; tile.transform.SetParent(root.transform);
                tile.transform.position = new Vector3(x, -.12f, y); tile.transform.localScale = new Vector3(.94f, .2f, .94f);
                var renderer = tile.GetComponent<Renderer>(); renderer.sharedMaterial = MakeMaterial((x + y) % 2 == 0 ? new Color(.22f,.30f,.27f) : new Color(.25f,.33f,.29f));
            }
            var game = new GameObject("GameManager · Demo"); var demo = game.AddComponent<TacticalDemo>();
            Set(demo, "camera", camera); Set(demo, "samplePath", sample); Set(demo, "enemyDefinitions", new[] { enemyA, enemyB }); Set(demo, "effectiveness", tiers);
            EditorSceneManager.SaveScene(scene, "Assets/Constellation/Scenes/PlayableTest.unity");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Constellation/Scenes/PlayableTest.unity", true) };
        }
        private static Material MakeMaterial(Color color)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")); mat.color = color; return mat;
        }
        private static T CreateAsset<T>(string file) where T : ScriptableObject
        {
            string path = Root + "/" + file; var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) { asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); }
            return asset;
        }
        private static void Set(Object target, string property, object value)
        { var so = new SerializedObject(target); so.FindProperty(property).managedReferenceValue = null; var p = so.FindProperty(property); if (p == null) return; Assign(p, value); so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(target); }
        private static void Assign(SerializedProperty p, object value)
        {
            if (value is string s) p.stringValue = s;
            else if (value is int i) p.intValue = i;
            else if (value is float f) p.floatValue = f;
            else if (value is Domain d) p.enumValueIndex = (int)d;
            else if (value is Branch b) p.enumValueIndex = (int)b;
            else if (value is UnityEngine.Object o) p.objectReferenceValue = o;
            else if (value is List<AspectoSlot> slots) { p.arraySize = slots.Count; for (int i = 0; i < slots.Count; i++) { var e=p.GetArrayElementAtIndex(i); e.FindPropertyRelative("slotId").stringValue=slots[i].slotId; e.FindPropertyRelative("branch").enumValueIndex=(int)slots[i].branch; e.FindPropertyRelative("aspecto").objectReferenceValue=slots[i].aspecto; e.FindPropertyRelative("requiredLevel").intValue=slots[i].requiredLevel; e.FindPropertyRelative("requiredPoints").intValue=slots[i].requiredPoints; } }
            else if (value is List<EffectDefinition> effects) { p.arraySize=effects.Count; for(int i=0;i<effects.Count;i++) p.GetArrayElementAtIndex(i).objectReferenceValue=effects[i]; }
        }
        private static void SetNestedInt(Object target,string outer,string inner,int value){var s=new SerializedObject(target);s.FindProperty(outer).FindPropertyRelative(inner).intValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
        private static void SetNestedFloat(Object target,string outer,string inner,float value){var s=new SerializedObject(target);s.FindProperty(outer).FindPropertyRelative(inner).floatValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
        private static void EnsureFolders()
        {
            string[] folders={"Assets/Constellation","Assets/Constellation/Content","Assets/Constellation/Scenes","Assets/Constellation/Editor"};
            foreach(var folder in folders)if(!AssetDatabase.IsValidFolder(folder)){var parts=folder.Split('/');string parent=parts[0];for(int i=1;i<parts.Length;i++){string next=parent+"/"+parts[i];if(!AssetDatabase.IsValidFolder(next))AssetDatabase.CreateFolder(parent,parts[i]);parent=next;}}
        }
    }
}
#endif
