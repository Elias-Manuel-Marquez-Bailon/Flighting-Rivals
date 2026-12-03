using UnityEngine;

namespace FightingRivals.Combat
{
    // Onda SOLO visual (no hace daño): sale del luchador, avanza, palpita y se desvanece.
    // La usa el súper de Leo para que se vean sus ondas musicales con cada golpe.
    public class EffectWave : MonoBehaviour
    {
        private const float Lifetime = 0.3f;     // Más corto = más rápido.
        private const float WaveHeight = 1.4f;

        private Sprite[] frames;
        private SpriteRenderer spriteRenderer;
        private Vector3 baseScale;
        private Vector2 velocity;
        private int direction;
        private float timer;

        // size: 1 = onda normal; menor = onda chica de los lados.
        // rise: cuánto sube (o baja, si es negativo) mientras avanza; 0 = recto.
        public static void Spawn(Sprite[] frames, Vector2 position, int direction, float travelDistance,
            float size = 1f, float rise = 0f)
        {
            var waveObject = new GameObject("Onda visual");
            waveObject.transform.position = position;

            var wave = waveObject.AddComponent<EffectWave>();
            wave.frames = frames;
            wave.direction = direction;
            wave.velocity = new Vector2(direction * travelDistance, rise) / Lifetime;
            wave.spriteRenderer = waveObject.AddComponent<SpriteRenderer>();
            wave.spriteRenderer.sprite = frames[0];
            wave.spriteRenderer.flipX = direction < 0;
            wave.spriteRenderer.sortingOrder = 60;

            var spriteHeight = frames[0].bounds.size.y;
            var scale = spriteHeight > 0f ? WaveHeight * size / spriteHeight : 1f;
            wave.baseScale = new Vector3(scale, scale, 1f);
            waveObject.transform.localScale = wave.baseScale * 0.6f;
        }

        private void Update()
        {
            timer += Time.deltaTime;
            var t = timer / Lifetime;

            transform.position += (Vector3)(velocity * Time.deltaTime);
            // Crece al salir y se desvanece al final.
            transform.localScale = baseScale * Mathf.Lerp(0.6f, 1.2f, t);
            spriteRenderer.sprite = frames[(int)(timer * 24f) % frames.Length];
            spriteRenderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01(2f * (1f - t)));

            if (timer >= Lifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}
