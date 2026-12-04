using UnityEngine;

namespace FightingRivals.Combat
{
    // Oscurece el escenario un momento cuando alguien lanza su súper.
    // Es un rectángulo negro semitransparente delante del fondo y DETRÁS de los luchadores
    // (orden de dibujo: fondo -30 < oscuro -10 < luchadores 0), así los personajes resaltan.
    // Se crea por código con ScreenDarken.Show; no necesita estar en la escena.
    public class ScreenDarken : MonoBehaviour
    {
        private const float MaxAlpha = 0.65f;
        private const float FadeTime = 0.15f;

        private static ScreenDarken current;
        private static Sprite whiteSprite;

        private SpriteRenderer spriteRenderer;
        private float duration;
        private float timer;

        public static void Show(float seconds)
        {
            // Si ya hay uno (los dos lanzaron súper), solo se reinicia.
            if (current != null)
            {
                current.timer = 0f;
                current.duration = seconds;
                return;
            }

            var darkObject = new GameObject("PantallaOscura");
            var camera = Camera.main;
            var center = camera != null ? camera.transform.position : Vector3.zero;
            darkObject.transform.position = new Vector3(center.x, center.y, 0f);
            darkObject.transform.localScale = new Vector3(60f, 40f, 1f); // Más grande que la pantalla.

            current = darkObject.AddComponent<ScreenDarken>();
            current.duration = seconds;
            current.spriteRenderer = darkObject.AddComponent<SpriteRenderer>();
            current.spriteRenderer.sprite = GetWhiteSprite();
            current.spriteRenderer.color = new Color(0f, 0f, 0f, 0f);
            current.spriteRenderer.sortingOrder = -10;
        }

        // Sprite blanco de 1x1 unidad hecho por código (no hace falta ningún archivo).
        private static Sprite GetWhiteSprite()
        {
            if (whiteSprite == null)
            {
                var texture = new Texture2D(4, 4);
                var pixels = new Color[16];
                for (var i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = Color.white;
                }

                texture.SetPixels(pixels);
                texture.Apply();
                whiteSprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            }

            return whiteSprite;
        }

        private void Update()
        {
            timer += Time.deltaTime;

            // Aparece rápido, se mantiene y se desvanece al final.
            var fadeIn = Mathf.Clamp01(timer / FadeTime);
            var fadeOut = Mathf.Clamp01((duration - timer) / FadeTime);
            spriteRenderer.color = new Color(0f, 0f, 0f, MaxAlpha * Mathf.Min(fadeIn, fadeOut));

            if (timer >= duration)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (current == this)
            {
                current = null;
            }
        }
    }
}
