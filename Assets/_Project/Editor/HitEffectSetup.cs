using System.Collections.Generic;
using System.IO;
using System.Linq;
using FightingRivals.Combat;
using FightingRivals.Data;
using UnityEditor;
using UnityEngine;

namespace FightingRivals.EditorTools
{
    // Menú: Fighting Rivals > Configurar efecto de impacto
    //
    // 1. Importa Art/Efectos/Impacto/Impacto_XX.png como sprites pixel art.
    // 2. Crea (o actualiza) Data/Combat/HitEffect.asset con esos cuadros.
    // 3. Lo asigna al Hitbox de PlayerFighter y CPUFighter y apaga el rectángulo amarillo de prueba.
    public static class HitEffectSetup
    {
        private const string FramesFolder = "Assets/_Project/Art/Efectos/Impacto";
        private const string EffectPath = "Assets/_Project/Data/Combat/HitEffect.asset";
        private static readonly string[] PrefabPaths =
        {
            "Assets/_Project/Prefabs/Characters/PlayerFighter.prefab",
            "Assets/_Project/Prefabs/Characters/CPUFighter.prefab",
        };

        private static List<string> FindFrames(string pattern)
        {
            return Directory.GetFiles(FramesFolder, pattern)
                .Select(p => p.Replace('\\', '/'))
                .OrderBy(p => p)
                .ToList();
        }

        [MenuItem("Fighting Rivals/Configurar efecto de impacto")]
        public static void Setup()
        {
            var paths = FindFrames("Impacto_*.png");
            var blockPaths = FindFrames("ImpactoBloqueo_*.png");
            if (paths.Count == 0)
            {
                Debug.LogError("No hay cuadros Impacto_XX.png en " + FramesFolder);
                return;
            }

            foreach (var path in paths.Concat(blockPaths))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            var effect = AssetDatabase.LoadAssetAtPath<HitEffectData>(EffectPath);
            if (effect == null)
            {
                effect = ScriptableObject.CreateInstance<HitEffectData>();
                AssetDatabase.CreateAsset(effect, EffectPath);
            }

            effect.frames = paths.Select(path => AssetDatabase.LoadAssetAtPath<Sprite>(path)).ToArray();
            effect.blockFrames = blockPaths.Select(path => AssetDatabase.LoadAssetAtPath<Sprite>(path)).ToArray();
            // Los sprites ya traen su color (naranja = golpe, azul = bloqueo).
            effect.hitColor = Color.white;
            effect.blockColor = Color.white;
            effect.framesPerSecond = 21f;
            EditorUtility.SetDirty(effect);

            foreach (var prefabPath in PrefabPaths)
            {
                var root = PrefabUtility.LoadPrefabContents(prefabPath);
                var hitbox = root.GetComponentInChildren<AttackHitbox>(true);
                if (hitbox != null)
                {
                    hitbox.hitEffect = effect;
                    hitbox.showDebugHitbox = false;
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                }

                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Efecto de impacto configurado (" + paths.Count + " cuadros).");
        }
    }
}
