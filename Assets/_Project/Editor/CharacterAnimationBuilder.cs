using System.Collections.Generic;
using System.IO;
using System.Linq;
using FightingRivals.Characters;
using FightingRivals.Data;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace FightingRivals.EditorTools
{
    // Ventana: Fighting Rivals > Sprites en combate...
    //
    // 1. Lee las carpetas de frames de Art/Characters/<Personaje>/<Animación>/ (Idle_00.png, Idle_01.png...).
    // 2. Crea un AnimationClip por estado y un Animator Controller por personaje
    //    en Art/Characters/<Personaje>/Animaciones/.
    // 3. Asigna el personaje elegido al prefab del Jugador y al del CPU
    //    (Animator en el objeto "Visual", escala y efectos provisionales apagados).
    //
    // El Animator usa los parámetros que ya envía FighterVisual (State, AttackType, Attack).
    public class CharacterAnimationBuilder : EditorWindow
    {
        private const string CharactersFolder = "Assets/_Project/Art/Characters";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Characters/PlayerFighter.prefab";
        private const string CPUPrefabPath = "Assets/_Project/Prefabs/Characters/CPUFighter.prefab";
        private const string LightAttackPath = "Assets/_Project/Data/Combat/LightAttack.asset";
        private const string HeavyAttackPath = "Assets/_Project/Data/Combat/HeavyAttack.asset";

        // Altura que debe medir el personaje en pantalla (unidades del mundo; la cámara ve 10.8 de alto).
        // Todos los personajes se escalan para medir lo mismo, sin importar el tamaño de su lienzo.
        private const float CharacterHeight = 3.8f;

        // Caja de colisión del luchador acorde a ese tamaño.
        private static readonly Vector2 BodySize = new Vector2(1.4f, 3.4f);

        private const float PixelsPerUnit = 100f;

        // Qué carpeta se usa como ataque ligero y pesado en cada personaje.
        private class CharacterConfig
        {
            public string name;
            public string lightAttack;
            public string heavyAttack;

            public CharacterConfig(string name, string lightAttack, string heavyAttack)
            {
                this.name = name;
                this.lightAttack = lightAttack;
                this.heavyAttack = heavyAttack;
            }
        }

        private static readonly CharacterConfig[] Characters =
        {
            new CharacterConfig("Leo", "Punetazo", "Guitarrazo"),
            new CharacterConfig("Alex", "PalmaDeFuego", "PatadaCarmesi"),
            new CharacterConfig("Elias", "PunetazoSalvaje", "Empujon"),
            new CharacterConfig("Oscar", "Zarpazo", "Latigo"),
            new CharacterConfig("Panchito", "Punetazo", "Tornado"),
            new CharacterConfig("Pedro", "Punetazo", "Botellazo"),
        };

        private int playerIndex = 0;
        private int cpuIndex = 1;

        [MenuItem("Fighting Rivals/Sprites en combate...")]
        public static void Open()
        {
            GetWindow<CharacterAnimationBuilder>("Sprites en combate");
        }

        private void OnGUI()
        {
            var names = Characters.Select(c => c.name).ToArray();

            EditorGUILayout.LabelField("Elige qué personaje usa cada luchador", EditorStyles.boldLabel);
            playerIndex = EditorGUILayout.Popup("Jugador", playerIndex, names);
            cpuIndex = EditorGUILayout.Popup("CPU", cpuIndex, names);

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "Esto modifica PlayerFighter.prefab y CPUFighter.prefab. Avisa al equipo antes de subirlo.",
                MessageType.Info);

            if (GUILayout.Button("Generar animaciones y asignar"))
            {
                Apply(Characters[playerIndex], Characters[cpuIndex]);
            }
        }

        private static void Apply(CharacterConfig player, CharacterConfig cpu)
        {
            var playerController = BuildController(player);
            var cpuController = player == cpu ? playerController : BuildController(cpu);

            if (playerController == null || cpuController == null)
            {
                return;
            }

            AssignToPrefab(PlayerPrefabPath, playerController, MeasureIdleHeight(player));
            AssignToPrefab(CPUPrefabPath, cpuController, MeasureIdleHeight(cpu));

            AssetDatabase.SaveAssets();
            Debug.Log("Sprites en combate: Jugador = " + player.name + ", CPU = " + cpu.name + ".");
        }

        // ---------- Animaciones ----------

        private static AnimatorController BuildController(CharacterConfig character)
        {
            var root = CharactersFolder + "/" + character.name;
            var outFolder = root + "/Animaciones";
            if (!AssetDatabase.IsValidFolder(outFolder))
            {
                AssetDatabase.CreateFolder(root, "Animaciones");
            }

            var lightData = AssetDatabase.LoadAssetAtPath<AttackData>(LightAttackPath);
            var heavyData = AssetDatabase.LoadAssetAtPath<AttackData>(HeavyAttackPath);
            // La animación del ataque dura solo el arranque + golpe + un poco de recuperación;
            // el resto de la recuperación se queda en el último cuadro. Así se ve más rápida
            // sin cambiar los tiempos del combate (AttackData).
            var lightDuration = lightData != null ? GetAnimationDuration(lightData) : 0.26f;
            var heavyDuration = heavyData != null ? GetAnimationDuration(heavyData) : 0.5f;

            // Clips: carpeta, ¿se repite?, cuadros por segundo (o duración total para ataques).
            var idle = BuildClip(root, "Idle", outFolder, true, 6f);
            var walk = BuildClip(root, "Caminar", outFolder, true, 10f);
            var jump = BuildClip(root, "Saltar", outFolder, false, 10f);
            var block = BuildClip(root, "Bloquear", outFolder, false, 16f);
            var hit = BuildClip(root, "RecibirGolpe", outFolder, false, 14f);
            var ko = BuildClip(root, "KO", outFolder, false, 8f);
            var light = BuildClipWithDuration(root, character.lightAttack, outFolder, lightDuration);
            var heavy = BuildClipWithDuration(root, character.heavyAttack, outFolder, heavyDuration);

            if (idle == null)
            {
                Debug.LogError(character.name + ": falta la carpeta Idle con frames.");
                return null;
            }

            var controllerPath = outFolder + "/" + character.name + ".controller";
            AssetDatabase.DeleteAsset(controllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("State", AnimatorControllerParameterType.Int);
            controller.AddParameter("AttackType", AnimatorControllerParameterType.Int);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

            var machine = controller.layers[0].stateMachine;
            var idleState = machine.AddState("Idle");
            idleState.motion = idle;
            machine.defaultState = idleState;

            // Cada estado del luchador (FighterState) entra desde "Any State".
            AddStateTransition(machine, idleState, FighterState.Idle);
            AddStateTransition(machine, AddState(machine, "Caminar", walk ?? idle), FighterState.Moving);
            AddStateTransition(machine, AddState(machine, "Saltar", jump ?? idle), FighterState.Jumping);
            AddStateTransition(machine, AddState(machine, "Bloquear", block ?? idle), FighterState.Blocking);
            AddStateTransition(machine, AddState(machine, "RecibirGolpe", hit ?? idle), FighterState.Hitstun);
            AddStateTransition(machine, AddState(machine, "KO", ko ?? idle), FighterState.KO);

            // Los ataques entran con el trigger "Attack" para poder repetir el mismo ataque seguido.
            AddAttackTransition(machine, AddState(machine, "AtaqueLigero", light ?? idle), 1);
            AddAttackTransition(machine, AddState(machine, "AtaquePesado", heavy ?? idle), 2);

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimatorState AddState(AnimatorStateMachine machine, string name, Motion motion)
        {
            var state = machine.AddState(name);
            state.motion = motion;
            return state;
        }

        private static void AddStateTransition(AnimatorStateMachine machine, AnimatorState state, FighterState fighterState)
        {
            var transition = machine.AddAnyStateTransition(state);
            transition.AddCondition(AnimatorConditionMode.Equals, (int)fighterState, "State");
            transition.hasExitTime = false;
            transition.duration = 0f;
            transition.canTransitionToSelf = false;
        }

        private static void AddAttackTransition(AnimatorStateMachine machine, AnimatorState state, int attackType)
        {
            var transition = machine.AddAnyStateTransition(state);
            transition.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            transition.AddCondition(AnimatorConditionMode.Equals, attackType, "AttackType");
            transition.hasExitTime = false;
            transition.duration = 0f;
            transition.canTransitionToSelf = true;
        }

        // Fracción de la recuperación que todavía se anima (0 = el clip acaba justo al terminar el golpe).
        private const float AnimatedRecoveryFraction = 0.4f;

        private static float GetAnimationDuration(AttackData attack)
        {
            return attack.startup + attack.active + attack.recovery * AnimatedRecoveryFraction;
        }

        private static AnimationClip BuildClipWithDuration(string root, string folder, string outFolder, float duration)
        {
            var count = LoadFrames(root + "/" + folder).Count;
            if (count == 0)
            {
                return null;
            }

            return BuildClip(root, folder, outFolder, false, count / Mathf.Max(0.05f, duration));
        }

        private static AnimationClip BuildClip(string root, string folder, string outFolder, bool loop, float framesPerSecond)
        {
            var frames = LoadFrames(root + "/" + folder);
            if (frames.Count == 0)
            {
                Debug.LogWarning(root + "/" + folder + ": no hay frames; se usará Idle.");
                return null;
            }

            var clip = new AnimationClip { frameRate = 60f };
            var frameTime = 1f / framesPerSecond;
            var keys = new ObjectReferenceKeyframe[frames.Count + 1];
            for (var i = 0; i < frames.Count; i++)
            {
                keys[i] = new ObjectReferenceKeyframe { time = i * frameTime, value = frames[i] };
            }

            // Repite el último cuadro al final para que también dure su tiempo completo.
            keys[frames.Count] = new ObjectReferenceKeyframe { time = frames.Count * frameTime, value = frames[frames.Count - 1] };

            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            var clipPath = outFolder + "/" + folder + ".anim";
            AssetDatabase.DeleteAsset(clipPath);
            AssetDatabase.CreateAsset(clip, clipPath);
            return clip;
        }

        private static List<Sprite> LoadFrames(string folder)
        {
            var sprites = new List<Sprite>();
            if (!AssetDatabase.IsValidFolder(folder))
            {
                return sprites;
            }

            var paths = Directory.GetFiles(folder, "*.png")
                .Select(p => p.Replace('\\', '/'))
                .OrderBy(p => p)
                .ToList();

            SetFeetPivot(paths);

            foreach (var path in paths)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null)
                {
                    sprites.Add(sprite);
                }
            }

            return sprites;
        }

        // ---------- Pivote en los pies ----------

        // Los lienzos cambian de tamaño entre animaciones. Si el pivote queda en el centro,
        // el personaje "brinca" al cambiar de animación. Por eso ponemos el pivote en los pies:
        // la fila más baja con pixeles en toda la carpeta, y en X el centro de esos pies.
        private static void SetFeetPivot(List<string> paths)
        {
            if (paths.Count == 0)
            {
                return;
            }

            var bottom = int.MaxValue;
            Texture2D first = null;
            foreach (var path in paths)
            {
                var texture = LoadReadable(path);
                var bounds = OpaqueBounds(texture);
                if (bounds.height > 0)
                {
                    bottom = Mathf.Min(bottom, bounds.yMin);
                }

                if (first == null)
                {
                    first = texture;
                }
                else
                {
                    DestroyImmediate(texture);
                }
            }

            if (bottom == int.MaxValue)
            {
                DestroyImmediate(first);
                return;
            }

            var feetX = FeetCenterX(first, bottom);
            var pivot = new Vector2(feetX / first.width, bottom / (float)first.height);
            DestroyImmediate(first);

            foreach (var path in paths)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                if (settings.spriteAlignment == (int)SpriteAlignment.Custom &&
                    Vector2.Distance(settings.spritePivot, pivot) < 0.001f)
                {
                    continue;
                }

                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        // Altura en pixeles del personaje en su primer frame de Idle.
        private static float MeasureIdleHeight(CharacterConfig character)
        {
            var folder = CharactersFolder + "/" + character.name + "/Idle";
            var path = Directory.GetFiles(folder, "*.png").OrderBy(p => p).FirstOrDefault();
            if (path == null)
            {
                return 120f;
            }

            var texture = LoadReadable(path.Replace('\\', '/'));
            var height = OpaqueBounds(texture).height;
            DestroyImmediate(texture);
            return Mathf.Max(1, height);
        }

        // Carga el PNG directamente del disco (no hace falta marcar "Read/Write" en el import).
        private static Texture2D LoadReadable(string path)
        {
            var texture = new Texture2D(2, 2);
            texture.LoadImage(File.ReadAllBytes(path));
            return texture;
        }

        // Rectángulo con pixeles visibles (en coordenadas de textura: y = 0 es abajo).
        private static RectInt OpaqueBounds(Texture2D texture)
        {
            var pixels = texture.GetPixels32();
            int minX = texture.width, minY = texture.height, maxX = -1, maxY = -1;
            for (var y = 0; y < texture.height; y++)
            {
                for (var x = 0; x < texture.width; x++)
                {
                    if (pixels[y * texture.width + x].a > 20)
                    {
                        minX = Mathf.Min(minX, x);
                        maxX = Mathf.Max(maxX, x);
                        minY = Mathf.Min(minY, y);
                        maxY = Mathf.Max(maxY, y);
                    }
                }
            }

            return maxX < 0 ? new RectInt(0, 0, 0, 0) : new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        // Centro horizontal de los pixeles cercanos a los pies (las 12 filas de abajo).
        private static float FeetCenterX(Texture2D texture, int bottom)
        {
            var pixels = texture.GetPixels32();
            int minX = texture.width, maxX = -1;
            var top = Mathf.Min(texture.height, bottom + 12);
            for (var y = bottom; y < top; y++)
            {
                for (var x = 0; x < texture.width; x++)
                {
                    if (pixels[y * texture.width + x].a > 20)
                    {
                        minX = Mathf.Min(minX, x);
                        maxX = Mathf.Max(maxX, x);
                    }
                }
            }

            return maxX < 0 ? texture.width * 0.5f : (minX + maxX + 1) * 0.5f;
        }

        // ---------- Prefabs ----------

        private static void AssignToPrefab(string prefabPath, AnimatorController controller, float idleHeightPixels)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            var visual = root.GetComponentInChildren<FighterVisual>(true);
            if (visual == null)
            {
                Debug.LogError(prefabPath + ": no tiene objeto Visual con FighterVisual.");
                PrefabUtility.UnloadPrefabContents(root);
                return;
            }

            var animator = visual.GetComponent<Animator>();
            if (animator == null)
            {
                animator = visual.gameObject.AddComponent<Animator>();
            }

            animator.runtimeAnimatorController = controller;
            visual.animator = animator;
            visual.usePlaceholderEffects = false;
            // Escala para que el personaje mida CharacterHeight, y pies en la base de la caja.
            var scale = CharacterHeight / (idleHeightPixels / PixelsPerUnit);
            visual.transform.localScale = new Vector3(scale, scale, 1f);
            visual.transform.localPosition = new Vector3(0f, -BodySize.y * 0.5f, 0f);
            visual.transform.localRotation = Quaternion.identity;

            var body = root.GetComponent<BoxCollider2D>();
            if (body != null)
            {
                body.size = BodySize;
                body.offset = Vector2.zero;
            }

            var spriteRenderer = visual.GetComponent<SpriteRenderer>();
            spriteRenderer.color = Color.white;
            spriteRenderer.drawMode = SpriteDrawMode.Simple;

            // Primer frame de Idle para que se vea bien también fuera de Play.
            var idleClip = controller.animationClips.FirstOrDefault(c => c.name == "Idle");
            if (idleClip != null)
            {
                var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
                var keys = AnimationUtility.GetObjectReferenceCurve(idleClip, binding);
                if (keys != null && keys.Length > 0)
                {
                    spriteRenderer.sprite = keys[0].value as Sprite;
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
