using UnityEngine;

namespace FightingRivals.Combat
{
    // Imagen fantasma de un luchador: aparece un instante (azul eléctrico) y se desvanece.
    // La usa el súper de Elias para que parezca que golpea desde todos lados a gran velocidad.
    // Solo es visual; se crea por código con GhostImage.Spawn.
    public class GhostImage : MonoBehaviour
    {
        private const float Lifetime = 0.18f;
        private static readonly Color GhostColor = new Color(0.55f, 0.85f, 1f, 0.9f);

        private SpriteRenderer spriteRenderer;
        private float timer;

        // facingLeft = true si el fantasma mira a la izquierda (los sprites miran a la derecha).
        public static void Spawn(Sprite sprite, Vector3 position, bool facingLeft, float scale)
        {
            var ghostObject = new GameObject("Fantasma");
            ghostObject.transform.position = position;
            ghostObject.transform.localScale = new Vector3(scale, scale, 1f);

            var ghost = ghostObject.AddComponent<GhostImage>();
            ghost.spriteRenderer = ghostObject.AddComponent<SpriteRenderer>();
            ghost.spriteRenderer.sprite = sprite;
            ghost.spriteRenderer.flipX = facingLeft;
            ghost.spriteRenderer.color = GhostColor;
            ghost.spriteRenderer.sortingOrder = 40;
        }

        private void Update()
        {
            timer += Time.deltaTime;
            var alpha = GhostColor.a * Mathf.Clamp01(1f - timer / Lifetime);
            spriteRenderer.color = new Color(GhostColor.r, GhostColor.g, GhostColor.b, alpha);

            if (timer >= Lifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}
