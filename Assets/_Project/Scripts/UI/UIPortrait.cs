using FightingRivals.Data;
using UnityEngine;
using UnityEngine.UI;

namespace FightingRivals.UI
{
    // Muestra a un personaje dentro de un recuadro de la UI (carta o retrato grande):
    // lo centra, lo hace llenar el recuadro sin contar el espacio transparente del sprite
    // y, si "animate" está activo, reproduce su Idle en bucle.
    // Va en un Image hijo del recuadro (el padre define el espacio disponible).
    [RequireComponent(typeof(Image))]
    public class UIPortrait : MonoBehaviour
    {
        public bool animate = true;
        public float framesPerSecond = 8f;
        [Tooltip("Margen en píxeles dentro del recuadro.")]
        public float padding = 10f;

        private Image image;
        private Sprite[] frames;
        private int currentFrame;
        private float timer;

        private void Awake()
        {
            image = GetComponent<Image>();
            image.preserveAspect = false;
            image.raycastTarget = false;
        }

        public void Show(CharacterData character)
        {
            if (image == null)
            {
                Awake();
            }

            frames = character != null && character.idleFrames != null && character.idleFrames.Length > 0
                ? character.idleFrames
                : character != null && character.idleSprite != null ? new[] { character.idleSprite } : null;

            image.enabled = frames != null;
            if (frames == null)
            {
                return;
            }

            currentFrame = 0;
            timer = 0f;
            image.sprite = frames[0];
            Fit(frames[0], character.portraitBounds);
        }

        private void Update()
        {
            if (!animate || frames == null || frames.Length < 2 || framesPerSecond <= 0f)
            {
                return;
            }

            timer += Time.deltaTime;
            if (timer >= 1f / framesPerSecond)
            {
                timer = 0f;
                currentFrame = (currentFrame + 1) % frames.Length;
                image.sprite = frames[currentFrame];
            }
        }

        // Escala el Image para que la parte visible del personaje (bounds) llene el recuadro padre
        // y la mueve para que esa parte quede centrada.
        private void Fit(Sprite sprite, Rect bounds)
        {
            var area = ((RectTransform)transform.parent).rect.size - Vector2.one * (padding * 2f);
            var spriteSize = sprite.rect.size;
            var visibleSize = new Vector2(bounds.width * spriteSize.x, bounds.height * spriteSize.y);
            if (visibleSize.x <= 0f || visibleSize.y <= 0f)
            {
                return;
            }

            float scale = Mathf.Min(area.x / visibleSize.x, area.y / visibleSize.y);
            var size = spriteSize * scale;

            var rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2((0.5f - bounds.center.x) * size.x, (0.5f - bounds.center.y) * size.y);
        }
    }
}
