using FightingRivals.Data;
using UnityEngine;

namespace FightingRivals.Combat
{
    // Reproduce una vez los cuadros de un HitEffectData y se destruye.
    // Se crea con HitEffect.Spawn(...) desde AttackHitbox cuando un golpe conecta.
    public class HitEffect : MonoBehaviour
    {
        private Sprite[] frames;
        private float framesPerSecond;
        private SpriteRenderer spriteRenderer;
        private float timer;

        // randomRotation = false para efectos que van sobre el piso (el terremoto de Panchito).
        public static void Spawn(HitEffectData data, Vector3 position, bool blocked, bool randomRotation = true)
        {
            if (data == null || data.frames == null || data.frames.Length == 0)
            {
                return;
            }

            var effectObject = new GameObject("EfectoImpacto");
            effectObject.transform.position = position;
            effectObject.transform.localScale = Vector3.one * data.scale;
            // Giro al azar para que no se vean todos los impactos iguales.
            if (randomRotation)
            {
                effectObject.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            }

            var effect = effectObject.AddComponent<HitEffect>();
            var useBlockFrames = blocked && data.blockFrames != null && data.blockFrames.Length > 0;
            effect.frames = useBlockFrames ? data.blockFrames : data.frames;
            effect.framesPerSecond = data.framesPerSecond;
            effect.spriteRenderer = effectObject.AddComponent<SpriteRenderer>();
            effect.spriteRenderer.sprite = effect.frames[0];
            effect.spriteRenderer.color = blocked ? data.blockColor : data.hitColor;
            effect.spriteRenderer.sortingOrder = 100; // Delante de los luchadores.
        }

        private void Update()
        {
            timer += Time.deltaTime;
            var frame = Mathf.FloorToInt(timer * framesPerSecond);
            if (frame >= frames.Length)
            {
                Destroy(gameObject);
                return;
            }

            spriteRenderer.sprite = frames[frame];
        }
    }
}
