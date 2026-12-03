using System.Collections.Generic;
using FightingRivals.Characters;
using FightingRivals.Data;
using UnityEngine;

namespace FightingRivals.Combat
{
    // Zona de golpe de un ataque. Va en un objeto hijo "Hitbox" del luchador.
    // Solo está encendida durante la fase activa del ataque y golpea a cada rival UNA sola vez por ataque.
    public class AttackHitbox : MonoBehaviour
    {
        [Tooltip("Muestra un rectángulo amarillo mientras la hitbox está activa (útil para probar).")]
        public bool showDebugHitbox = true;
        public SpriteRenderer debugRenderer;

        [Tooltip("Efecto que aparece donde conecta el golpe (amarillo) o el bloqueo (azul).")]
        public HitEffectData hitEffect;

        public bool IsActive => attack != null;

        private readonly List<FighterController> alreadyHit = new List<FighterController>();
        private readonly List<Collider2D> overlaps = new List<Collider2D>();
        private ContactFilter2D filter;
        private FighterController owner;
        private AttackData attack;
        private float hitTimer;

        private void Awake()
        {
            if (debugRenderer == null)
            {
                debugRenderer = GetComponent<SpriteRenderer>();
            }

            filter = ContactFilter2D.noFilter;
            SetDebugVisible(false);
        }

        public void Activate(AttackData attackData, FighterController attacker)
        {
            attack = attackData;
            owner = attacker;
            alreadyHit.Clear();
            hitTimer = 0f;

            UpdatePlacement();
            SetDebugVisible(showDebugHitbox);
            CheckHits();
        }

        public void Deactivate()
        {
            attack = null;
            SetDebugVisible(false);
        }

        private void FixedUpdate()
        {
            if (!IsActive)
            {
                return;
            }

            // Ataques de varios golpes (Tornado): cada cierto tiempo puede volver a golpear al mismo rival.
            if (attack.hitCount > 1)
            {
                hitTimer += Time.fixedDeltaTime;
                var interval = attack.active / attack.hitCount;
                if (hitTimer >= interval)
                {
                    hitTimer -= interval;
                    alreadyHit.Clear();
                }
            }

            UpdatePlacement();
            CheckHits();
        }

        private Vector2 GetWorldCenter()
        {
            var offset = new Vector2(attack.hitboxOffset.x * owner.FacingDirection, attack.hitboxOffset.y);
            return owner.Body.position + offset;
        }

        // Coloca el objeto (y su rectángulo de prueba) delante del luchador.
        private void UpdatePlacement()
        {
            transform.localPosition = new Vector3(attack.hitboxOffset.x * owner.FacingDirection, attack.hitboxOffset.y, 0f);
            transform.localScale = new Vector3(attack.hitboxSize.x, attack.hitboxSize.y, 1f);
        }

        private void CheckHits()
        {
            Physics2D.OverlapBox(GetWorldCenter(), attack.hitboxSize, 0f, filter, overlaps);

            foreach (var hitCollider in overlaps)
            {
                if (!IsActive)
                {
                    return;
                }

                var target = hitCollider.GetComponentInParent<FighterController>();
                if (target == null || target == owner || alreadyHit.Contains(target))
                {
                    continue;
                }

                alreadyHit.Add(target);
                var result = CombatResolver.ResolveHit(owner, target, attack);
                if (result != HitResult.None)
                {
                    HitEffect.Spawn(hitEffect, GetImpactPoint(target), result == HitResult.Blocked);
                }
            }
        }

        // Punto donde se ve el impacto: el borde del rival que mira al atacante, a la altura del golpe.
        private Vector3 GetImpactPoint(FighterController target)
        {
            var center = GetWorldCenter();
            var targetBounds = GetBodyBounds(target);
            var x = owner.FacingDirection > 0 ? targetBounds.min.x : targetBounds.max.x;
            return new Vector3(x, center.y, 0f);
        }

        private static Bounds GetBodyBounds(FighterController target)
        {
            var body = target.GetComponent<Collider2D>();
            return body != null ? body.bounds : new Bounds(target.transform.position, Vector3.one);
        }

        private void SetDebugVisible(bool visible)
        {
            if (debugRenderer != null)
            {
                debugRenderer.enabled = visible;
            }
        }

        private void OnDrawGizmos()
        {
            if (!IsActive || owner == null)
            {
                return;
            }

            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(GetWorldCenter(), attack.hitboxSize);
        }
    }
}
