using System.Collections.Generic;
using FightingRivals.Data;
using UnityEngine;

namespace FightingRivals.Characters
{
    // Parte visual del luchador. Va en el objeto hijo "Visual" (el que tiene el SpriteRenderer).
    //
    // PARA EL EQUIPO DE ARTE:
    //   - Cambia el sprite del SpriteRenderer del objeto "Visual" en el prefab del luchador.
    //   - Dibuja los sprites mirando a la DERECHA; este script los voltea solo.
    //   - Si agregas un Animator con un Animator Controller, este script le envía estos parámetros
    //     (créalos con estos nombres exactos; los que no existan se ignoran):
    //       State (Int)       0 Idle, 1 Moving, 2 Jumping, 3 Attacking, 4 Blocking, 5 Hitstun, 6 KO
    //       SpeedX (Float)    velocidad horizontal absoluta
    //       Grounded (Bool)   true si está en el suelo
    //       AttackType (Int)  1 ligero, 2 pesado, 3 especial, 4 súper, 5 contraataque, 6 especial 2 (jefe) (se fija al empezar el ataque)
    //       Attack (Trigger)  se dispara al empezar un ataque
    //       Hit (Trigger)     se dispara al recibir un golpe
    //   - Cuando haya animaciones reales, desmarca "Use Placeholder Effects" para quitar
    //     los colores y la rotación provisionales.
    [RequireComponent(typeof(SpriteRenderer))]
    public class FighterVisual : MonoBehaviour
    {
        [Tooltip("Colores por estado, destello al recibir golpe y caída en K.O. (provisional).")]
        public bool usePlaceholderEffects = true;
        public Animator animator;

        private static readonly int StateParam = Animator.StringToHash("State");
        private static readonly int SpeedXParam = Animator.StringToHash("SpeedX");
        private static readonly int GroundedParam = Animator.StringToHash("Grounded");
        private static readonly int AttackTypeParam = Animator.StringToHash("AttackType");
        private static readonly int AttackParam = Animator.StringToHash("Attack");
        private static readonly int HitParam = Animator.StringToHash("Hit");

        private readonly HashSet<int> animatorParameters = new HashSet<int>();
        private FighterController fighter;
        private FighterAttack fighterAttack;
        private SpriteRenderer spriteRenderer;
        private Color baseColor;
        private float armorFlashTimer;
        private SpriteRenderer phaseTwoAura;
        private float phaseTwoTimer;
        private Vector3 baseLocalPosition;
        private float flashTimer;

        private void Awake()
        {
            fighter = GetComponentInParent<FighterController>();
            fighterAttack = GetComponentInParent<FighterAttack>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            baseColor = spriteRenderer.color;
            baseLocalPosition = transform.localPosition;

            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }

            CacheAnimatorParameters();
        }

        // Cambia el aspecto del luchador por el personaje elegido (lo llama RoundManager al cargar la pelea).
        public void ApplyCharacter(CharacterData character)
        {
            if (character == null || character.animator == null)
            {
                return;
            }

            // Puede llamarse antes que Awake, por eso se buscan aquí los componentes.
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }

            if (animator == null)
            {
                animator = gameObject.AddComponent<Animator>();
            }

            animator.runtimeAnimatorController = character.animator;
            transform.localScale = new Vector3(character.visualScale, character.visualScale, 1f);
            if (character.idleSprite != null)
            {
                spriteRenderer.sprite = character.idleSprite;
            }

            spriteRenderer.color = Color.white;
            baseColor = Color.white;
            usePlaceholderEffects = false;
            CacheAnimatorParameters();
        }

        private void CacheAnimatorParameters()
        {
            animatorParameters.Clear();
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                foreach (var parameter in animator.parameters)
                {
                    animatorParameters.Add(parameter.nameHash);
                }
            }
        }

        private void OnEnable()
        {
            if (fighter == null)
            {
                return;
            }

            fighter.HitReceived += OnHitReceived;
            if (fighterAttack != null)
            {
                fighterAttack.AttackStarted += OnAttackStarted;
                fighterAttack.ArmorAbsorbed += OnArmorAbsorbed;
            }
        }

        private void OnDisable()
        {
            if (fighter == null)
            {
                return;
            }

            fighter.HitReceived -= OnHitReceived;
            if (fighterAttack != null)
            {
                fighterAttack.AttackStarted -= OnAttackStarted;
                fighterAttack.ArmorAbsorbed -= OnArmorAbsorbed;
            }
        }

        private void LateUpdate()
        {
            if (fighter == null)
            {
                return;
            }

            spriteRenderer.flipX = fighter.FacingDirection < 0;
            spriteRenderer.enabled = !fighter.IsInvisible; // Blink de Elias.
            UpdateAnimator();
            UpdatePhaseTwoAura();

            if (usePlaceholderEffects)
            {
                UpdatePlaceholderEffects();
            }
            else
            {
                UpdateSpecialTint();
            }
        }

        private void OnAttackStarted(AttackData attack)
        {
            SetAnimatorInt(AttackTypeParam, GetAttackType(attack));
            SetAnimatorTrigger(AttackParam);
        }

        // 1 ligero, 2 pesado, 3 especial, 4 súper.
        private int GetAttackType(AttackData attack)
        {
            var character = fighter.Character;
            if (character != null && attack == character.superAttack)
            {
                return 4;
            }

            if (character != null && attack == character.specialAttack)
            {
                return 3;
            }

            // 6 = segundo especial (Sello de Reprobado del jefe).
            if (character != null && attack == character.extraSpecialAttack)
            {
                return 6;
            }

            // 5 = contraataque de la guardia (Alex).
            if (character != null && character.specialAttack != null && attack == character.specialAttack.counterAttack)
            {
                return 5;
            }

            return attack == fighter.HeavyAttackData ? 2 : 1;
        }

        private void OnHitReceived(AttackData attack)
        {
            flashTimer = 0.08f;
            SetAnimatorTrigger(HitParam);
        }

        // Rayos alrededor del jefe durante la fase 2 (detrás de él, apoyados en sus pies).
        private void UpdatePhaseTwoAura()
        {
            var frames = fighter.Character != null ? fighter.Character.phaseTwoAuraFrames : null;
            var show = fighter.InPhaseTwo && fighter.State != FighterState.KO && frames != null && frames.Length > 0;
            if (!show)
            {
                if (phaseTwoAura != null)
                {
                    phaseTwoAura.enabled = false;
                }

                return;
            }

            if (phaseTwoAura == null)
            {
                var auraObject = new GameObject("Rayos fase 2");
                auraObject.transform.SetParent(transform.parent, false);
                phaseTwoAura = auraObject.AddComponent<SpriteRenderer>();
                phaseTwoAura.sortingLayerID = spriteRenderer.sortingLayerID;
                phaseTwoAura.sortingOrder = spriteRenderer.sortingOrder - 1;
            }

            // Mismo tamaño de pixel que el personaje (x2.2, como los rayos del súper).
            var scale = Mathf.Abs(transform.localScale.y) * 2.2f;
            phaseTwoAura.transform.localScale = new Vector3(scale, scale, 1f);
            var halfHeight = frames[0].bounds.size.y * scale * 0.5f;
            phaseTwoAura.transform.localPosition = new Vector3(0f, transform.localPosition.y + halfHeight * 0.72f, 0f);
            phaseTwoAura.enabled = spriteRenderer.enabled;
            phaseTwoTimer += Time.deltaTime;
            phaseTwoAura.sprite = frames[(int)(phaseTwoTimer * 12f) % frames.Length];
        }

        // Aguantó un golpe con armadura (Gabinetazo, Demoledor, Moto): parpadeo rojo.
        private void OnArmorAbsorbed()
        {
            armorFlashTimer = 0.15f;
        }

        private void UpdateAnimator()
        {
            SetAnimatorInt(StateParam, (int)fighter.State);
            SetAnimatorBool(GroundedParam, fighter.IsGrounded);

            if (animatorParameters.Contains(SpeedXParam))
            {
                animator.SetFloat(SpeedXParam, Mathf.Abs(fighter.Body.linearVelocity.x));
            }
        }

        // Colores de los especiales: naranja que palpita en la Guardia del Dragón (Alex)
        // y azul hielo cuando el rival quedó congelado por el contraataque.
        private void UpdateSpecialTint()
        {
            if (armorFlashTimer > 0f)
            {
                armorFlashTimer -= Time.deltaTime;
                spriteRenderer.color = new Color(1f, 0.35f, 0.35f);
            }
            else if (fighter.Attack != null && fighter.Attack.IsGuarding)
            {
                var pulse = 0.35f + 0.25f * Mathf.Sin(Time.time * 30f);
                spriteRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.5f, 0.1f), pulse);
            }
            else if (fighter.IsCounterFrozen)
            {
                spriteRenderer.color = new Color(0.55f, 0.85f, 1f);
            }
            else
            {
                spriteRenderer.color = baseColor;
            }
        }

        // Efectos provisionales para poder leer el combate sin animaciones.
        private void UpdatePlaceholderEffects()
        {
            var color = baseColor;

            switch (fighter.State)
            {
                case FighterState.Attacking:
                    color = Color.Lerp(baseColor, Color.white, 0.35f);
                    break;
                case FighterState.Blocking:
                    color = Color.Lerp(baseColor, new Color(0.3f, 0.8f, 1f), 0.6f);
                    break;
                case FighterState.Hitstun:
                    color = Color.Lerp(baseColor, Color.black, 0.35f);
                    break;
                case FighterState.KO:
                    color = Color.Lerp(baseColor, Color.gray, 0.7f);
                    break;
            }

            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                color = Color.white;
            }

            spriteRenderer.color = color;

            if (fighter.State == FighterState.KO)
            {
                // "Acostado" en el suelo.
                transform.localRotation = Quaternion.Euler(0f, 0f, 90f * -fighter.FacingDirection);
                transform.localPosition = baseLocalPosition + new Vector3(0f, -0.5f, 0f);
            }
            else
            {
                transform.localRotation = Quaternion.identity;
                transform.localPosition = baseLocalPosition;
            }
        }

        private void SetAnimatorInt(int parameter, int value)
        {
            if (animatorParameters.Contains(parameter))
            {
                animator.SetInteger(parameter, value);
            }
        }

        private void SetAnimatorBool(int parameter, bool value)
        {
            if (animatorParameters.Contains(parameter))
            {
                animator.SetBool(parameter, value);
            }
        }

        private void SetAnimatorTrigger(int parameter)
        {
            if (animatorParameters.Contains(parameter))
            {
                animator.SetTrigger(parameter);
            }
        }
    }
}
