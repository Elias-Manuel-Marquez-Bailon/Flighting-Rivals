using System.Collections.Generic;
using System.Linq;
using FightingRivals.Arena;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FightingRivals.EditorTools
{
    // Coloca uno de los fondos animados en FightScene sin regenerar la escena.
    // Oculta los rectángulos provisionales de la arena (el collider del piso se conserva).
    // Menú: Fighting Rivals > Fondos > (nombre del escenario).
    public static class StageBackgroundInstaller
    {
        private const string ScenePath = "Assets/_Project/Scenes/FightScene.unity";
        private const string FondosPath = "Assets/_Project/Art/Fondos/";
        private const int FrameCount = 8;
        private const float CameraWidth = 19.2f;  // orthographicSize 5.4 en 16:9
        private const float CameraHeight = 10.8f;

        private static readonly string[] PlaceholderNames = { "Background", "Chalkboard", "LeftWindow", "RightWindow", "Floor" };

        [MenuItem("Fighting Rivals/Fondos/Jardín Fuente")]
        public static void InstallJardinFuente() => Install("JardinFuente/fondo_jardin_fuente_anim_sheet.png");

        [MenuItem("Fighting Rivals/Fondos/Pasillo")]
        public static void InstallPasillo() => Install("Pasillo/fondo_pasillo_anim_sheet.png");

        [MenuItem("Fighting Rivals/Fondos/Andador")]
        public static void InstallAndador() => Install("Andador/fondo_andador_anim_sheet.png");

        [MenuItem("Fighting Rivals/Fondos/Estacionamiento")]
        public static void InstallEstacionamiento() => Install("Estacionamiento/fondo_estacionamiento_anim_sheet.png");

        [MenuItem("Fighting Rivals/Fondos/Canchas")]
        public static void InstallCanchas() => Install("Canchas/fondo_canchas_anim_sheet.png");

        [MenuItem("Fighting Rivals/Fondos/Entrada de noche")]
        public static void InstallEntradaNoche() => Install("EntradaNoche/fondo_entrada_noche_anim_sheet.png");

        public const string StagesDataPath = "Assets/_Project/Data/Stages/";

        // Nombre del archivo de datos -> (nombre visible, hoja del fondo).
        public static readonly string[,] Stages =
        {
            { "JardinFuente", "Jardín de la fuente", "JardinFuente/fondo_jardin_fuente_anim_sheet.png" },
            { "Pasillo", "Pasillo", "Pasillo/fondo_pasillo_anim_sheet.png" },
            { "Andador", "Andador", "Andador/fondo_andador_anim_sheet.png" },
            { "Estacionamiento", "Estacionamiento", "Estacionamiento/fondo_estacionamiento_anim_sheet.png" },
            { "Canchas", "Canchas", "Canchas/fondo_canchas_anim_sheet.png" },
            { "EntradaNoche", "Entrada de noche", "EntradaNoche/fondo_entrada_noche_anim_sheet.png" },
        };

        // Crea (o actualiza) un StageData por escenario en Data/Stages/, para que el mapa
        // pueda elegir el fondo de cada pelea sin tocar FightScene.
        [MenuItem("Fighting Rivals/Fondos/Crear datos de escenarios")]
        public static void CreateStageAssets()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Data/Stages"))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Data", "Stages");
            }

            for (int i = 0; i < Stages.GetLength(0); i++)
            {
                string path = StagesDataPath + Stages[i, 0] + ".asset";
                Sprite[] frames = ImportSheet(FondosPath + Stages[i, 2]);
                if (frames.Length != FrameCount)
                {
                    Debug.LogError("No se pudieron cortar los cuadros del fondo: " + Stages[i, 2]);
                    continue;
                }

                var stage = AssetDatabase.LoadAssetAtPath<Data.StageData>(path);
                if (stage == null)
                {
                    stage = ScriptableObject.CreateInstance<Data.StageData>();
                    AssetDatabase.CreateAsset(stage, path);
                }

                stage.displayName = Stages[i, 1];
                stage.frames = frames;
                stage.framesPerSecond = 8f;
                EditorUtility.SetDirty(stage);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Datos de escenarios creados en " + StagesDataPath);
        }

        public static Data.StageData LoadStage(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Data.StageData>(StagesDataPath + fileName + ".asset");
        }

        private static void Install(string relativeSheetPath)
        {
            string sheetPath = FondosPath + relativeSheetPath;
            Sprite[] frames = ImportSheet(sheetPath);
            if (frames.Length != FrameCount)
            {
                Debug.LogError("No se pudieron cortar los cuadros del fondo: " + sheetPath);
                return;
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var arena = Object.FindAnyObjectByType<ArenaBounds>();
            if (arena == null)
            {
                Debug.LogError("No se encontró el objeto Arena en FightScene.");
                return;
            }

            foreach (string name in PlaceholderNames)
            {
                var child = arena.transform.Find(name);
                if (child != null && child.TryGetComponent(out SpriteRenderer placeholder))
                {
                    placeholder.enabled = false;
                }
            }

            var existing = arena.transform.Find("StageBackground");
            var stage = existing != null ? existing.gameObject : new GameObject("StageBackground");
            stage.transform.SetParent(arena.transform, false);
            stage.transform.position = Vector3.zero;

            var renderer = stage.GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = stage.AddComponent<SpriteRenderer>();
            renderer.sprite = frames[0];
            renderer.sortingOrder = -30;

            var animator = stage.GetComponent<StageBackgroundAnimator>();
            if (animator == null) animator = stage.AddComponent<StageBackgroundAnimator>();
            animator.frames = frames;
            animator.framesPerSecond = 8f;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Fondo colocado en FightScene: " + relativeSheetPath);
        }

        // Configura la textura como pixel art (sin suavizado) y la corta en 8 cuadros.
        private static Sprite[] ImportSheet(string sheetPath)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(sheetPath);
            if (importer == null)
            {
                return new Sprite[0];
            }

            // Se usa el tamaño original del PNG: la tira de 8 cuadros puede medir más de 2048 px
            // y Unity la achicaría, desalineando los cuadros (el fondo parecería deslizarse).
            importer.GetSourceTextureWidthAndHeight(out int sourceWidth, out int sourceHeight);
            int frameWidth = sourceWidth / FrameCount;
            int frameHeight = sourceHeight;

            importer.maxTextureSize = 4096;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            // El fondo cubre toda la cámara: se usa la escala más grande entre ancho y alto
            // (lo que sobre se recorta por los lados o arriba/abajo).
            importer.spritePixelsPerUnit = Mathf.Min(frameWidth / CameraWidth, frameHeight / CameraHeight);

            string baseName = System.IO.Path.GetFileNameWithoutExtension(sheetPath);
            var rects = new List<SpriteMetaData>();
            for (int i = 0; i < FrameCount; i++)
            {
                rects.Add(new SpriteMetaData
                {
                    name = baseName + "_" + i,
                    rect = new Rect(i * frameWidth, 0, frameWidth, frameHeight),
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f)
                });
            }
#pragma warning disable 618
            importer.spritesheet = rects.ToArray();
#pragma warning restore 618
            importer.SaveAndReimport();

            return AssetDatabase.LoadAllAssetsAtPath(sheetPath)
                .OfType<Sprite>()
                .OrderBy(s => s.name.Length).ThenBy(s => s.name)
                .ToArray();
        }
    }
}
