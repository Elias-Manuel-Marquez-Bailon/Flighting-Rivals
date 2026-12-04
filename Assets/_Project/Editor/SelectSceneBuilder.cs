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
    // Construye la escena SelectScene (selección de personaje).
    // Solo crea/sobrescribe SelectScene.unity; no toca las demás escenas.
    // También llena las habilidades de cada personaje si todavía no tienen.
    // Menú: Fighting Rivals > Construir escena de selección.
    public static partial class GameSceneBuilder
    {
        public const string SelectScenePath = "Assets/_Project/Scenes/SelectScene.unity";

        private static readonly Color SelectBackgroundColor = new Color(0.78f, 0.81f, 0.86f, 1f);
        private static readonly Color SelectPanelColor = new Color(0f, 0.6f, 0.72f, 1f);

        // Habilidades por personaje: (nombre, tipo), tomadas de las fichas en Docs/Personajes/.
        // Esta tabla manda: cada vez que se construye la escena se vuelven a escribir.
        private static readonly Dictionary<string, (string, string)[]> DefaultAbilities = new Dictionary<string, (string, string)[]>
        {
            { "Alex", new[] { ("Palma de fuego", "Ataque ligero"), ("Patada carmesí", "Ataque pesado"), ("Bloqueo", "Bloqueo"), ("Guardia del dragón", "Especial"), ("Dragón carmesí", "Súper") } },
            { "Elias", new[] { ("Puñetazo salvaje", "Ataque ligero"), ("Empujón a dos manos", "Ataque pesado"), ("Bloqueo", "Bloqueo"), ("Blink trasero", "Especial"), ("Sobredosis de Temp V", "Súper") } },
            { "Leo", new[] { ("Puñetazo", "Ataque ligero"), ("Guitarrazo", "Ataque pesado"), ("Bloqueo", "Bloqueo"), ("Onda acústica", "Especial"), ("Concierto final", "Súper") } },
            { "Oscar", new[] { ("Zarpazo", "Ataque ligero"), ("Látigo de biomasa", "Ataque pesado"), ("Bloqueo", "Bloqueo"), ("Tentáculo atractor", "Especial"), ("Frenesí simbiótico", "Súper") } },
            { "Panchito", new[] { ("Puñetazo", "Ataque ligero"), ("Demoledor", "Ataque pesado"), ("Bloqueo", "Bloqueo"), ("Tornado", "Especial"), ("Demolición", "Súper") } },
            { "Pedro", new[] { ("Puñetazo", "Ataque ligero"), ("Botellazo", "Ataque pesado"), ("Bloqueo", "Bloqueo"), ("Embestida en moto", "Especial"), ("Aliento de dragón", "Súper") } },
        };

        [MenuItem("Fighting Rivals/Construir escena de selección")]
        public static void BuildSelectScene()
        {
            var roster = AssetDatabase.LoadAssetAtPath<CharacterRoster>(CharacterAnimationBuilder.RosterPath);
            if (roster == null)
            {
                Debug.LogError("Falta CharacterRoster. Usa primero 'Sprites en combate...'.");
                return;
            }

            FillDefaultAbilities(roster);
            FillPortraitData(roster);
            FillAbilityIcons(roster);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            var canvas = CreateCanvas();
            CreateEventSystem();

            // Fondo: por ahora un color; luego se puede poner una imagen en "Background".
            var background = CreateImage("Background", canvas.transform, SelectBackgroundColor);
            Stretch(background.rectTransform);

            var title = CreateText("Title", canvas.transform, "ELIGE A TU PERSONAJE", 60, BackgroundColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1400f, 90f));

            // Retrato grande.
            var portraitPanel = CreateImage("PortraitPanel", canvas.transform, SelectPanelColor);
            Place(portraitPanel.rectTransform, Center, Center, Center, new Vector2(-490f, 30f), new Vector2(450f, 700f));

            var nameText = CreateText("CharacterName", portraitPanel.transform, "ALEX", 48, TextColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(nameText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(420f, 70f));

            var portraitArea = CreateRect("PortraitArea", portraitPanel.transform);
            Place(portraitArea, Center, Center, Center, new Vector2(0f, -45f), new Vector2(420f, 570f));
            var bigPortrait = CreateImage("Portrait", portraitArea, Color.white).gameObject.AddComponent<UIPortrait>();

            // Habilidades.
            var abilitiesPanel = CreateImage("AbilitiesPanel", canvas.transform, SelectPanelColor);
            Place(abilitiesPanel.rectTransform, Center, Center, Center, new Vector2(30f, 30f), new Vector2(480f, 700f));

            var abilitiesTitle = CreateText("Title", abilitiesPanel.transform, "HABILIDADES", 40, TextColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(abilitiesTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(440f, 60f));

            var rows = new List<CharacterSelectController.AbilityRow>();
            for (int i = 0; i < 5; i++)
            {
                float y = 210f - i * 115f;
                var icon = CreateImage("AbilityIcon" + (i + 1), abilitiesPanel.transform, Color.white);
                icon.preserveAspect = true;
                Place(icon.rectTransform, Center, Center, Center, new Vector2(-165f, y), new Vector2(90f, 90f));

                var abilityName = CreateText("AbilityName" + (i + 1), abilitiesPanel.transform, "Habilidad", 32, TextColor, TextAnchor.LowerLeft, FontStyle.Bold);
                Place(abilityName.rectTransform, Center, Center, new Vector2(0f, 0.5f), new Vector2(-100f, y + 18f), new Vector2(320f, 46f));

                var abilityType = CreateText("AbilityType" + (i + 1), abilitiesPanel.transform, "Tipo", 24, new Color(0.85f, 0.95f, 1f, 1f), TextAnchor.UpperLeft);
                Place(abilityType.rectTransform, Center, Center, new Vector2(0f, 0.5f), new Vector2(-100f, y - 22f), new Vector2(320f, 36f));

                rows.Add(new CharacterSelectController.AbilityRow { icon = icon, nameText = abilityName, typeText = abilityType });
            }

            // Cartas 2x3 + carta "?".
            var cardsParent = CreateRect("Cards", canvas.transform);
            Stretch(cardsParent);
            var cards = new List<Button>();
            var cardPortraits = new List<UIPortrait>();
            for (int i = 0; i < 6; i++)
            {
                var position = new Vector2(i % 2 == 0 ? 440f : 640f, 300f - (i / 2) * 200f);
                var card = CreateButton("Card" + (i + 1), cardsParent, "", 20);
                card.targetGraphic.color = SelectPanelColor;
                Place(card.GetComponent<RectTransform>(), Center, Center, Center, position, new Vector2(170f, 170f));

                var cardPortrait = CreateImage("Portrait", card.transform, Color.white).gameObject.AddComponent<UIPortrait>();
                cardPortrait.animate = false;
                cardPortrait.padding = 14f;

                cards.Add(card);
                cardPortraits.Add(cardPortrait);
            }

            var randomCard = CreateButton("RandomCard", cardsParent, "?", 110);
            randomCard.targetGraphic.color = SelectPanelColor;
            Place(randomCard.GetComponent<RectTransform>(), Center, Center, Center, new Vector2(440f, -300f), new Vector2(170f, 170f));

            var startButton = CreateButton("StartButton", canvas.transform, "COMENZAR", 36);
            Place(startButton.GetComponent<RectTransform>(), Center, Center, Center, new Vector2(30f, -420f), new Vector2(400f, 95f));

            var backButton = CreateButton("BackButton", canvas.transform, "VOLVER", 28);
            Place(backButton.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(220f, 75f));

            var systems = new GameObject("GameSystems");
            var gameManager = systems.AddComponent<GameManager>();
            var select = systems.AddComponent<CharacterSelectController>();
            select.gameManager = gameManager;
            select.roster = roster;
            select.characterCards = cards.ToArray();
            select.cardPortraits = cardPortraits.ToArray();
            select.randomCard = randomCard;
            select.startButton = startButton;
            select.bigPortrait = bigPortrait;
            select.nameText = nameText;
            select.abilityRows = rows.ToArray();

            for (int i = 0; i < cards.Count; i++)
            {
                UnityEventTools.AddIntPersistentListener(cards[i].onClick, select.PickCharacter, i);
            }

            UnityEventTools.AddPersistentListener(randomCard.onClick, select.PickRandom);
            UnityEventTools.AddPersistentListener(startButton.onClick, select.StartGame);
            UnityEventTools.AddPersistentListener(backButton.onClick, select.BackToMenu);

            EditorSceneManager.SaveScene(scene, SelectScenePath);
            EnsureMapInBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("Escena de selección construida: " + SelectScenePath);
        }

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        // Guarda en cada personaje sus cuadros de Idle y la parte visible (sin transparencia)
        // de todos esos cuadros juntos, para centrarlo y escalarlo igual en la selección.
        private static void FillPortraitData(CharacterRoster roster)
        {
            foreach (var character in roster.characters)
            {
                if (character == null)
                {
                    continue;
                }

                string folder = "Assets/_Project/Art/Characters/" + character.displayName + "/Idle";
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    continue;
                }

                var frames = new List<Sprite>();
                int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
                int width = 0, height = 0;
                foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (sprite == null)
                    {
                        continue;
                    }

                    frames.Add(sprite);

                    // Se lee el PNG original para no tener que marcar la textura como legible.
                    var texture = new Texture2D(2, 2);
                    texture.LoadImage(System.IO.File.ReadAllBytes(path));
                    width = texture.width;
                    height = texture.height;
                    var pixels = texture.GetPixels32();
                    for (int y = 0; y < height; y++)
                    {
                        for (int x = 0; x < width; x++)
                        {
                            if (pixels[y * width + x].a > 20)
                            {
                                minX = Mathf.Min(minX, x);
                                maxX = Mathf.Max(maxX, x);
                                minY = Mathf.Min(minY, y);
                                maxY = Mathf.Max(maxY, y);
                            }
                        }
                    }

                    Object.DestroyImmediate(texture);
                }

                frames.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                character.idleFrames = frames.ToArray();
                if (maxX >= 0)
                {
                    character.portraitBounds = new Rect(
                        (float)minX / width, (float)minY / height,
                        (float)(maxX - minX + 1) / width, (float)(maxY - minY + 1) / height);
                }

                EditorUtility.SetDirty(character);
            }
        }

        // Busca el ícono de cada habilidad en Art/UI/Habilidades/<Personaje>/<Habilidad>.png
        // (nombre sin acentos ni espacios: "Onda acústica" -> OndaAcustica.png). "Bloqueo" puede
        // estar una sola vez en Art/UI/Habilidades/Bloqueo.png para todos.
        private static void FillAbilityIcons(CharacterRoster roster)
        {
            const string folder = "Assets/_Project/Art/UI/Habilidades/";
            foreach (var character in roster.characters)
            {
                if (character == null || character.abilities == null)
                {
                    continue;
                }

                foreach (var ability in character.abilities)
                {
                    string file = ToFileName(ability.name);
                    var icon = LoadIcon(folder + character.displayName + "/" + file + ".png");
                    if (icon == null)
                    {
                        icon = LoadIcon(folder + file + ".png");
                    }

                    if (icon != null)
                    {
                        ability.icon = icon;
                    }
                }

                EditorUtility.SetDirty(character);
            }
        }

        private static Sprite LoadIcon(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return null;
            }

            if (importer.textureType != TextureImporterType.Sprite || importer.filterMode != FilterMode.Point)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static string ToFileName(string abilityName)
        {
            var result = new System.Text.StringBuilder();
            bool upperNext = true;
            foreach (char c in abilityName.Normalize(System.Text.NormalizationForm.FormD))
            {
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }

                if (c == ' ')
                {
                    upperNext = true;
                    continue;
                }

                result.Append(upperNext ? char.ToUpperInvariant(c) : c);
                upperNext = false;
            }

            return result.ToString();
        }

        // Escribe las habilidades de cada personaje según la tabla (los íconos se ponen después).
        private static void FillDefaultAbilities(CharacterRoster roster)
        {
            foreach (var character in roster.characters)
            {
                if (character == null)
                {
                    continue;
                }

                if (!DefaultAbilities.TryGetValue(character.displayName, out var list))
                {
                    continue;
                }

                var abilities = new Ability[list.Length];
                for (int i = 0; i < list.Length; i++)
                {
                    abilities[i] = new Ability { name = list[i].Item1, type = list[i].Item2 };
                }

                character.abilities = abilities;
                EditorUtility.SetDirty(character);
            }
        }
    }
}
