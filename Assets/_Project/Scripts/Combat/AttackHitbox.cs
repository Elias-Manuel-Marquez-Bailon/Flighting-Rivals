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
        private int hitsDone;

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
            hitsDone = 0;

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

                // ¿Es el último golpe de un ataque de varios golpes con golpe final?
                hitsDone++;
                var isFinalHit = attack.finalHitDamage > 0 && attack.hitCount > 1 && hitsDone >= attack.hitCount;
                var result = CombatResolver.ResolveHit(owner, target, attack, false, isFinalHit ? attack.finalHitDamage : -1);
                if (isFinalHit && result != HitResult.None)
                {
                    PlayFinalHit();
                }
                if (result != HitResult.None)
                {
                    // Un efecto propio (fuego de Alex) solo cuando conecta; al bloquear, el azul normal.
                    var effect = attack.hitEffectOverride != null && result == HitResult.Hit ? attack.hitEffectOverride : hitEffect;
                    HitEffect.Spawn(effect, GetImpactPoint(target), result == HitResult.Blocked);
                }

                if (result == HitResult.Hit && owner != null)
                {
                    owner.Attack.OnHitConnected();
                }

                // Imagen fantasma del atacante en un lado distinto del rival (súper de Elias).
                if (result != HitResult.None && attack.ghostFrames != null && attack.ghostFrames.Length > 0)
                {
                    SpawnGhostAround(target);
                }
            }
        }

        // Punto donde se ve el impacto: el borde del rival que mira al atacante, a la altura del golpe.
        private Vector3 GetImpactPoint(FighterController target)
        {
            // Golpes desde todos lados (Elias): un punto al azar del cuerpo del rival.
            if (attack.scatterImpacts)
            {
                var bounds = GetBodyBounds(target);
                return new Vector3(Random.Range(bounds.min.x, bounds.max.x), Random.Range(bounds.min.y + 0.3f, bounds.max.y - 0.2f), 0f);
            }

            // Punto propio del ataque (p. ej. el puño de Alex en su súper).
            if (attack.impactOffset != Vector2.zero)
            {
                return owner.Body.position + new Vector2(attack.impactOffset.x * owner.FacingDirection, attack.impactOffset.y);
            }

            var center = GetWorldCenter();
            var targetBounds = GetBodyBounds(target);
            var x = owner.FacingDirection > 0 ? targetBounds.min.x : targetBounds.max.x;
            return new Vector3(x, center.y, 0f);
        }

        // Golpe final: grietas y rocas en el piso frente al atacante y la cámara tiembla.
        private void PlayFinalHit()
        {
            var bodyCollider = owner.GetComponent<Collider2D>();
            var feetY = bodyCollider != null ? bodyCollider.bounds.min.y : owner.Body.position.y;
            var x = owner.Body.position.x + attack.hitboxOffset.x * owner.FacingDirection;
            HitEffect.Spawn(attack.finalHitEffect, new Vector3(x, feetY + 0.3f, 0f), false, false);

            if (attack.finalHitShake > 0f)
            {
                CameraShake.Shake(attack.finalHitShake, 0.25f);
            }
        }

        private int ghostSide;

        private void SpawnGhostAround(FighterController target)
        {
            var bounds = GetBodyBounds(target);
            var visual = owner.GetComponentInChildren<FighterVisual>();
            var pixelScale = visual != null ? Mathf.Abs(visual.transform.lossyScale.y) : 1f;

            // Va rotando: izquierda, derecha, arriba-izquierda, arriba-derecha...
            ghostSide = (ghostSide + 1) % 4;
            var fromLeft = ghostSide % 2 == 0;
            var high = ghostSide >= 2;
            var x = fromLeft ? bounds.min.x - 0.5f : bounds.max.x + 0.5f;
            var y = bounds.min.y + (high ? 1.4f : 0f);   // Los cuadros tienen el pivote en los pies.

            var frame = attack.ghostFrames[Random.Range(0, attack.ghostFrames.Length)];
            GhostImage.Spawn(frame, new Vector3(x, y, 0f), !fromLeft, pixelScale);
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
