using System.Collections.Generic;
using System.IO;
using System.Linq;
using FightingRivals.Characters;
using FightingRivals.Core;
using FightingRivals.Data;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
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
    // 4. "Generar los 6 personajes" crea además un CharacterData por personaje en Data/Characters/
    //    y la lista CharacterRoster, que usa la pantalla de selección.
    // 5. "Probar pelea" abre FightScene con los personajes elegidos (sin tocar prefabs).
    //
    // El Animator usa los parámetros que ya envía FighterVisual (State, AttackType, Attack).
    public class CharacterAnimationBuilder : EditorWindow
    {
        private const string CharactersFolder = "Assets/_Project/Art/Characters";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Characters/PlayerFighter.prefab";
        private const string CPUPrefabPath = "Assets/_Project/Prefabs/Characters/CPUFighter.prefab";
        private const string LightAttackPath = "Assets/_Project/Data/Combat/LightAttack.asset";
        private const string HeavyAttackPath = "Assets/_Project/Data/Combat/HeavyAttack.asset";
        private const string CharacterDataFolder = "Assets/_Project/Data/Characters";
        public const string RosterPath = CharacterDataFolder + "/CharacterRoster.asset";
        private const string FightScenePath = "Assets/_Project/Scenes/FightScene.unity";
        private const string SpecialsFolder = "Assets/_Project/Data/Combat/Especiales";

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
            public float sizeMultiplier;   // 1 = altura normal; >1 personaje más grande (p. ej. tanque).
            // Velocidad de los sprites (1 = normal; >1 se ve más rápido). No cambia los tiempos del combate.
            public float lightAnimSpeed;
            public float heavyAnimSpeed;
            public float blockAnimSpeed;
            // Carpetas del especial y del súper (vacío = todavía no tiene).
            public string special;
            public float specialAnimSpeed = 1.3f;   // >1 = el especial se ve más rápido.
            public bool ownHeavy;
            public float specialLoopFps;
            public string counter;                  // Carpeta del contraataque (solo Alex).
            public int[] superFrameOrder;
            public float superAnimSpeed = 1f;       // >1 = el súper se ve más rápido.           // Orden propio de los cuadros del súper (repetir el puñetazo de Alex).            // >0 = el especial se repite en bucle a estos cuadros por segundo (Tornado).                   // true = tiene pesado propio (Data/Combat/Especiales/<Nombre>_Pesado).
            public string super;
            public bool isBoss;                     // true = jefe final: se genera, pero no sale en la selección.
            public bool ownLight;                   // true = ligero propio (Data/Combat/Especiales/<Nombre>_Ligero).
            public string extraSpecial;             // Carpeta del segundo especial (solo CPU; Sello del jefe).
            public int maxHealth;                   // Vida propia (0 = la normal).

            public CharacterConfig(string name, string lightAttack, string heavyAttack,
                float sizeMultiplier = 1f, float lightAnimSpeed = 1f, float heavyAnimSpeed = 1f, float blockAnimSpeed = 1f)
            {
                this.name = name;
                this.lightAttack = lightAttack;
                this.heavyAttack = heavyAttack;
                this.sizeMultiplier = sizeMultiplier;
                this.lightAnimSpeed = lightAnimSpeed;
                this.heavyAnimSpeed = heavyAnimSpeed;
                this.blockAnimSpeed = blockAnimSpeed;
            }
        }

        private static readonly CharacterConfig[] Characters =
        {
            new CharacterConfig("Leo", "Punetazo", "Guitarrazo", 1f, 1.25f, 1.25f, 1.25f) { super = "ConciertoFinal", special = "OndaAcustica" },
            new CharacterConfig("Alex", "PalmaDeFuego", "PatadaCarmesi", 1f, 1.25f, 1.25f, 1.25f)
                { super = "DragonCarmesi", superFrameOrder = new[] { 0, 2, 4, 5, 6, 5, 6, 5, 6, 5, 6, 5, 6, 5, 6, 7 }, special = "GuardiaDelDragon", counter = "Contraataque", specialAnimSpeed = 1f },
            //                   nombre      ligero             pesado       tamaño ligero pesado bloqueo
            new CharacterConfig("Elias", "PunetazoSalvaje", "Empujon", 1f, 1.25f, 1.25f, 1.25f)
                { super = "SuperGancho+SuperAereo+SuperRemate",
                  // 3 cuadros de salto (arranque), 9 invisible (los golpes), 5 de remate (recuperación).
                  superFrameOrder = new[] { 0, 1, 2, 3, 3, 3, 3, 3, 3, 3, 3, 3, 8, 9, 10, 11, 12 },
                  special = "Desaparecer+Reaparecer", specialAnimSpeed = 1f },
            // Oscar: el más agresivo, sobre todo el látigo del simbionte.
            new CharacterConfig("Oscar", "Zarpazo", "Latigo", 1f, 1.9f, 2.2f, 1.25f) { super = "SuperTransformacion+SuperLevantar+SuperAzoton", superAnimSpeed = 1.6f, special = "Tentaculo", ownHeavy = true },
            // Panchito: es el tanque, se ve más grande; la bola de metal (Tornado) más rápida.
            // Pesado = Demoledor (une las carpetas DemoledorAlzar y DemoledorAzote); especial = Tornado en bucle.
            new CharacterConfig("Panchito", "Punetazo", "DemoledorAlzar+DemoledorAzote", 1.15f, 1.25f, 1.25f, 1.25f)
                { super = "SuperAgachar+SuperCarrera+SuperAzote", superAnimSpeed = 1.8f, special = "Tornado", ownHeavy = true, specialLoopFps = 16f },
            new CharacterConfig("Pedro", "Punetazo", "Botellazo", 1f, 1.25f, 1.25f, 1.25f) { super = "SuperEncendedor+SuperEscupir", superAnimSpeed = 1.6f, special = "EmbestidaMoto", specialAnimSpeed = 1f },
            // El Sinodal (jefe final, solo CPU). Tamaño 1.3: su Idle mide también el martillo sobre el
            // hombro, así que sin compensar se vería más chico que los demás; así queda un poco más grande.
            // Vida 1500; ligero y pesado propios; especial = Lluvia de Exámenes; especial 2 (solo CPU) = Sello.
            new CharacterConfig("Sinodal", "Punetazo", "Gabinetazo", 1.3f, 1.25f, 1.25f, 1.25f)
                { isBoss = true, maxHealth = 1500, ownLight = true, ownHeavy = true, special = "LluviaDeExamenes",
                  specialAnimSpeed = 1f, extraSpecial = "SelloDeReprobado", super = "SuperCarga+SuperMartillazo" },
        };

        private int playerIndex = 0;
        private int cpuIndex = 1;
        private bool testCpuIdle = true;
        private bool testSlowMotion;
        private bool testFullSuper;
        private bool testCpuAggressive;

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

            if (GUILayout.Button("Generar animaciones y asignar a los prefabs"))
            {
                Apply(Characters[playerIndex], Characters[cpuIndex]);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Personajes para la selección", EditorStyles.boldLabel);
            if (GUILayout.Button("Generar los 6 personajes (animaciones + datos)"))
            {
                BuildAllCharacterData();
            }

            EditorGUILayout.LabelField("Modo prueba (solo para ver sprites)", EditorStyles.boldLabel);
            testCpuIdle = EditorGUILayout.Toggle("CPU quieto", testCpuIdle);
            testSlowMotion = EditorGUILayout.Toggle("Cámara lenta (x0.5)", testSlowMotion);
            testFullSuper = EditorGUILayout.Toggle("Súper siempre lleno", testFullSuper);
            testCpuAggressive = EditorGUILayout.Toggle("CPU ataca sin parar", testCpuAggressive);
            if (testCpuIdle && testCpuAggressive)
            {
                EditorGUILayout.HelpBox("Desmarca \"CPU quieto\" para que la CPU ataque.", MessageType.Warning);
            }

            if (GUILayout.Button("Probar pelea con Jugador y CPU elegidos"))
            {
                if (EditorApplication.isPlaying)
                {
                    EditorUtility.DisplayDialog("Probar pelea",
                        "Primero detén la pelea que está corriendo (botón Play) y vuelve a pulsar.", "OK");
                    return;
                }

                MatchSetup.TestCpuIdle = testCpuIdle;
                MatchSetup.TimeScale = testSlowMotion ? 0.5f : 1f;
                MatchSetup.TestFullSuper = testFullSuper;
                MatchSetup.TestCpuAggressive = testCpuAggressive;
                // Al salir de Play se apaga el modo prueba para que el juego normal no lo herede.
                EditorApplication.playModeStateChanged += ClearTestModeOnExit;
                TestFight(Characters[playerIndex], Characters[cpuIndex]);
            }
        }

        // Crea el Animator y el CharacterData de cada personaje, y la lista CharacterRoster.
        public static void BuildAllCharacterData()
        {
            var list = new List<CharacterData>();
            foreach (var character in Characters)
            {
                var data = BuildCharacterData(character);
                // El jefe tiene su CharacterData (para pelear contra él), pero no entra a la selección.
                if (data != null && !character.isBoss)
                {
                    list.Add(data);
                }
            }

            var roster = AssetDatabase.LoadAssetAtPath<CharacterRoster>(RosterPath);
            if (roster == null)
            {
                roster = CreateInstance<CharacterRoster>();
                AssetDatabase.CreateAsset(roster, RosterPath);
            }

            roster.characters = list.ToArray();
            EditorUtility.SetDirty(roster);
            AssetDatabase.SaveAssets();
            Debug.Log("Personajes generados: " + string.Join(", ", list.Select(c => c.displayName)) + ".");
        }

        private static CharacterData BuildCharacterData(CharacterConfig character)
        {
            var controller = BuildController(character);
            if (controller == null)
            {
                return null;
            }

            var path = CharacterDataFolder + "/" + character.name + ".asset";
            var data = AssetDatabase.LoadAssetAtPath<CharacterData>(path);
            if (data == null)
            {
                data = CreateInstance<CharacterData>();
                AssetDatabase.CreateAsset(data, path);
            }

            data.displayName = character.name;
            data.animator = controller;
            data.visualScale = GetVisualScale(character);
            data.idleSprite = GetFirstIdleSprite(controller);
            data.specialAttack = EnsureSpecialAttack(character);
            data.heavyAttack = EnsureOwnHeavyAttack(character);
            data.superAttack = EnsureSuperAttack(character);
            data.lightAttack = EnsureOwnLightAttack(character);
            data.extraSpecialAttack = EnsureExtraSpecialAttack(character);
            data.maxHealth = character.maxHealth;
            data.isBoss = character.isBoss;
            if (character.isBoss)
            {
                // Barra doble: la mitad de la vida es la fase 2 (más rápido y con rayos).
                data.phaseTwoHealth = character.maxHealth / 2;
                data.phaseTwoAuraFrames = LoadFrames(CharactersFolder + "/" + character.name + "/Efectos/Rayos", false).ToArray();
            }
            EditorUtility.SetDirty(data);
            return data;
        }

        // Entra a Play en FightScene con los personajes elegidos, como si vinieran de la selección.
        private static void TestFight(CharacterConfig player, CharacterConfig cpu)
        {
            var playerData = AssetDatabase.LoadAssetAtPath<CharacterData>(CharacterDataFolder + "/" + player.name + ".asset");
            var cpuData = AssetDatabase.LoadAssetAtPath<CharacterData>(CharacterDataFolder + "/" + cpu.name + ".asset");
            if (playerData == null || cpuData == null)
            {
                EditorUtility.DisplayDialog("Probar pelea", "Primero pulsa \"Generar los 6 personajes\".", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            // El proyecto no recarga el dominio al entrar a Play, así que estos valores se conservan.
            MatchSetup.PlayerCharacter = playerData;
            MatchSetup.CpuCharacter = cpuData;
            EditorSceneManager.OpenScene(FightScenePath);
            EditorApplication.isPlaying = true;
        }

        private static void ClearTestModeOnExit(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode)
            {
                MatchSetup.ClearTestMode();
                EditorApplication.playModeStateChanged -= ClearTestModeOnExit;
            }
        }

        private static Sprite GetFirstIdleSprite(AnimatorController controller)
        {
            var idleClip = controller.animationClips.FirstOrDefault(c => c.name == "Idle");
            if (idleClip == null)
            {
                return null;
            }

            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var keys = AnimationUtility.GetObjectReferenceCurve(idleClip, binding);
            return keys != null && keys.Length > 0 ? keys[0].value as Sprite : null;
        }

        private static void Apply(CharacterConfig player, CharacterConfig cpu)
        {
            var playerController = BuildController(player);
            var cpuController = player == cpu ? playerController : BuildController(cpu);

            if (playerController == null || cpuController == null)
            {
                return;
            }

            AssignToPrefab(PlayerPrefabPath, playerController, GetVisualScale(player));
            AssignToPrefab(CPUPrefabPath, cpuController, GetVisualScale(cpu));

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

            var lightData = EnsureOwnLightAttack(character) ?? AssetDatabase.LoadAssetAtPath<AttackData>(LightAttackPath);
            // Si el personaje tiene pesado propio (Oscar, Panchito) la animación usa sus tiempos.
            var heavyData = EnsureOwnHeavyAttack(character) ?? AssetDatabase.LoadAssetAtPath<AttackData>(HeavyAttackPath);
            // La animación del ataque dura solo el arranque + golpe + un poco de recuperación;
            // el resto de la recuperación se queda en el último cuadro. Así se ve más rápida
            // sin cambiar los tiempos del combate (AttackData).
            var lightDuration = (lightData != null ? GetAnimationDuration(lightData) : 0.26f) / character.lightAnimSpeed;
            var heavyDuration = (heavyData != null ? GetAnimationDuration(heavyData) : 0.5f) / character.heavyAnimSpeed;

            // Clips: carpeta, ¿se repite?, cuadros por segundo (o duración total para ataques).
            var idle = BuildClip(root, "Idle", outFolder, true, 6f);
            var walk = BuildClip(root, "Caminar", outFolder, true, 10f);
            var jump = BuildClip(root, "Saltar", outFolder, false, 10f);
            var block = BuildClip(root, "Bloquear", outFolder, false, 16f * character.blockAnimSpeed);
            var hit = BuildClip(root, "RecibirGolpe", outFolder, false, 14f);
            var ko = BuildClip(root, "KO", outFolder, false, 12f);
            var light = BuildClipWithDuration(root, character.lightAttack, outFolder, lightDuration);
            var heavy = BuildClipWithDuration(root, character.heavyAttack, outFolder, heavyDuration);

            AnimationClip special = null;
            var specialData = EnsureSpecialAttack(character);
            if (specialData != null)
            {
                // El especial se anima durante todo el ataque para que se vea bien el lanzamiento.
                special = character.specialLoopFps > 0f
                    ? BuildClip(root, character.special, outFolder, true, character.specialLoopFps)
                    : BuildClipWithDuration(root, character.special, outFolder, specialData.TotalDuration / character.specialAnimSpeed);
            }

            if (idle == null)
            {
                Debug.LogError(character.name + ": falta la carpeta Idle con frames.");
                return null;
            }

            var controllerPath = outFolder + "/" + character.name + ".controller";
            var controller = LoadOrCreateEmptyController(controllerPath);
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
            if (special != null)
            {
                AddAttackTransition(machine, AddState(machine, "Especial", special), 3);
            }

            var extraData = EnsureExtraSpecialAttack(character);
            if (extraData != null)
            {
                var extraClip = BuildClipWithDuration(root, character.extraSpecial, outFolder, extraData.TotalDuration);
                if (extraClip != null)
                {
                    AddAttackTransition(machine, AddState(machine, "Especial2", extraClip), 6);
                }
            }

            var superData = EnsureSuperAttack(character);
            if (superData != null)
            {
                var superClip = character.superFrameOrder != null
                    ? BuildClipInOrder(root, character.super, outFolder, character.superFrameOrder, superData.TotalDuration)
                    : BuildClipWithDuration(root, character.super, outFolder, superData.TotalDuration / character.superAnimSpeed);
                if (superClip != null)
                {
                    AddAttackTransition(machine, AddState(machine, "Super", superClip), 4);
                }
            }

            if (specialData != null && specialData.counterAttack != null && !string.IsNullOrEmpty(character.counter))
            {
                var counterClip = BuildClipWithDuration(root, character.counter, outFolder,
                    GetAnimationDuration(specialData.counterAttack));
                if (counterClip != null)
                {
                    AddAttackTransition(machine, AddState(machine, "Contraataque", counterClip), 5);
                }
            }

            EditorUtility.SetDirty(controller);
            return controller;
        }

        // ---------- Especiales ----------

        // Crea el AttackData del especial con los valores de la ficha (Docs/Personajes/Ficha_*.md §4)
        // solo si todavía no existe: si ya existe se respeta lo que se haya ajustado en el Inspector.
        // Los frames de la ficha están a 60 fps (14 f = 0.233 s).
        // Pesado propio: copia los tiempos del pesado común y cambia alcance y daño.
        // Igual que el especial, solo se crea si falta.
        private static AttackData EnsureOwnHeavyAttack(CharacterConfig character)
        {
            if (!character.ownHeavy)
            {
                return null;
            }

            if (!AssetDatabase.IsValidFolder(SpecialsFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Data/Combat", "Especiales");
            }

            var path = SpecialsFolder + "/" + character.name + "_Pesado.asset";
            var attack = AssetDatabase.LoadAssetAtPath<AttackData>(path);
            if (attack != null)
            {
                return attack;
            }

            var common = AssetDatabase.LoadAssetAtPath<AttackData>(HeavyAttackPath);
            attack = common != null ? Instantiate(common) : CreateInstance<AttackData>();
            switch (character.name)
            {
                case "Oscar":
                    // Látigo de biomasa: llega hasta la punta del dibujo (~5 u).
                    // De cerca pega fuerte (110) y en la punta poco (40).
                    attack.attackName = "Látigo de biomasa";
                    attack.damage = 110;
                    attack.farDamage = 40;
                    attack.fullDamageDistance = 2f;
                    attack.hitboxOffset = new Vector2(2.9f, 0.35f);
                    attack.hitboxSize = new Vector2(4.4f, 1.05f);
                    break;

                case "Panchito":
                    // Demoledor: alza la bola y la azota. Lento y castigable, pero con armadura de 1 golpe.
                    attack.attackName = "Demoledor";
                    attack.damage = 160;
                    attack.startup = 18f / 60f;
                    attack.active = 5f / 60f;
                    attack.recovery = 26f / 60f;
                    attack.hitboxOffset = new Vector2(2.0f, -0.3f);
                    attack.hitboxSize = new Vector2(2.6f, 2.0f);
                    attack.hitstun = 0.6f;
                    attack.blockstun = 0.3f;
                    attack.knockback = 7f;
                    attack.armorHits = 1;
                    break;

                case "Sinodal":
                    // Gabinetazo: barrido con el martillo-gabinete. Lento, pero aguanta 1 golpe (armadura).
                    attack.attackName = "Gabinetazo";
                    attack.damage = 140;
                    attack.startup = 16f / 60f;
                    attack.active = 4f / 60f;
                    attack.recovery = 20f / 60f;
                    attack.hitboxOffset = new Vector2(2.1f, 0.2f);
                    attack.hitboxSize = new Vector2(2.6f, 1.4f);
                    attack.hitstun = 0.5f;
                    attack.blockstun = 0.25f;
                    attack.knockback = 6f;
                    attack.armorHits = 1;
                    break;
            }

            AssetDatabase.CreateAsset(attack, path);
            return attack;
        }

        // Ligero propio (solo el jefe): copia el ligero común y cambia daño y alcance. Solo se crea si falta.
        private static AttackData EnsureOwnLightAttack(CharacterConfig character)
        {
            if (!character.ownLight)
            {
                return null;
            }

            var path = SpecialsFolder + "/" + character.name + "_Ligero.asset";
            var attack = AssetDatabase.LoadAssetAtPath<AttackData>(path);
            if (attack != null)
            {
                return attack;
            }

            var common = AssetDatabase.LoadAssetAtPath<AttackData>(LightAttackPath);
            attack = common != null ? Instantiate(common) : CreateInstance<AttackData>();
            // Puñetazo del Sinodal: rápido para interrumpir (ficha: 6/3/10 frames).
            attack.attackName = "Puñetazo";
            attack.damage = 60;
            attack.startup = 6f / 60f;
            attack.active = 3f / 60f;
            attack.recovery = 10f / 60f;
            attack.hitboxOffset = new Vector2(1.7f, 0.5f);
            attack.hitboxSize = new Vector2(1.8f, 0.9f);
            AssetDatabase.CreateAsset(attack, path);
            return attack;
        }

        // Segundo especial, solo CPU (Sello de Reprobado del jefe). Solo se crea si falta.
        private static AttackData EnsureExtraSpecialAttack(CharacterConfig character)
        {
            if (string.IsNullOrEmpty(character.extraSpecial))
            {
                return null;
            }

            var path = SpecialsFolder + "/" + character.name + "_Especial2.asset";
            var attack = AssetDatabase.LoadAssetAtPath<AttackData>(path);
            if (attack != null)
            {
                return attack;
            }

            // Azota el martillo y sale una onda eléctrica que avanza por el piso a 6 u/s.
            // Hay que saltarla o bloquearla; la recuperación larga lo deja castigable.
            attack = CreateInstance<AttackData>();
            attack.attackName = "Sello de Reprobado";
            attack.kind = AttackKind.Projectile;
            attack.damage = 120;
            attack.startup = 18f / 60f;
            attack.active = 0.05f;
            attack.recovery = 24f / 60f + 0.2f;
            attack.hitboxOffset = new Vector2(1.6f, -1.3f);   // A ras de suelo.
            attack.hitboxSize = new Vector2(1.4f, 0.7f);
            attack.hitstun = 0.5f;
            attack.blockstun = 0.25f;
            attack.knockback = 4f;
            attack.projectileFrames = LoadFrames(CharactersFolder + "/Sinodal/Efectos/OndaSello", false).ToArray();
            attack.projectileSpeed = 6f;
            attack.projectileHeight = 0.9f;
            attack.projectileFramesPerSecond = 12f;
            attack.projectileWobble = false;
            AssetDatabase.CreateAsset(attack, path);
            return attack;
        }

        private static AttackData EnsureSpecialAttack(CharacterConfig character)
        {
            if (string.IsNullOrEmpty(character.special))
            {
                return null;
            }

            if (!AssetDatabase.IsValidFolder(SpecialsFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Data/Combat", "Especiales");
            }

            var path = SpecialsFolder + "/" + character.name + "_Especial.asset";
            var attack = AssetDatabase.LoadAssetAtPath<AttackData>(path);
            if (attack != null)
            {
                FillMissingEffects(character, attack);
                return attack;
            }

            attack = CreateInstance<AttackData>();
            switch (character.name)
            {
                case "Leo":
                    // Onda Acústica: proyectil, 60 de daño, solo 1 en pantalla.
                    attack.attackName = "Onda Acústica";
                    attack.kind = AttackKind.Projectile;
                    attack.damage = 60;
                    attack.startup = 14f / 60f;
                    attack.active = 0.05f;
                    attack.recovery = 20f / 60f;
                    attack.hitboxOffset = new Vector2(1.2f, 0.5f);
                    attack.hitboxSize = new Vector2(1.1f, 0.8f);
                    attack.hitstun = 0.3f;
                    attack.blockstun = 0.2f;
                    attack.knockback = 3f;
                    attack.projectileFrames = LoadFrames(CharactersFolder + "/Leo/Proyectil", false).ToArray();
                    attack.projectileSpeed = 12f;
                    attack.projectileFramesPerSecond = 16f;
                    attack.cooldown = 4f;           // 5 ondas seguidas y luego 4 s de espera.
                    attack.charges = 5;
                    attack.projectileHeight = 0.9f;
                    break;

                case "Oscar":
                    // Tentáculo Atractor: golpe largo y recto; si conecta jala al rival junto a Oscar.
                    // Si lo bloquean no jala y Oscar queda expuesto (recuperación larga).
                    attack.attackName = "Tentáculo Atractor";
                    attack.damage = 20;
                    attack.startup = 14f / 60f;
                    attack.active = 0.12f;
                    attack.recovery = 26f / 60f;
                    attack.hitboxOffset = new Vector2(4.1f, 1.2f);
                    attack.hitboxSize = new Vector2(3.8f, 0.6f);
                    attack.hitstun = 0.55f;
                    attack.blockstun = 0.2f;
                    attack.knockback = 0f;
                    attack.pullToDistance = 1.8f;
                    attack.stretchSegment = AssetDatabase.LoadAssetAtPath<Sprite>(CharactersFolder + "/Oscar/Biomasa/Tentaculo_Tramo.png");
                    attack.stretchTip = AssetDatabase.LoadAssetAtPath<Sprite>(CharactersFolder + "/Oscar/Biomasa/Tentaculo_Punta.png");
                    break;

                case "Panchito":
                    // Tornado: gira con la bola, 4 golpes de 35 y destruye proyectiles. Castigable al terminar.
                    attack.attackName = "Tornado";
                    attack.damage = 35;
                    attack.farDamage = 10;          // En la punta de la cadena pega menos.
                    attack.fullDamageDistance = 2f;
                    attack.hitCount = 4;
                    attack.destroysProjectiles = true;
                    attack.cooldown = 4f;           // Para que no se abuse (igual que la moto de Pedro).
                    attack.startup = 10f / 60f;
                    attack.active = 40f / 60f;
                    attack.recovery = 24f / 60f;
                    attack.hitboxOffset = new Vector2(2.0f, 0f);   // Llega hasta la punta de la bola (~5.6 u).
                    attack.hitboxSize = new Vector2(7.2f, 2.0f);
                    attack.hitstun = 0.25f;
                    attack.blockstun = 0.15f;
                    attack.knockback = 1f;
                    break;

                case "Elias":
                    // Blink Trasero: se agacha y desaparece (destello), invisible e intocable un instante,
                    // y reaparece detrás del rival. No golpea. Enfriamiento 3 s.
                    // Tiempos pensados para que los 4 cuadros de Desaparecer cubran arranque + invisible
                    // y los 4 de Reaparecer la recuperación.
                    attack.attackName = "Blink Trasero";
                    attack.damage = 0;
                    attack.startup = 0.25f;
                    attack.active = 0.1f;
                    attack.recovery = 0.35f;
                    attack.teleportBehindDistance = 1.8f;
                    attack.cooldown = 3f;
                    break;

                case "Alex":
                    // Guardia del Dragón: postura con ventana de ~0.45 s. Si lo golpean cuerpo a cuerpo
                    // no recibe daño y responde con la palma de fuego (130). Si nadie lo golpea
                    // queda expuesto 22 f. No sirve contra proyectiles ni súper. Enfriamiento 3 s.
                    attack.attackName = "Guardia del Dragón";
                    attack.damage = 0;
                    attack.startup = 2f / 60f;
                    attack.active = 0.45f;          // Ventana alargada (la ficha decía 14 f) para que sea más fácil atinarle.
                    attack.recovery = 22f / 60f;
                    attack.cooldown = 3f;
                    attack.counterAttack = EnsureCounterAttack();
                    break;

                case "Pedro":
                    // Embestida en Moto: avanza ~7 u atravesando al rival. Si conecta lo manda lejos.
                    // Si falla o se la bloquean, termina de espaldas y es castigable. Enfriamiento 4 s.
                    attack.attackName = "Embestida en Moto";
                    attack.damage = 100;
                    attack.startup = 16f / 60f;
                    attack.active = 20f / 60f;
                    attack.recovery = 26f / 60f;
                    attack.dashDistance = 7f;
                    attack.hitboxOffset = new Vector2(0.8f, -0.3f);
                    attack.hitboxSize = new Vector2(2.6f, 2.4f);
                    attack.hitstun = 0.7f;
                    attack.blockstun = 0.3f;
                    attack.knockback = 9f;
                    attack.cooldown = 4f;
                    attack.armorHits = 1;           // Aguanta 1 golpe de frente sin perder la moto.
                    break;

                case "Sinodal":
                    // Lluvia de Exámenes: 3 hojas en abanico que giran, 40 c/u. Solo 1 ráfaga en pantalla.
                    attack.attackName = "Lluvia de Exámenes";
                    attack.kind = AttackKind.Projectile;
                    attack.damage = 40;
                    attack.startup = 12f / 60f;
                    attack.active = 0.05f;
                    attack.recovery = 16f / 60f;
                    attack.hitboxOffset = new Vector2(1.4f, 0.9f);
                    attack.hitboxSize = new Vector2(0.6f, 0.6f);
                    attack.hitstun = 0.3f;
                    attack.blockstun = 0.15f;
                    attack.knockback = 2f;
                    attack.projectileFrames = LoadFrames(CharactersFolder + "/Sinodal/Efectos/HojaExamen", false).ToArray();
                    attack.projectileSpeed = 8f;
                    attack.projectileHeight = 0.6f;
                    attack.projectileFramesPerSecond = 10f;
                    attack.projectileCount = 3;
                    attack.projectileSpreadAngle = 9f;
                    attack.projectileSpin = 360f;
                    attack.projectileWobble = false;
                    attack.cooldown = 3f;           // Barra verde de espera (el Sello no la comparte).
                    break;
            }

            AssetDatabase.CreateAsset(attack, path);
            FillMissingEffects(character, attack);
            return attack;
        }

        // ---------- Súper ----------

        // Súper simplificado (decidido para la entrega): un ataque de ~300 en varios golpes que cuesta
        // la barra completa, oscurece la pantalla 1 s y se puede bloquear. Solo se crea si falta.
        private static AttackData EnsureSuperAttack(CharacterConfig character)
        {
            if (string.IsNullOrEmpty(character.super))
            {
                return null;
            }

            if (!AssetDatabase.IsValidFolder(SpecialsFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Data/Combat", "Especiales");
            }

            var path = SpecialsFolder + "/" + character.name + "_Super.asset";
            var attack = AssetDatabase.LoadAssetAtPath<AttackData>(path);
            if (attack != null)
            {
                FillMissingEffects(character, attack);
                return attack;
            }

            attack = CreateInstance<AttackData>();
            attack.superCost = 100;
            attack.startup = 0.3f;
            attack.active = 0.6f;
            attack.recovery = 0.5f;
            attack.hitstun = 0.45f;     // Más largo que el tiempo entre golpes para que la ráfaga no se corte.
            attack.blockstun = 0.3f;
            attack.knockback = 1.5f;

            switch (character.name)
            {
                case "Leo":
                    attack.attackName = "Concierto Final";
                    attack.waveFrames = LoadFrames(CharactersFolder + "/Leo/Proyectil", false).ToArray();
                    attack.damage = 60;
                    attack.hitCount = 5;
                    attack.hitboxOffset = new Vector2(1.8f, 0.4f);
                    attack.hitboxSize = new Vector2(2.6f, 2.4f);
                    break;

                case "Alex":
                    // Se lanza hacia adelante; si alcanza al rival se detiene y suelta la ráfaga.
                    attack.attackName = "Dragón Carmesí";
                    attack.damage = 50;
                    attack.hitCount = 6;
                    attack.dashDistance = 4f;
                    attack.stopDashOnHit = true;
                    attack.hitboxOffset = new Vector2(1.4f, 0.4f);
                    attack.hitboxSize = new Vector2(2.2f, 2.2f);
                    break;

                case "Elias":
                    // Desaparece y golpea desde todos lados: 12 golpes de 25 con imágenes fantasma
                    // y chispazos eléctricos en distintos puntos del cuerpo del rival; luego reaparece.
                    attack.attackName = "Sobredosis de Temp V";
                    attack.damage = 25;
                    attack.hitCount = 12;
                    attack.startup = 0.3f;
                    attack.active = 0.9f;
                    attack.recovery = 0.5f;
                    attack.knockback = 0.5f;
                    attack.invisibleDuringActive = true;
                    attack.scatterImpacts = true;
                    attack.hitboxOffset = new Vector2(1.6f, 0.4f);
                    attack.hitboxSize = new Vector2(3.0f, 3.0f);
                    break;

                case "Oscar":
                    // Zarpazos con las garras del simbionte: 6 cortes de 50 en distintos puntos del rival.
                    attack.attackName = "Frenesí Simbiótico";
                    attack.damage = 50;
                    attack.hitCount = 6;
                    attack.scatterImpacts = true;
                    attack.hitboxOffset = new Vector2(1.8f, 0.4f);
                    attack.hitboxSize = new Vector2(2.6f, 2.8f);
                    break;

                case "Panchito":
                    // Corre con armadura de 1 golpe; si alcanza al rival se detiene y lo azota.
                    attack.attackName = "Demolición";
                    attack.damage = 40;              // La carrera pega poco...
                    attack.finalHitDamage = 200;     // ...y el azote final con la bola pega fuerte (total 320).
                    attack.finalHitShake = 0.35f;
                    attack.hitCount = 4;
                    attack.dashDistance = 5f;
                    attack.stopDashOnHit = true;
                    attack.armorHits = 1;
                    attack.startup = 0.35f;
                    attack.hitboxOffset = new Vector2(1.8f, 0f);
                    attack.hitboxSize = new Vector2(2.6f, 2.6f);
                    break;

                case "Pedro":
                    // Escupe una llamarada larga frente a él (Efectos/AlientoDragon).
                    attack.attackName = "Aliento de Dragón";
                    attack.damage = 75;
                    attack.hitCount = 4;
                    attack.startup = 0.4f;
                    attack.hitboxOffset = new Vector2(4.65f, 1.45f); // Desde la boca (~1.4 u adelante) hasta ~7.9 u.
                    attack.hitboxSize = new Vector2(6.5f, 1.5f);
                    attack.activeEffectFrames = LoadFrames(CharactersFolder + "/Pedro/Efectos/AlientoDragon", false).ToArray();
                    attack.activeEffectGrow = 1.7f;  // La llamarada crece mientras sale.
                    break;

                case "Sinodal":
                    // Examen Extraordinario: se carga de electricidad (rayos) y da dos martillazos:
                    // 250 + martillazo final de 100 = 350. Se puede bloquear (sin daño).
                    attack.attackName = "Examen Extraordinario";
                    attack.damage = 250;
                    attack.finalHitDamage = 100;
                    attack.finalHitShake = 0.45f;
                    attack.hitCount = 2;
                    attack.startup = 0.6f;          // La carga con rayos.
                    attack.active = 0.3f;
                    attack.recovery = 35f / 60f;
                    attack.hitstun = 0.6f;
                    attack.knockback = 6f;
                    attack.hitboxOffset = new Vector2(2.0f, 0.2f);
                    attack.hitboxSize = new Vector2(3.2f, 3.0f);
                    break;
            }

            AssetDatabase.CreateAsset(attack, path);
            return attack;
        }

        // Palma de fuego del contraataque de Alex: rápida, 130 de daño y manda lejos al rival.
        private static AttackData EnsureCounterAttack()
        {
            var path = SpecialsFolder + "/Alex_Contraataque.asset";
            var attack = AssetDatabase.LoadAssetAtPath<AttackData>(path);
            if (attack != null)
            {
                return attack;
            }

            attack = CreateInstance<AttackData>();
            attack.attackName = "Palma de Fuego (contra)";
            attack.damage = 130;
            attack.startup = 0.05f;
            attack.active = 0.1f;
            attack.recovery = 0.3f;
            attack.hitboxOffset = new Vector2(1.8f, 0.6f);   // La palma llega a ~2.9 u.
            attack.hitboxSize = new Vector2(2.4f, 1.2f);
            attack.hitstun = 0.7f;
            attack.blockstun = 0.3f;
            attack.knockback = 9f;
            AssetDatabase.CreateAsset(attack, path);
            return attack;
        }

        // Efectos visuales que se agregaron después de crear el ataque (no pisa los que ya tenga).
        private static void FillMissingEffects(CharacterConfig character, AttackData attack)
        {
            if (character.name == "Elias" && attack.superCost > 0 && (attack.ghostFrames == null || attack.ghostFrames.Length == 0))
            {
                var ghosts = LoadFrames(CharactersFolder + "/Elias/SuperAereo");
                ghosts.AddRange(LoadFrames(CharactersFolder + "/Elias/SuperRemate"));
                attack.ghostFrames = ghosts.ToArray();
                attack.hitEffectOverride = EnsureEffect("Elias_ChispaElectrica", CharactersFolder + "/Elias/Efectos/DestelloElectrico", 40f, 0.8f);
                attack.teleportEffect = EnsureEffect("Elias_DestelloElectrico", CharactersFolder + "/Elias/Efectos/DestelloElectrico", 30f, 1.9f);
                EditorUtility.SetDirty(attack);
            }

            if (character.name == "Panchito" && attack.superCost > 0 && attack.finalHitEffect == null)
            {
                attack.finalHitEffect = EnsureEffect("Panchito_Terremoto", CharactersFolder + "/Panchito/Efectos/Terremoto", 16f, 3.2f);
                EditorUtility.SetDirty(attack);
            }

            if (character.name == "Oscar" && attack.superCost > 0 && attack.hitEffectOverride == null)
            {
                attack.hitEffectOverride = EnsureEffect("Oscar_Zarpazo", CharactersFolder + "/Oscar/Efectos/Zarpazo", 40f, 2.6f);
                EditorUtility.SetDirty(attack);
            }

            if (character.name == "Alex" && attack.superCost > 0 && (attack.auraFrames == null || attack.auraFrames.Length == 0))
            {
                // Súper de Alex: aura de fuego y explosión de fuego en cada golpe (VFX de PixelLab).
                attack.auraFrames = LoadFrames(CharactersFolder + "/Alex/Efectos/AuraFuego", false).ToArray();
                attack.hitEffectOverride = EnsureEffect("Alex_GolpeFuego", CharactersFolder + "/Alex/Efectos/GolpeFuego", 20f, 2.2f);
                attack.auraScale = 1.6f;                         // Que cubra a Alex completo.
                attack.impactOffset = new Vector2(2.2f, 1.2f);   // Las explosiones salen del puño.
                EditorUtility.SetDirty(attack);
            }

            if (character.name == "Leo" && attack.superCost > 0 && (attack.waveFrames == null || attack.waveFrames.Length == 0))
            {
                attack.waveFrames = LoadFrames(CharactersFolder + "/Leo/Proyectil", false).ToArray();
                EditorUtility.SetDirty(attack);
            }

            if (character.name == "Oscar" && attack.pullToDistance > 0f && attack.followUpOnHit == null)
            {
                // Tentáculo: si atrapa, zarpazo automático de 60 (total 80). Espera de 3 s con barra verde.
                attack.followUpOnHit = EnsureOscarFollowUp();
                attack.cooldown = 3f;
                attack.hitstun = 0.8f;   // Que el rival siga aturdido cuando llega el zarpazo.
                EditorUtility.SetDirty(attack);
            }

            if (character.name == "Sinodal" && attack.superCost > 0 && (attack.auraFrames == null || attack.auraFrames.Length == 0))
            {
                // Rayos rojos y verdes alrededor del cuerpo y onda eléctrica en el piso con el martillazo final.
                attack.auraFrames = LoadFrames(CharactersFolder + "/Sinodal/Efectos/Rayos", false).ToArray();
                attack.auraScale = 2.2f;
                attack.finalHitEffect = EnsureEffect("Sinodal_OndaSello", CharactersFolder + "/Sinodal/Efectos/OndaSello", 16f, 3.2f);
                EditorUtility.SetDirty(attack);
            }

            if (character.name == "Elias" && attack.teleportBehindDistance > 0f && attack.teleportEffect == null)
            {
                attack.teleportEffect = EnsureEffect("Elias_DestelloElectrico",
                    CharactersFolder + "/Elias/Efectos/DestelloElectrico", 30f, 1.9f);
                EditorUtility.SetDirty(attack);
            }
        }

        // Zarpazo automático tras el tentáculo de Oscar: copia el ligero común con más daño y el efecto de garras.
        private static AttackData EnsureOscarFollowUp()
        {
            var path = SpecialsFolder + "/Oscar_Remate.asset";
            var attack = AssetDatabase.LoadAssetAtPath<AttackData>(path);
            if (attack != null)
            {
                return attack;
            }

            var common = AssetDatabase.LoadAssetAtPath<AttackData>(LightAttackPath);
            attack = common != null ? Instantiate(common) : CreateInstance<AttackData>();
            attack.attackName = "Zarpazo (remate)";
            attack.damage = 60;
            attack.hitstun = 0.45f;
            attack.knockback = 5f;
            attack.hitEffectOverride = EnsureEffect("Oscar_Zarpazo", CharactersFolder + "/Oscar/Efectos/Zarpazo", 40f, 2.6f);
            AssetDatabase.CreateAsset(attack, path);
            return attack;
        }

        // Crea un HitEffectData con los cuadros de una carpeta (pivote al centro).
        private static HitEffectData EnsureEffect(string assetName, string framesFolder, float framesPerSecond, float scale)
        {
            var path = SpecialsFolder + "/" + assetName + ".asset";
            var effect = AssetDatabase.LoadAssetAtPath<HitEffectData>(path);
            if (effect == null)
            {
                effect = CreateInstance<HitEffectData>();
                effect.framesPerSecond = framesPerSecond;
                effect.scale = scale;
                AssetDatabase.CreateAsset(effect, path);
            }

            if (effect.frames == null || effect.frames.Length == 0)
            {
                effect.frames = LoadFrames(framesFolder, false).ToArray();
                EditorUtility.SetDirty(effect);
            }

            return effect;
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

        // Clip con los cuadros en un orden propio (se pueden repetir), repartidos en "duration" segundos.
        private static AnimationClip BuildClipInOrder(string root, string folder, string outFolder, int[] order, float duration)
        {
            var frames = LoadFrames(root + "/" + folder);
            if (frames.Count == 0)
            {
                return null;
            }

            var clip = new AnimationClip { frameRate = 60f };
            var frameTime = duration / order.Length;
            var keys = new ObjectReferenceKeyframe[order.Length + 1];
            for (var i = 0; i < order.Length; i++)
            {
                keys[i] = new ObjectReferenceKeyframe { time = i * frameTime, value = frames[Mathf.Clamp(order[i], 0, frames.Count - 1)] };
            }

            keys[order.Length] = new ObjectReferenceKeyframe { time = order.Length * frameTime, value = keys[order.Length - 1].value };
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);

            var clipPath = outFolder + "/" + folder.Replace("+", "") + ".anim";
            AssetDatabase.DeleteAsset(clipPath);
            AssetDatabase.CreateAsset(clip, clipPath);
            return clip;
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

            var clipPath = outFolder + "/" + folder.Replace("+", "") + ".anim";
            AssetDatabase.DeleteAsset(clipPath);
            AssetDatabase.CreateAsset(clip, clipPath);
            return clip;
        }

        // feetPivot = false para proyectiles y efectos: conservan el pivote al centro.
        private static List<Sprite> LoadFrames(string folder, bool feetPivot = true)
        {
            // "Carpeta1+Carpeta2" une los cuadros de varias carpetas en una sola animación.
            var slash = folder.LastIndexOf('/');
            var names = folder.Substring(slash + 1);
            if (names.Contains("+"))
            {
                var parent = folder.Substring(0, slash + 1);
                var joined = new List<Sprite>();
                foreach (var name in names.Split('+'))
                {
                    joined.AddRange(LoadFrames(parent + name, feetPivot));
                }

                return joined;
            }

            var sprites = new List<Sprite>();
            if (!AssetDatabase.IsValidFolder(folder))
            {
                return sprites;
            }

            var paths = Directory.GetFiles(folder, "*.png")
                .Select(p => p.Replace('\\', '/'))
                .OrderBy(p => p)
                .ToList();

            if (feetPivot)
            {
                SetFeetPivot(paths);
            }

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
        // Si en una carpeta hay frames con lienzos de distinto tamaño, cada tamaño
        // calcula su propio pivote (si no, esos frames quedan flotando o hundidos).
        private static void SetFeetPivot(List<string> paths)
        {
            // En el K.O. cada cuadro se apoya por separado: el último (acostado) debe tocar el suelo.
            if (paths.Count > 0 && paths[0].Contains("/KO/"))
            {
                SetKnockoutPivots(paths);
                return;
            }

            var groups = paths.GroupBy(path =>
            {
                var texture = LoadReadable(path);
                var size = new Vector2Int(texture.width, texture.height);
                DestroyImmediate(texture);
                return size;
            });

            foreach (var group in groups)
            {
                SetFeetPivotSameSize(group.ToList());
            }
        }

        // K.O.: la X del pivote se toma del primer cuadro (de pie) para que no se deslice,
        // y la Y de cada cuadro es su fila más baja, así el cuerpo acostado queda en el suelo.
        private static void SetKnockoutPivots(List<string> paths)
        {
            var first = LoadReadable(paths[0]);
            var firstBounds = OpaqueBounds(first);
            var feetX = FeetCenterX(first, firstBounds.yMin);
            DestroyImmediate(first);

            for (var i = 0; i < paths.Count; i++)
            {
                var path = paths[i];
                var texture = LoadReadable(path);
                var bounds = OpaqueBounds(texture);
                var bottom = bounds.yMin;
                // Sinodal: en el último cuadro el martillo tirado queda más abajo que el cuerpo
                // (está dibujado por delante). El suelo se toma del cuerpo, 26 px más arriba;
                // si no, el cuerpo acostado se ve flotando.
                if (i == paths.Count - 1 && path.Contains("/Sinodal/"))
                {
                    bottom += 26;
                }

                var pivot = new Vector2(feetX / texture.width, bottom / (float)texture.height);
                DestroyImmediate(texture);
                ApplyPivot(path, pivot);
            }
        }

        private static void ApplyPivot(string path, Vector2 pivot)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteAlignment == (int)SpriteAlignment.Custom &&
                Vector2.Distance(settings.spritePivot, pivot) < 0.001f)
            {
                return;
            }

            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static void SetFeetPivotSameSize(List<string> paths)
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

        // Si el controller ya existe se vacía en lugar de borrarlo: así conserva su GUID
        // y los prefabs y CharacterData que lo usan no pierden la referencia.
        private static AnimatorController LoadOrCreateEmptyController(string path)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null)
            {
                return AnimatorController.CreateAnimatorControllerAtPath(path);
            }

            foreach (var parameter in controller.parameters)
            {
                controller.RemoveParameter(parameter);
            }

            var machine = controller.layers[0].stateMachine;
            foreach (var transition in machine.anyStateTransitions)
            {
                machine.RemoveAnyStateTransition(transition);
            }

            foreach (var child in machine.states)
            {
                machine.RemoveState(child.state);
            }

            return controller;
        }

        // ---------- Prefabs ----------

        // Escala para que el personaje mida CharacterHeight (por su multiplicador de tamaño).
        private static float GetVisualScale(CharacterConfig character)
        {
            return CharacterHeight * character.sizeMultiplier / (MeasureIdleHeight(character) / PixelsPerUnit);
        }

        private static void AssignToPrefab(string prefabPath, AnimatorController controller, float scale)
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
            var idleSprite = GetFirstIdleSprite(controller);
            if (idleSprite != null)
            {
                spriteRenderer.sprite = idleSprite;
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
