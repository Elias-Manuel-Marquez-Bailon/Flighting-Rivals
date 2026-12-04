using System;
using System.Collections.Generic;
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
        // Aguantó un golpe con armadura (FighterVisual parpadea en rojo).
        public event Action ArmorAbsorbed;

        public AttackData CurrentAttack { get; private set; }
        public AttackPhase Phase { get; private set; } = AttackPhase.None;
        public bool IsAttacking => CurrentAttack != null;
        // ¿Le queda algún proyectil volando? (Unity pone en null los destruidos.)
        public bool HasProjectile
        {
            get
            {
                projectiles.RemoveAll(p => p == null);
                return projectiles.Count > 0;
            }
        }

        private FighterController fighter;
        private float timer;
        private readonly List<Projectile> projectiles = new List<Projectile>();
        private StretchEffect stretch;
        private int armorLeft;
        private SpriteRenderer activeEffect;
        private float activeEffectBaseScale;
        private int wavesSpawned;
        private SpriteRenderer aura;
        private float auraTimer;

        // La embestida ya conectó y se detuvo (súper de Alex y Panchito).
        public bool DashStopped { get; private set; }

        // Remate automático pendiente (zarpazo de Oscar tras atrapar con el tentáculo).
        private AttackData pendingFollowUp;
        private float followUpTimer;
        private const float FollowUpMaxWait = 0.5f;

        // Lo llama AttackHitbox cuando el golpe conecta (no bloqueado).
        public void OnHitConnected()
        {
            if (CurrentAttack != null && CurrentAttack.followUpOnHit != null)
            {
                pendingFollowUp = CurrentAttack.followUpOnHit;
                followUpTimer = 0f;
            }

            if (CurrentAttack != null && CurrentAttack.stopDashOnHit)
            {
                DashStopped = true;
            }
        }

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
            ArmorAbsorbed?.Invoke();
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
            pendingFollowUp = null;
            timer = 0f;
            Phase = AttackPhase.Startup;
            armorLeft = attack.armorHits;
            DashStopped = false;
            wavesSpawned = 0;
            RemoveActiveEffect();
            RemoveAura();
            if (attack.auraFrames != null && attack.auraFrames.Length > 0)
            {
                CreateAura(attack);
            }

            // Súper: pantalla oscura 1 s y aviso.
            if (attack.superCost > 0)
            {
                ScreenDarken.Show(1f);
                FloatingText.Spawn("¡SÚPER!", (Vector3)fighter.Body.position + Vector3.up * 2.6f, new Color(1f, 0.85f, 0.1f));
            }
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
            pendingFollowUp = null;
            Phase = AttackPhase.None;
            RemoveStretch();
            RemoveActiveEffect();
            RemoveAura();
        }

        // Lanza el remate cuando el rival jalado ya está a su alcance (o tras una espera máxima).
        private void UpdateFollowUp()
        {
            if (pendingFollowUp == null)
            {
                return;
            }

            followUpTimer += Time.deltaTime;
            var rival = fighter.opponent;
            var distance = rival != null ? Mathf.Abs(rival.Body.position.x - fighter.Body.position.x) : 0f;
            if (distance <= pendingFollowUp.Reach - 0.2f || followUpTimer >= FollowUpMaxWait)
            {
                var followUp = pendingFollowUp;
                pendingFollowUp = null;
                fighter.StartFollowUp(followUp);
            }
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

        // Efecto que acompaña la fase activa (llamarada de Pedro): se estira al ancho de la hitbox.
        private void CreateActiveEffect(AttackData attack)
        {
            var effectObject = new GameObject("Efecto " + attack.attackName);
            effectObject.transform.SetParent(transform, false);
            effectObject.transform.localPosition = new Vector3(attack.hitboxOffset.x * fighter.FacingDirection, attack.hitboxOffset.y, 0f);

            activeEffect = effectObject.AddComponent<SpriteRenderer>();
            activeEffect.sprite = attack.activeEffectFrames[0];
            activeEffect.flipX = fighter.FacingDirection < 0;
            activeEffect.sortingOrder = 50;

            var spriteWidth = attack.activeEffectFrames[0].bounds.size.x;
            // Empieza más chico y al crecer termina del largo de la hitbox.
            var startWidth = attack.hitboxSize.x / Mathf.Max(1f, attack.activeEffectGrow);
            activeEffectBaseScale = spriteWidth > 0f ? startWidth / spriteWidth : 1f;
            effectObject.transform.localScale = new Vector3(activeEffectBaseScale, activeEffectBaseScale, 1f);
        }

        private void UpdateActiveEffect(AttackData attack)
        {
            if (activeEffect == null || attack.activeEffectFrames == null)
            {
                return;
            }

            var t = Mathf.Clamp01((timer - attack.startup) / Mathf.Max(0.01f, attack.active));
            var index = Mathf.Min(attack.activeEffectFrames.Length - 1, (int)(t * attack.activeEffectFrames.Length));
            activeEffect.sprite = attack.activeEffectFrames[index];

            // Crece mientras sale, sin despegarse de su inicio (la boca de Pedro).
            var grow = Mathf.Lerp(1f, attack.activeEffectGrow, t);
            var scale = activeEffectBaseScale * grow;
            activeEffect.transform.localScale = new Vector3(scale, scale, 1f);
            var startX = attack.hitboxOffset.x - attack.hitboxSize.x * 0.5f;
            var centerX = startX + attack.hitboxSize.x / Mathf.Max(1f, attack.activeEffectGrow) * grow * 0.5f;
            activeEffect.transform.localPosition = new Vector3(centerX * fighter.FacingDirection, attack.hitboxOffset.y, 0f);
        }

        // Ondas visuales repartidas en la fase activa: una por cada golpe (súper de Leo).
        private void SpawnWaves(AttackData attack)
        {
            if (Phase != AttackPhase.Active || attack.waveFrames == null || attack.waveFrames.Length == 0)
            {
                return;
            }

            var total = Mathf.Max(1, attack.hitCount);
            var due = Mathf.Min(total, 1 + (int)((timer - attack.startup) / (attack.active / total)));
            while (wavesSpawned < due)
            {
                var start = fighter.Body.position + new Vector2(
                    (attack.hitboxOffset.x - attack.hitboxSize.x * 0.5f) * fighter.FacingDirection, attack.hitboxOffset.y);
                // Alternan un poco de altura para que no se vean todas iguales.
                start.y += (wavesSpawned % 2 == 0 ? 0.25f : -0.25f);
                EffectWave.Spawn(attack.waveFrames, start, fighter.FacingDirection, attack.hitboxSize.x);
                // Dos ondas chicas en diagonal (arriba y abajo) para que se vea como explosión.
                EffectWave.Spawn(attack.waveFrames, start, fighter.FacingDirection, attack.hitboxSize.x * 0.7f, 0.55f, 1.2f);
                EffectWave.Spawn(attack.waveFrames, start, fighter.FacingDirection, attack.hitboxSize.x * 0.7f, 0.55f, -1.0f);
                wavesSpawned++;
            }
        }

        // Aura detrás del luchador, apoyada en sus pies y con el mismo tamaño de pixel que él.
        private void CreateAura(AttackData attack)
        {
            var visual = GetComponentInChildren<FighterVisual>();
            var visualRenderer = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
            var pixelScale = (visual != null ? Mathf.Abs(visual.transform.lossyScale.y) : 1f) * attack.auraScale;

            var auraObject = new GameObject("Aura " + attack.attackName);
            auraObject.transform.SetParent(transform, false);
            auraObject.transform.localScale = new Vector3(pixelScale, pixelScale, 1f);

            aura = auraObject.AddComponent<SpriteRenderer>();
            aura.sprite = attack.auraFrames[0];
            aura.sortingOrder = visualRenderer != null ? visualRenderer.sortingOrder - 1 : -1;

            // Los pies están en la base del objeto Visual; el sprite del aura tiene el pivote al centro.
            var feetY = visual != null ? visual.transform.localPosition.y : 0f;
            var halfHeight = attack.auraFrames[0].bounds.size.y * pixelScale * 0.5f;
            auraObject.transform.localPosition = new Vector3(0f, feetY + halfHeight * 0.72f, 0f);
            auraTimer = 0f;
        }

        private void UpdateAura(AttackData attack)
        {
            if (aura == null)
            {
                return;
            }

            auraTimer += Time.deltaTime;
            aura.sprite = attack.auraFrames[(int)(auraTimer * 12f) % attack.auraFrames.Length];
        }

        private void RemoveAura()
        {
            if (aura != null)
            {
                Destroy(aura.gameObject);
                aura = null;
            }
        }

        private void RemoveActiveEffect()
        {
            if (activeEffect != null)
            {
                Destroy(activeEffect.gameObject);
                activeEffect = null;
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
            foreach (var projectile in projectiles)
            {
                if (projectile != null)
                {
                    Destroy(projectile.gameObject);
                }
            }

            projectiles.Clear();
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

            UpdateFollowUp();
            if (CurrentAttack != attack)
            {
                return; // Empezó el remate.
            }

            UpdateActiveEffect(attack);
            SpawnWaves(attack);
            UpdateAura(attack);

            if (Phase == AttackPhase.Startup && timer >= attack.startup)
            {
                Phase = AttackPhase.Active;
                if (attack.invisibleDuringActive)
                {
                    // Súper de Elias: desaparece con destello pero SÍ golpea.
                    SpawnFlash();
                }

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
                    // Con varios (Lluvia de Exámenes) salen en abanico, centrados en la línea recta.
                    var count = Mathf.Max(1, attack.projectileCount);
                    for (var i = 0; i < count; i++)
                    {
                        var angle = (i - (count - 1) * 0.5f) * attack.projectileSpreadAngle;
                        projectiles.Add(Projectile.Spawn(attack, fighter, hitbox != null ? hitbox.hitEffect : null, angle));
                    }
                }
                else if (hitbox != null)
                {
                    hitbox.Activate(attack, fighter);
                }

                if (attack.activeEffectFrames != null && attack.activeEffectFrames.Length > 0)
                {
                    CreateActiveEffect(attack);
                }
            }

            if (Phase == AttackPhase.Active && timer >= attack.startup + attack.active)
            {
                Phase = AttackPhase.Recovery;
                if (hitbox != null)
                {
                    hitbox.Deactivate();
                }

                RemoveActiveEffect();

                if (attack.teleportBehindDistance > 0f)
                {
                    fighter.TeleportBehindOpponent(attack.teleportBehindDistance);
                    SpawnFlash();
                }
                else if (attack.invisibleDuringActive)
                {
                    SpawnFlash(); // Reaparece.
                }
            }

            if (Phase == AttackPhase.Recovery && timer >= attack.TotalDuration)
            {
                CurrentAttack = null;
                Phase = AttackPhase.None;
                RemoveStretch();
                RemoveActiveEffect();
                RemoveAura();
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
