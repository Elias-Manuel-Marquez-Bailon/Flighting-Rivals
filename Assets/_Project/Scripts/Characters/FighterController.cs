using System;
using FightingRivals.Arena;
using FightingRivals.Combat;
using FightingRivals.Data;
using UnityEngine;

namespace FightingRivals.Characters
{
    // Cerebro "físico" del luchador: moverse, saltar, girar, bloquear y reaccionar a golpes.
    // Lo usan tanto el jugador como la CPU. Quien da las órdenes es otro script:
    //   - PlayerInputHandler (teclado / control) en el jugador.
    //   - CPUController en el rival.
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(Health))]
    [RequireComponent(typeof(FighterAttack))]
    public class FighterController : MonoBehaviour
    {
        private const float GroundFriction = 20f;

        [Header("Datos")]
        public FighterStats stats;

        [Header("Referencias de escena (si están vacías se buscan solas)")]
        public FighterController opponent;
        public ArenaBounds arena;

        // Eventos que otros scripts escuchan (sonido, visual, etc.).
        public event Action Jumped;
        public event Action<AttackData> HitReceived;
        public event Action<AttackData> HitBlocked;
        public event Action KnockedOut;
        public event Action<int, int> SuperMeterChanged; // (barra actual, barra máxima)
        public event Action PhaseTwoStarted;              // El jefe entró a la fase 2.

        // Jefe en fase 2: ya se vació su primera barra de vida.
        public bool InPhaseTwo { get; private set; }

        public FighterState State { get; private set; } = FighterState.Idle;
        public int FacingDirection { get; private set; } = 1; // 1 = derecha, -1 = izquierda.
        public bool ControlEnabled { get; private set; } = true;
        public bool IsGrounded { get; private set; }
        public Health Health { get; private set; }
        public FighterAttack Attack { get; private set; }
        public Rigidbody2D Body => body;

        // Personaje elegido (trae el especial y el súper). Lo pone RoundManager al cargar la pelea.
        public CharacterData Character { get; private set; }
        public int SuperMeter { get; private set; }
        public int SuperMeterMax => stats != null ? stats.superMeterMax : 100;
        public bool SuperReady => SuperMeter >= SuperMeterMax;

        // Barra llena Y el personaje tiene súper (mientras no lo tenga, no se intenta usar).
        public bool CanUseSuper => SuperReady && Character != null && Character.superAttack != null;

        // Segundos que faltan para poder usar otra vez el especial (0 = listo).
        public float SpecialCooldownLeft => Mathf.Max(0f, specialCooldownTimer);

        // Usos del especial que quedan antes del tiempo de espera (Leo: 3 ondas).
        public int SpecialChargesLeft
        {
            get
            {
                var special = Character != null ? Character.specialAttack : null;
                var charges = special != null ? Mathf.Max(1, special.charges) : 1;
                return charges - specialUsesSpent;
            }
        }

        // Invisible e intocable (Blink de Elias, durante su fase activa).
        public bool IsInvisible => State == FighterState.Attacking && Attack.Phase == FighterAttack.AttackPhase.Active &&
                                   Attack.CurrentAttack != null &&
                                   (Attack.CurrentAttack.teleportBehindDistance > 0f || Attack.CurrentAttack.invisibleDuringActive);

        // Reaparece detrás del rival (del lado de su espalda) y ya mirándolo.
        public void TeleportBehindOpponent(float distance)
        {
            if (opponent == null)
            {
                return;
            }

            var opponentX = opponent.Body.position.x;
            var side = opponentX >= body.position.x ? 1f : -1f;
            var newPosition = new Vector2(opponentX + side * distance, body.position.y);
            body.position = newPosition;
            transform.position = newPosition;
            body.linearVelocity = Vector2.zero;
            FacingDirection = side > 0f ? -1 : 1;
            ClampInsideArena();
        }

        // Está en plena embestida (avanza solo y atraviesa al rival).
        public bool IsDashing => State == FighterState.Attacking && Attack.Phase == FighterAttack.AttackPhase.Active &&
                                 Attack.CurrentAttack != null && Attack.CurrentAttack.dashDistance > 0f &&
                                 !Attack.DashStopped;

        // El ligero propio del personaje (si tiene) o el común.
        public AttackData LightAttackData =>
            Character != null && Character.lightAttack != null ? Character.lightAttack : stats != null ? stats.lightAttack : null;

        // Vida máxima: la propia del personaje (jefe = 1500) o la de FighterStats.
        public int MaxHealthValue =>
            Character != null && Character.maxHealth > 0 ? Character.maxHealth : stats != null ? stats.maxHealth : 1000;

        // El pesado propio del personaje (si tiene) o el común.
        public AttackData HeavyAttackData =>
            Character != null && Character.heavyAttack != null ? Character.heavyAttack : stats != null ? stats.heavyAttack : null;

        private Rigidbody2D body;
        private BoxCollider2D bodyCollider;
        private float moveInput;
        private bool blockHeld;
        private float stunTimer;
        private float specialCooldownTimer;
        private int specialUsesSpent;
        private float counterFreezeTimer;

        // Congelado por la Guardia del Dragón de Alex (se pinta de azul hielo).
        public bool IsCounterFrozen => counterFreezeTimer > 0f;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<BoxCollider2D>();
            Health = GetComponent<Health>();
            Attack = GetComponent<FighterAttack>();

            body.freezeRotation = true;
            // Sin fricción para que el luchador no se quede "pegado" al suelo o a otros objetos.
            bodyCollider.sharedMaterial = new PhysicsMaterial2D("SinFriccion") { friction = 0f, bounciness = 0f };

            if (stats != null)
            {
                body.gravityScale = stats.gravityScale;
                Health.Initialize(MaxHealthValue);
            }
            else
            {
                Debug.LogError(name + ": falta asignar FighterStats en el Inspector.", this);
                Health.Initialize(1000);
            }

            Health.Died += EnterKO;
            Health.HealthChanged += CheckPhaseTwo;
        }

        // Al vaciarse la primera barra del jefe empieza la fase 2: más rápido y con rayos.
        private void CheckPhaseTwo(int current, int max)
        {
            if (InPhaseTwo || Character == null || Character.phaseTwoHealth <= 0 ||
                current > Character.phaseTwoHealth || current <= 0)
            {
                return;
            }

            InPhaseTwo = true;
            CameraShake.Shake(0.4f, 0.2f);
            FloatingText.Spawn("¡FASE 2!", (Vector3)body.position + Vector3.up * 2.8f, new Color(1f, 0.25f, 0.2f));
            PhaseTwoStarted?.Invoke();
        }

        private void Start()
        {
            if (arena == null)
            {
                arena = FindAnyObjectByType<ArenaBounds>();
            }

            if (opponent == null)
            {
                FindOpponent();
            }

            if (opponent != null)
            {
                // Los luchadores no chocan físicamente entre sí; KeepApartFromOpponent los separa.
                // Así nadie se queda parado encima de la cabeza del otro.
                Physics2D.IgnoreCollision(bodyCollider, opponent.bodyCollider);
            }

            FaceOpponent();
        }

        private void OnDestroy()
        {
            if (Health != null)
            {
                Health.Died -= EnterKO;
                Health.HealthChanged -= CheckPhaseTwo;
            }
        }

        // ---------- Órdenes (las llaman PlayerInputHandler o CPUController) ----------

        public void SetMoveInput(float direction)
        {
            moveInput = Mathf.Clamp(direction, -1f, 1f);
        }

        public void SetBlockHeld(bool held)
        {
            blockHeld = held;
        }

        public void Jump()
        {
            if (!CanAct() || !IsGrounded || State == FighterState.Blocking || stats == null)
            {
                return;
            }

            var velocity = body.linearVelocity;
            velocity.x = moveInput * GetMoveSpeed();
            velocity.y = stats.jumpVelocity;
            body.linearVelocity = velocity;

            IsGrounded = false;
            State = FighterState.Jumping;
            Jumped?.Invoke();
        }

        public void LightAttack()
        {
            TryAttack(LightAttackData);
        }

        // Segundo especial (Sello de Reprobado del jefe). Solo lo usa la CPU.
        public void ExtraSpecialAttack()
        {
            TryAttack(Character != null ? Character.extraSpecialAttack : null);
        }

        public void HeavyAttack()
        {
            TryAttack(HeavyAttackData);
        }

        public void SpecialAttack()
        {
            TryAttack(Character != null ? Character.specialAttack : null);
        }

        public void SuperAttack()
        {
            TryAttack(Character != null ? Character.superAttack : null);
        }

        public void SetCharacter(CharacterData character)
        {
            Character = character;
            // RoundManager puede llamar esto antes que nuestro Awake.
            if (Health == null)
            {
                Health = GetComponent<Health>();
            }

            Health.Initialize(MaxHealthValue);
        }

        // Suma (o resta) barra de súper. Lo llaman CombatResolver y TryAttack.
        public void AddSuperMeter(int amount)
        {
            var newValue = Mathf.Clamp(SuperMeter + amount, 0, SuperMeterMax);
            if (newValue == SuperMeter)
            {
                return;
            }

            SuperMeter = newValue;
            SuperMeterChanged?.Invoke(SuperMeter, SuperMeterMax);
        }

        // RoundManager lo usa para congelar a los luchadores al inicio y al final del round.
        public void SetControlEnabled(bool enabled)
        {
            ControlEnabled = enabled;

            if (!enabled)
            {
                moveInput = 0f;
                blockHeld = false;
            }
        }

        // RoundManager lo usa al empezar una nueva ronda: vida llena, de pie y en su posición inicial.
        public void ResetForNewRound(Vector3 startPosition)
        {
            Attack.CancelAttack();
            moveInput = 0f;
            blockHeld = false;
            stunTimer = 0f;
            specialCooldownTimer = 0f;
            specialUsesSpent = 0;
            Attack.DestroyProjectile();
            InPhaseTwo = false;
            State = FighterState.Idle;
            body.linearVelocity = Vector2.zero;
            body.position = startPosition;
            transform.position = startPosition;
            Health.Initialize(MaxHealthValue);
            FaceOpponent();
        }

        public bool CanAct()
        {
            if (!ControlEnabled)
            {
                return false;
            }

            switch (State)
            {
                case FighterState.Idle:
                case FighterState.Moving:
                case FighterState.Jumping:
                    return true;
                case FighterState.Blocking:
                    return stunTimer <= 0f;
                default:
                    return false;
            }
        }

        // ---------- Recibir golpes (lo llama CombatResolver) ----------

        // ¿Está bloqueando hacia el lado de donde viene el atacante? Los golpes por la espalda no se bloquean.
        public bool IsBlockingAgainst(float attackerX)
        {
            if (State != FighterState.Blocking || !IsGrounded)
            {
                return false;
            }

            var side = attackerX - body.position.x;
            return Mathf.Approximately(side, 0f) || (int)Mathf.Sign(side) == FacingDirection;
        }

        public void ReceiveHit(AttackData attack, int pushDirection)
        {
            if (State == FighterState.KO)
            {
                return;
            }

            // Armadura (Demoledor de Panchito): recibe el daño pero sigue con su ataque.
            if (State == FighterState.Attacking && Attack.TryUseArmor())
            {
                HitReceived?.Invoke(attack);
                return;
            }

            Attack.CancelAttack();
            stunTimer = attack.hitstun;
            State = FighterState.Hitstun;

            var velocity = body.linearVelocity;
            velocity.x = pushDirection * attack.knockback;
            body.linearVelocity = velocity;

            HitReceived?.Invoke(attack);
        }

        // Jala al luchador hacia el atacante hasta quedar a "distance" de él (Tentáculo de Oscar).
        // Se calcula la velocidad justa para que el frenado del aturdimiento lo deje en ese punto.
        public void PullToward(float attackerX, float distance)
        {
            var dx = body.position.x - attackerX;
            var travel = Mathf.Abs(dx) - distance;
            if (travel <= 0f)
            {
                return;
            }

            var speed = Mathf.Sqrt(2f * GroundFriction * travel);
            var velocity = body.linearVelocity;
            velocity.x = -Mathf.Sign(dx) * speed;
            body.linearVelocity = velocity;
        }

        private const float CounterFreezeTime = 0.35f;

        // La guardia de Alex detuvo su golpe: queda congelado un instante (sin daño) para que entre el contraataque.
        public void ReceiveCounterFreeze()
        {
            Attack.CancelAttack();
            stunTimer = CounterFreezeTime;
            counterFreezeTimer = CounterFreezeTime;
            State = FighterState.Hitstun;
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        }

        // Alex responde al golpe con su contraataque (la palma de fuego).
        public void StartCounter()
        {
            var counter = Attack.CurrentAttack != null ? Attack.CurrentAttack.counterAttack : null;
            if (counter == null)
            {
                return;
            }

            FaceOpponent();
            Attack.StartAttack(counter);
            State = FighterState.Attacking;
            FloatingText.Spawn("¡CONTRA!", (Vector3)body.position + Vector3.up * 2.4f, new Color(1f, 0.55f, 0.1f));
        }

        // Remate automático tras un golpe que conectó (zarpazo de Oscar después del tentáculo).
        public void StartFollowUp(AttackData followUp)
        {
            if (State == FighterState.KO)
            {
                return;
            }

            Attack.CancelAttack();
            FaceOpponent();
            Attack.StartAttack(followUp);
            State = FighterState.Attacking;
        }

        public void ReceiveBlock(AttackData attack, int pushDirection)
        {
            stunTimer = attack.blockstun;

            var velocity = body.linearVelocity;
            velocity.x = pushDirection * attack.knockback * 0.5f;
            body.linearVelocity = velocity;

            HitBlocked?.Invoke(attack);
        }

        // FighterAttack avisa cuando el ataque terminó su recuperación.
        public void OnAttackFinished()
        {
            if (State == FighterState.Attacking)
            {
                UpdateNeutralState();
            }
        }

        // ---------- Ciclo de Unity ----------

        private void Update()
        {
            if (State == FighterState.KO)
            {
                return;
            }

            if (specialCooldownTimer > 0f)
            {
                specialCooldownTimer -= Time.deltaTime;
            }

            if (counterFreezeTimer > 0f)
            {
                counterFreezeTimer -= Time.deltaTime;
            }

            if (stunTimer > 0f)
            {
                stunTimer -= Time.deltaTime;

                if (stunTimer <= 0f && State == FighterState.Hitstun)
                {
                    stunTimer = 0f;
                    UpdateNeutralState();
                }
            }

            if (State != FighterState.Hitstun && State != FighterState.Attacking)
            {
                UpdateNeutralState();
            }

            if (CanTurn())
            {
                FaceOpponent();
            }
        }

        private void FixedUpdate()
        {
            IsGrounded = CheckGrounded();

            var velocity = body.linearVelocity;
            var slowingDown = Mathf.MoveTowards(velocity.x, 0f, GroundFriction * Time.fixedDeltaTime);

            switch (State)
            {
                case FighterState.Idle:
                    velocity.x = 0f;
                    break;
                case FighterState.Moving:
                    velocity.x = moveInput * GetMoveSpeed();
                    break;
                case FighterState.Jumping:
                    // En el aire se conserva la velocidad del salto.
                    break;
                case FighterState.Attacking:
                    if (IsDashing)
                    {
                        // Recorre dashDistance justo durante la fase activa.
                        var dash = Attack.CurrentAttack;
                        velocity.x = FacingDirection * dash.dashDistance / Mathf.Max(0.05f, dash.active);
                    }
                    else if (IsGrounded)
                    {
                        velocity.x = 0f;
                    }
                    break;
                case FighterState.Blocking:
                    // Durante el bloqueo solo se desliza por el empujón del golpe bloqueado.
                    velocity.x = stunTimer > 0f ? slowingDown : 0f;
                    break;
                case FighterState.Hitstun:
                case FighterState.KO:
                    velocity.x = slowingDown;
                    break;
            }

            body.linearVelocity = velocity;

            KeepApartFromOpponent();
            ClampInsideArena();
        }

        // ---------- Lógica interna ----------

        private void TryAttack(AttackData attack)
        {
            if (attack == null || !CanAct() || State == FighterState.Blocking)
            {
                return;
            }

            // El súper necesita la barra; el especial puede tener tiempo de espera.
            if (attack.superCost > 0 && SuperMeter < attack.superCost)
            {
                return;
            }

            if (attack.cooldown > 0f && specialCooldownTimer > 0f)
            {
                return;
            }

            // Solo un proyectil propio en pantalla a la vez.
            if (attack.kind == AttackKind.Projectile && Attack.HasProjectile)
            {
                return;
            }

            if (attack.superCost > 0)
            {
                AddSuperMeter(-attack.superCost);
            }

            if (attack.cooldown > 0f)
            {
                // Con varios usos (Leo), la espera empieza al gastar el último.
                specialUsesSpent++;
                if (specialUsesSpent >= Mathf.Max(1, attack.charges))
                {
                    specialUsesSpent = 0;
                    specialCooldownTimer = attack.cooldown;
                }
            }

            Attack.StartAttack(attack);
            State = FighterState.Attacking;
        }

        // Elige Idle / Moving / Blocking / Jumping según lo que se esté pulsando.
        private void UpdateNeutralState()
        {
            if (!IsGrounded)
            {
                State = FighterState.Jumping;
                return;
            }

            if (State == FighterState.Blocking && stunTimer > 0f)
            {
                return; // Sigue bloqueando hasta que pase el "blockstun".
            }

            if (blockHeld && ControlEnabled)
            {
                State = FighterState.Blocking;
            }
            else if (Mathf.Abs(moveInput) > 0.01f && ControlEnabled)
            {
                State = FighterState.Moving;
            }
            else
            {
                State = FighterState.Idle;
            }
        }

        private void EnterKO()
        {
            Attack.CancelAttack();
            moveInput = 0f;
            blockHeld = false;
            stunTimer = 0f;
            State = FighterState.KO;
            KnockedOut?.Invoke();
        }

        private float GetMoveSpeed()
        {
            if (stats == null)
            {
                return 0f;
            }

            var walkingBackward = moveInput != 0f && (int)Mathf.Sign(moveInput) != FacingDirection;
            var speed = walkingBackward ? stats.moveSpeed * stats.backwardSpeedMultiplier : stats.moveSpeed;
            return InPhaseTwo ? speed * Character.phaseTwoSpeed : speed;
        }

        private bool CheckGrounded()
        {
            if (arena == null || arena.floor == null)
            {
                return false;
            }

            return body.linearVelocity.y <= 0.01f && bodyCollider.IsTouching(arena.floor);
        }

        private bool CanTurn()
        {
            return IsGrounded &&
                   (State == FighterState.Idle || State == FighterState.Moving || State == FighterState.Blocking);
        }

        private void FaceOpponent()
        {
            if (opponent == null)
            {
                return;
            }

            var dx = opponent.transform.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.05f)
            {
                FacingDirection = dx > 0f ? 1 : -1;
            }
        }

        // Evita que los dos luchadores queden uno dentro del otro.
        private void KeepApartFromOpponent()
        {
            if (opponent == null || opponent.body == null)
            {
                return;
            }

            // Durante una embestida se atraviesan (la moto de Pedro pasa de largo).
            if (IsDashing || opponent.IsDashing)
            {
                return;
            }

            var myPosition = body.position;
            var otherPosition = opponent.body.position;
            var minDistanceX = (bodyCollider.size.x + opponent.bodyCollider.size.x) * 0.5f;
            var minDistanceY = (bodyCollider.size.y + opponent.bodyCollider.size.y) * 0.5f;
            var dx = myPosition.x - otherPosition.x;

            if (Mathf.Abs(dx) >= minDistanceX || Mathf.Abs(myPosition.y - otherPosition.y) >= minDistanceY)
            {
                return;
            }

            float direction;
            if (!Mathf.Approximately(dx, 0f))
            {
                direction = Mathf.Sign(dx);
            }
            else
            {
                // Exactamente en el mismo punto: cada uno retrocede hacia su espalda.
                // Si miran al mismo lado, se desempata por nombre para que se separen.
                direction = opponent.FacingDirection != FacingDirection
                    ? -FacingDirection
                    : (string.CompareOrdinal(name, opponent.name) < 0 ? -1f : 1f);
            }

            // Cada luchador se mueve la mitad de lo necesario; entre los dos se separan por completo.
            var push = (minDistanceX - Mathf.Abs(dx)) * 0.5f;
            body.position = new Vector2(myPosition.x + direction * push, myPosition.y);
        }

        private void ClampInsideArena()
        {
            if (arena == null)
            {
                return;
            }

            var halfWidth = bodyCollider.size.x * 0.5f;
            var position = body.position;
            var clampedX = Mathf.Clamp(position.x, arena.LeftLimit + halfWidth, arena.RightLimit - halfWidth);

            if (!Mathf.Approximately(clampedX, position.x))
            {
                body.position = new Vector2(clampedX, position.y);

                var velocity = body.linearVelocity;
                velocity.x = 0f;
                body.linearVelocity = velocity;
            }
        }

        private void FindOpponent()
        {
            foreach (var fighter in FindObjectsByType<FighterController>(FindObjectsInactive.Exclude))
            {
                if (fighter != this)
                {
                    opponent = fighter;
                    return;
                }
            }
        }
    }
}
