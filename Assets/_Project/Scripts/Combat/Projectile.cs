using System.Collections.Generic;
using FightingRivals.Characters;
using FightingRivals.Data;
using UnityEngine;

namespace FightingRivals.Combat
{
    // Proyectil de un ataque especial (por ejemplo, la Onda Acústica de Leo).
    // No es un prefab: FighterAttack lo crea por código con Projectile.Spawn al empezar la fase activa.
    //   - Avanza en línea recta hacia donde mira el luchador.
    //   - Si toca al rival, el daño se aplica en CombatResolver (como cualquier golpe) y desaparece.
    //   - Si sale de la arena, desaparece.
    public class Projectile : MonoBehaviour
    {
        private readonly List<Collider2D> overlaps = new List<Collider2D>();

        private AttackData attack;
        private FighterController owner;
        private HitEffectData hitEffect;
        private SpriteRenderer spriteRenderer;
        private int direction;
        private float animationTimer;
        private Vector3 baseScale = Vector3.one;
        private float baseY;

        public static Projectile Spawn(AttackData attack, FighterController owner, HitEffectData hitEffect)
        {
            var direction = owner.FacingDirection;
            var start = owner.Body.position + new Vector2(attack.hitboxOffset.x * direction, attack.hitboxOffset.y);

            var gameObject = new GameObject("Proyectil " + attack.attackName);
            gameObject.transform.position = start;

            var projectile = gameObject.AddComponent<Projectile>();
            projectile.attack = attack;
            projectile.owner = owner;
            projectile.hitEffect = hitEffect;
            projectile.direction = direction;
            projectile.SetupSprite();
            return projectile;
        }

        private void SetupSprite()
        {
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();

            // Se dibuja encima del luchador que lo lanza.
            var ownerRenderer = owner.GetComponentInChildren<SpriteRenderer>();
            if (ownerRenderer != null)
            {
                spriteRenderer.sortingLayerID = ownerRenderer.sortingLayerID;
                spriteRenderer.sortingOrder = ownerRenderer.sortingOrder + 1;
            }

            var frames = attack.projectileFrames;
            if (frames == null || frames.Length == 0 || frames[0] == null)
            {
                return;
            }

            spriteRenderer.sprite = frames[0];
            spriteRenderer.flipX = direction < 0; // Los sprites miran a la derecha.

            // Escala para que mida projectileHeight de alto sin importar el tamaño del dibujo.
            var spriteHeight = frames[0].bounds.size.y;
            var scale = spriteHeight > 0f ? attack.projectileHeight / spriteHeight : 1f;
            baseScale = new Vector3(scale, scale, 1f);
            transform.localScale = baseScale;
        }

        private void Start()
        {
            baseY = transform.position.y;
        }

        private void Update()
        {
            Animate();
        }

        private void FixedUpdate()
        {
            transform.position += new Vector3(direction * attack.projectileSpeed * Time.fixedDeltaTime, 0f, 0f);

            if (IsOutsideArena())
            {
                Destroy(gameObject);
                return;
            }

            if (IsDestroyedByOpponent())
            {
                HitEffect.Spawn(hitEffect, transform.position, true);
                Destroy(gameObject);
                return;
            }

            CheckHit();
        }

        // El Tornado de Panchito (o cualquier ataque con destroysProjectiles) deshace el proyectil.
        private bool IsDestroyedByOpponent()
        {
            var rival = owner != null ? owner.opponent : null;
            if (rival == null || !rival.Attack.DestroysProjectiles)
            {
                return false;
            }

            var box = rival.Attack.CurrentAttack.GetWorldHitbox(rival.Body.position, rival.FacingDirection);
            var mine = new Rect((Vector2)transform.position - attack.hitboxSize * 0.5f, attack.hitboxSize);
            return box.Overlaps(mine);
        }

        private void Animate()
        {
            animationTimer += Time.deltaTime;

            // Movimiento de onda: sube y baja un poco y "late" (crece y se encoge).
            // Así se ve vivo aunque los cuadros del dibujo cambien poco.
            var wave = Mathf.Sin(animationTimer * 18f);
            var position = transform.position;
            position.y = baseY + wave * 0.08f;
            transform.position = position;
            var pulse = 1f + Mathf.Sin(animationTimer * 25f) * 0.08f;
            transform.localScale = new Vector3(baseScale.x * pulse, baseScale.y * (2f - pulse), 1f);

            var frames = attack.projectileFrames;
            if (frames == null || frames.Length < 2)
            {
                return;
            }

            var index = (int)(animationTimer * attack.projectileFramesPerSecond) % frames.Length;
            spriteRenderer.sprite = frames[index];
        }

        private void CheckHit()
        {
            Physics2D.OverlapBox(transform.position, attack.hitboxSize, 0f, ContactFilter2D.noFilter, overlaps);
            foreach (var hitCollider in overlaps)
            {
                var target = hitCollider.GetComponentInParent<FighterController>();
                if (target == null || target == owner)
                {
                    continue;
                }

                var result = CombatResolver.ResolveHit(owner, target, attack, true);
                if (result != HitResult.None)
                {
                    HitEffect.Spawn(hitEffect, transform.position, result == HitResult.Blocked);
                    Destroy(gameObject);
                    return;
                }
            }
        }

        private bool IsOutsideArena()
        {
            var arena = owner != null ? owner.arena : null;
            if (arena == null)
            {
                return Mathf.Abs(transform.position.x) > 30f;
            }

            var x = transform.position.x;
            return x < arena.LeftLimit - 1f || x > arena.RightLimit + 1f;
        }

        private void OnDrawGizmos()
        {
            if (attack != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireCube(transform.position, attack.hitboxSize);
            }
        }
    }
}
