using System;
using FightingRivals.Combat;
using FightingRivals.Data;
using UnityEngine;

namespace FightingRivals.Characters
{
    // Controla el tiempo de un ataque en tres fases:
    //   1. Inicio (startup): el luchador se prepara, todavía no golpea.
    //   2. Activo (active): la hitbox está encendida y puede conectar.
    //   3. Recuperación (recovery): el luchador no puede actuar.
    public class FighterAttack : MonoBehaviour
    {
        public enum AttackPhase
        {
            None,
            Startup,
            Active,
            Recovery
        }

        [Tooltip("Hitbox hija del luchador. Si está vacía se busca automáticamente.")]
        public AttackHitbox hitbox;

        public event Action<AttackData> AttackStarted;

        public AttackData CurrentAttack { get; private set; }
        public AttackPhase Phase { get; private set; } = AttackPhase.None;
        public bool IsAttacking => CurrentAttack != null;
        public bool HasProjectile => projectile != null;

        private FighterController fighter;
        private float timer;
        private Projectile projectile;
        private StretchEffect stretch;
        private int armorLeft;

        // ¿Está en la fase activa de un ataque que destruye proyectiles? (Tornado de Panchito)
        public bool DestroysProjectiles => Phase == AttackPhase.Active && CurrentAttack != null && CurrentAttack.destroysProjectiles;

        // ¿Está en la ventana de una guardia (Guardia del Dragón)?
        public bool IsGuarding => Phase == AttackPhase.Active && CurrentAttack != null && CurrentAttack.counterAttack != null;

        // Gasta un golpe de armadura si le queda (solo durante el arranque y la fase activa).
        public bool TryUseArmor()
        {
            if (armorLeft <= 0 || (Phase != AttackPhase.Startup && Phase != AttackPhase.Active))
            {
                return false;
            }

            armorLeft--;
            return true;
        }

        private void Awake()
        {
            fighter = GetComponent<FighterController>();

            if (hitbox == null)
            {
                hitbox = GetComponentInChildren<AttackHitbox>(true);
            }
        }

        public void StartAttack(AttackData attack)
        {
            CurrentAttack = attack;
            timer = 0f;
            Phase = AttackPhase.Startup;
            armorLeft = attack.armorHits;
            RemoveStretch();
            if (attack.stretchSegment != null)
            {
                stretch = StretchEffect.Create(attack, fighter);
            }

            AttackStarted?.Invoke(attack);
        }

        public void CancelAttack()
        {
            if (hitbox != null)
            {
                hitbox.Deactivate();
            }

            CurrentAttack = null;
            Phase = AttackPhase.None;
            RemoveStretch();
        }

        // Destello al desaparecer/reaparecer: el efecto propio del ataque (eléctrico en Elias)
        // o, si no tiene, el destello azul del bloqueo.
        private void SpawnFlash()
        {
            var position = (Vector3)fighter.Body.position + Vector3.up * 0.3f;
            if (CurrentAttack != null && CurrentAttack.teleportEffect != null)
            {
                HitEffect.Spawn(CurrentAttack.teleportEffect, position, false);
            }
            else if (hitbox != null)
            {
                HitEffect.Spawn(hitbox.hitEffect, position, true);
            }
        }

        private void RemoveStretch()
        {
            if (stretch != null)
            {
                Destroy(stretch.gameObject);
                stretch = null;
            }
        }

        // Se usa al empezar una ronda nueva para que no quede un proyectil volando.
        public void DestroyProjectile()
        {
            if (projectile != null)
            {
                Destroy(projectile.gameObject);
                projectile = null;
            }
        }

        private void Update()
        {
            if (!IsAttacking)
            {
                return;
            }

            timer += Time.deltaTime;
            var attack = CurrentAttack;

            if (stretch != null)
            {
                stretch.SetAmount(GetStretchAmount(attack));
            }

            if (Phase == AttackPhase.Startup && timer >= attack.startup)
            {
                Phase = AttackPhase.Active;
                if (attack.counterAttack != null)
                {
                    // Guardia: solo espera a que lo golpeen (CombatResolver lanza el contraataque).
                }
                else if (attack.teleportBehindDistance > 0f)
                {
                    // Blink: destello al desaparecer; no hay golpe.
                    SpawnFlash();
                }
                else if (attack.kind == AttackKind.Projectile)
                {
                    // El proyectil sale de la mano y avanza solo; la hitbox del luchador no se usa.
                    projectile = Projectile.Spawn(attack, fighter, hitbox != null ? hitbox.hitEffect : null);
                }
                else if (hitbox != null)
                {
                    hitbox.Activate(attack, fighter);
                }
            }

            if (Phase == AttackPhase.Active && timer >= attack.startup + attack.active)
            {
                Phase = AttackPhase.Recovery;
                if (hitbox != null)
                {
                    hitbox.Deactivate();
                }

                if (attack.teleportBehindDistance > 0f)
                {
                    fighter.TeleportBehindOpponent(attack.teleportBehindDistance);
                    SpawnFlash();
                }
            }

            if (Phase == AttackPhase.Recovery && timer >= attack.TotalDuration)
            {
                CurrentAttack = null;
                Phase = AttackPhase.None;
                RemoveStretch();
                fighter.OnAttackFinished();
            }
        }

        // Cuánto está estirado el tentáculo: crece en el arranque, completo en la fase activa
        // y se recoge en la primera mitad de la recuperación.
        private float GetStretchAmount(AttackData attack)
        {
            if (timer < attack.startup)
            {
                // Empieza a salir a la mitad del arranque, así se estira más rápido.
                return attack.startup > 0f ? Mathf.Clamp01((timer / attack.startup - 0.5f) * 2f) : 1f;
            }

            if (timer < attack.startup + attack.active)
            {
                return 1f;
            }

            var retract = attack.recovery * 0.5f;
            var t = timer - attack.startup - attack.active;
            return retract > 0f ? Mathf.Clamp01(1f - t / retract) : 0f;
        }
    }
}
