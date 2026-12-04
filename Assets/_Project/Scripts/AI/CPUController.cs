using FightingRivals.Characters;
using FightingRivals.Core;
using FightingRivals.Data;
using UnityEngine;

namespace FightingRivals.AI
{
    // "Cerebro" del rival controlado por la computadora. Va SOLO en el luchador CPU.
    // Hace lo mismo que PlayerInputHandler (dar órdenes a FighterController), pero decidiendo solo:
    //   - Si el jugador está lejos, se acerca.
    //   - Si está cerca, ataca (ligero o pesado) con pausas entre ataques.
    //   - A veces bloquea cuando el jugador ataca.
    //   - A veces retrocede si está demasiado pegado, sin salirse de la arena.
    // Los valores se ajustan en Assets/_Project/Data/CPUSettings.
    [RequireComponent(typeof(FighterController))]
    public class CPUController : MonoBehaviour
    {
        private enum Intent
        {
            Wait,
            Approach,
            Retreat
        }

        private const float WallMargin = 1.2f;

        public CPUSettings settings;
        [Tooltip("Luchador al que ataca. Si está vacío se usa el oponente del FighterController.")]
        public FighterController target;

        private FighterController fighter;
        private FighterAttack targetAttack;
        private Intent intent = Intent.Wait;
        private float decisionTimer;
        private float attackCooldown;
        private float blockTimer;

        private void Awake()
        {
            fighter = GetComponent<FighterController>();
        }

        private void Start()
        {
            if (target == null)
            {
                target = fighter.opponent;
            }

            if (target != null)
            {
                targetAttack = target.GetComponent<FighterAttack>();
                targetAttack.AttackStarted += OnTargetAttackStarted;
            }

            if (settings == null)
            {
                Debug.LogError("CPUController: falta asignar CPUSettings.", this);
                enabled = false;
                return;
            }

            attackCooldown = Random.Range(settings.minAttackCooldown, settings.maxAttackCooldown);
        }

        private void OnDestroy()
        {
            if (targetAttack != null)
            {
                targetAttack.AttackStarted -= OnTargetAttackStarted;
            }
        }

        private void Update()
        {
            if (target == null)
            {
                return;
            }

            // Modo prueba ("CPU quieto"): se queda parado como costal de entrenamiento.
            if (!fighter.ControlEnabled || fighter.State == FighterState.KO || MatchSetup.TestCpuIdle)
            {
                fighter.SetMoveInput(0f);
                fighter.SetBlockHeld(false);
                return;
            }

            // Fase 2 del jefe: piensa y ataca más seguido.
            attackCooldown -= fighter.InPhaseTwo ? Time.deltaTime * 1.5f : Time.deltaTime;
            decisionTimer -= Time.deltaTime;

            // Mientras bloquea, no hace nada más.
            if (blockTimer > 0f)
            {
                blockTimer -= Time.deltaTime;
                fighter.SetMoveInput(0f);
                fighter.SetBlockHeld(true);
                return;
            }

            fighter.SetBlockHeld(false);

            if (decisionTimer <= 0f)
            {
                Decide();
                decisionTimer = Random.Range(settings.minDecisionTime, settings.maxDecisionTime);
            }

            Act();
        }

        // Reacción al ataque del jugador: tirar "un dado" para ver si bloquea.
        private void OnTargetAttackStarted(AttackData attack)
        {
            if (settings == null || !fighter.ControlEnabled || !fighter.IsGrounded || MatchSetup.TestCpuIdle ||
                MatchSetup.TestCpuAggressive)
            {
                return;
            }

            if (fighter.State == FighterState.Attacking || fighter.State == FighterState.Hitstun)
            {
                return;
            }

            var closeEnough = DistanceToTarget() <= settings.attackRange + 0.6f;
            if (closeEnough && Random.value < settings.blockChance)
            {
                blockTimer = settings.blockHoldTime;
            }
        }

        private void Decide()
        {
            var distance = DistanceToTarget();

            // Súper: lo usa en cuanto tiene la barra llena y el jugador está cerca.
            if (fighter.CanUseSuper && distance <= settings.attackRange && attackCooldown <= 0f)
            {
                fighter.SuperAttack();
                attackCooldown = Random.Range(settings.minAttackCooldown, settings.maxAttackCooldown);
                intent = Intent.Wait;
                return;
            }

            // Jefe: Sello de Reprobado (onda por el suelo) a media o larga distancia.
            var extra = fighter.Character != null ? fighter.Character.extraSpecialAttack : null;
            if (extra != null && distance > settings.attackRange * 1.5f && attackCooldown <= 0f &&
                Random.value < settings.specialChance * 0.5f)
            {
                fighter.ExtraSpecialAttack();
                attackCooldown = Random.Range(settings.minAttackCooldown, settings.maxAttackCooldown);
                intent = Intent.Wait;
                return;
            }

            // Especial a media o larga distancia: el proyectil de lejos; los de cuerpo a cuerpo
            // (tentáculo, embestida...) solo si el rival está dentro de su alcance.
            var special = fighter.Character != null ? fighter.Character.specialAttack : null;
            if (special != null && distance > settings.attackRange * 1.5f && distance <= GetReach(special) &&
                attackCooldown <= 0f && Random.value < settings.specialChance)
            {
                fighter.SpecialAttack();
                attackCooldown = Random.Range(settings.minAttackCooldown, settings.maxAttackCooldown);
                intent = Intent.Wait;
                return;
            }

            if (distance > settings.attackRange)
            {
                intent = Intent.Approach;
                return;
            }

            if (distance < settings.tooCloseDistance && !IsWallBehind() && Random.value < settings.retreatChance)
            {
                intent = Intent.Retreat;
                return;
            }

            // Modo prueba "CPU ataca sin parar": solo golpes normales, uno tras otro.
            if (MatchSetup.TestCpuAggressive)
            {
                if (attackCooldown <= 0f)
                {
                    fighter.LightAttack();
                    attackCooldown = 0.6f;
                }

                intent = Intent.Wait;
                return;
            }

            if (attackCooldown <= 0f)
            {
                if (special != null && distance <= special.Reach && Random.value < settings.specialChance * 0.4f)
                {
                    fighter.SpecialAttack();
                }
                else if (Random.value < settings.heavyAttackChance)
                {
                    fighter.HeavyAttack();
                }
                else
                {
                    fighter.LightAttack();
                }

                attackCooldown = Random.Range(settings.minAttackCooldown, settings.maxAttackCooldown);
            }

            intent = Intent.Wait;
        }

        private void Act()
        {
            var distance = DistanceToTarget();
            var towardTarget = DirectionToTarget();

            switch (intent)
            {
                case Intent.Approach:
                    // Se detiene un poco antes del alcance máximo para no "vibrar" entre acercarse y parar.
                    if (distance <= settings.attackRange * 0.85f)
                    {
                        intent = Intent.Wait;
                        decisionTimer = 0f;
                        fighter.SetMoveInput(0f);
                    }
                    else
                    {
                        fighter.SetMoveInput(towardTarget);
                    }
                    break;

                case Intent.Retreat:
                    if (distance >= settings.attackRange || IsWallBehind())
                    {
                        intent = Intent.Wait;
                        fighter.SetMoveInput(0f);
                    }
                    else
                    {
                        fighter.SetMoveInput(-towardTarget);
                    }
                    break;

                default:
                    fighter.SetMoveInput(0f);
                    break;
            }
        }

        // Hasta dónde llega un ataque (el proyectil llega a toda la pantalla).
        private static float GetReach(AttackData attack)
        {
            if (attack.kind == AttackKind.Projectile)
            {
                return float.MaxValue;
            }

            return attack.Reach;
        }

        private float DistanceToTarget()
        {
            return Mathf.Abs(target.transform.position.x - transform.position.x);
        }

        private float DirectionToTarget()
        {
            return target.transform.position.x >= transform.position.x ? 1f : -1f;
        }

        private bool IsWallBehind()
        {
            if (fighter.arena == null)
            {
                return false;
            }

            var x = transform.position.x;
            return DirectionToTarget() > 0f
                ? x - fighter.arena.LeftLimit < WallMargin
                : fighter.arena.RightLimit - x < WallMargin;
        }
    }
}
