using System.Collections.Generic;
using FightingRivals.Core;
using FightingRivals.Data;
using FightingRivals.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace FightingRivals.EditorTools
{
    // Construye la escena MapScene (mapa del campus del modo historia).
    // Solo crea/sobrescribe MapScene.unity; no toca MainMenu ni FightScene.
    // Menú: Fighting Rivals > Construir escena del mapa.
    public static partial class GameSceneBuilder
    {
        public const string MapScenePath = "Assets/_Project/Scenes/MapScene.unity";
        public const string MapImagePath = "Assets/_Project/Art/UI/Mapa/MapaCampus.png";

        // Puntos del mapa en orden de juego: nombre, escenario (Data/Stages) y posición
        // en el Canvas de 1920x1080 (0,0 = centro). Ajusta aquí si mueves un punto.
        private static readonly (string place, string stage, Vector2 position)[] MapNodes =
        {
            ("Jardín de la fuente", "JardinFuente", new Vector2(68f, -157f)),
            ("Pasillo de docencia", "Pasillo", new Vector2(-133f, 257f)),
            ("Andador", "Andador", new Vector2(-195f, 394f)),
            ("Estacionamiento", "Estacionamiento", new Vector2(160f, 388f)),
            ("Canchas", "Canchas", new Vector2(-541f, 76f)),
            ("Entrada (de noche)", "EntradaNoche", new Vector2(63f, -375f)),
        };

        [MenuItem("Fighting Rivals/Construir escena del mapa")]
        public static void BuildMapScene()
        {
            StageBackgroundInstaller.CreateStageAssets();

            var roster = AssetDatabase.LoadAssetAtPath<CharacterRoster>(CharacterAnimationBuilder.RosterPath);
            if (roster == null)
            {
                Debug.LogError("Falta CharacterRoster. Usa primero 'Sprites en combate...'.");
                return;
            }

            var mapSprite = ImportMapSprite();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            var canvas = CreateCanvas();
            CreateEventSystem();

            var mapImage = CreateImage("MapImage", canvas.transform, Color.white);
            mapImage.sprite = mapSprite;
            Stretch(mapImage.rectTransform);

            // Barra superior: título y selector de personaje provisional.
            var topBar = CreateImage("TopBar", canvas.transform, PanelColor);
            Place(topBar.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 100f));

            var title = CreateText("Title", topBar.transform, "MAPA DEL CAMPUS", 48, TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            Place(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(700f, 80f));

            var characterLabel = CreateText("CharacterLabel", topBar.transform, "Personaje:", 30, MutedColor, TextAnchor.MiddleRight);
            Place(characterLabel.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-520f, 0f), new Vector2(220f, 60f));

            var previousButton = CreateButton("PreviousCharacterButton", topBar.transform, "<", 36);
            Place(previousButton.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-430f, 0f), new Vector2(70f, 70f));

            var characterText = CreateText("CharacterName", topBar.transform, "Alex", 36, TextColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(characterText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-130f, 0f), new Vector2(290f, 70f));

            var nextButton = CreateButton("NextCharacterButton", topBar.transform, ">", 36);
            Place(nextButton.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(70f, 70f));

            // Barra inferior: info del punto, volver y reiniciar progreso.
            var bottomBar = CreateImage("BottomBar", canvas.transform, PanelColor);
            Place(bottomBar.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 100f));

            var backButton = CreateButton("BackButton", bottomBar.transform, "VOLVER", 28);
            Place(backButton.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(220f, 70f));

            var infoText = CreateText("InfoText", bottomBar.transform, "Elige un punto del campus", 30, TextColor, TextAnchor.MiddleCenter);
            Place(infoText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300f, 80f));

            var resetButton = CreateButton("ResetProgressButton", bottomBar.transform, "REINICIAR", 24);
            Place(resetButton.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30f, 0f), new Vector2(220f, 70f));

            var systems = new GameObject("GameSystems");
            var gameManager = systems.AddComponent<GameManager>();
            var map = systems.AddComponent<CampusMapController>();
            map.gameManager = gameManager;
            map.roster = roster;
            map.characterText = characterText;
            map.infoText = infoText;

            // Puntos del mapa.
            var nodesParent = CreateRect("Nodes", canvas.transform);
            Stretch(nodesParent);
            var nodes = new List<CampusMapController.MapNode>();
            for (int i = 0; i < MapNodes.Length; i++)
            {
                var button = CreateButton("Node" + (i + 1), nodesParent, (i + 1).ToString(), 30);
                Place(button.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), MapNodes[i].position, new Vector2(90f, 90f));
                var outline = button.gameObject.AddComponent<Outline>();
                outline.effectColor = Color.black;
                outline.effectDistance = new Vector2(4f, -4f);

                UnityEventTools.AddIntPersistentListener(button.onClick, map.PlayNode, i);

                nodes.Add(new CampusMapController.MapNode
                {
                    placeName = MapNodes[i].place,
                    stage = StageBackgroundInstaller.LoadStage(MapNodes[i].stage),
                    button = button,
                    label = button.GetComponentInChildren<Text>()
                });
            }

            map.nodes = nodes.ToArray();

            UnityEventTools.AddPersistentListener(previousButton.onClick, map.PreviousCharacter);
            UnityEventTools.AddPersistentListener(nextButton.onClick, map.NextCharacter);
            UnityEventTools.AddPersistentListener(backButton.onClick, map.BackToMenu);
            UnityEventTools.AddPersistentListener(resetButton.onClick, map.ResetProgress);

            EditorSceneManager.SaveScene(scene, MapScenePath);
            EnsureMapInBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("Escena del mapa construida: " + MapScenePath);
        }

        // Agrega MapScene como tercera escena de Build Settings (después de MainMenu y FightScene).
        private static void EnsureMapInBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == MapScenePath))
            {
                return;
            }

            scenes.Add(new EditorBuildSettingsScene(MapScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static Sprite ImportMapSprite()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(MapImagePath);
            if (importer == null)
            {
                Debug.LogError("No se encontró la imagen del mapa: " + MapImagePath);
                return null;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(MapImagePath);
        }
    }
}
