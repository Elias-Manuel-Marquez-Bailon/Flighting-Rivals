using FightingRivals.Core;
using UnityEngine;

namespace FightingRivals.Arena
{
    // Anima el fondo del escenario cambiando de sprite en bucle (fuente, hojas, etc.).
    // Va en el objeto "StageBackground" junto a su SpriteRenderer.
    [RequireComponent(typeof(SpriteRenderer))]
    public class StageBackgroundAnimator : MonoBehaviour
    {
        [Tooltip("Cuadros de la animación en orden.")]
        public Sprite[] frames;
        [Tooltip("Cuadros por segundo.")]
        public float framesPerSecond = 8f;

        private SpriteRenderer spriteRenderer;
        private float timer;
        private int currentFrame;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();

            // Si el mapa eligió un escenario, se usa ese en lugar del que trae la escena.
            var stage = MatchSetup.Stage;
            if (stage != null && stage.frames != null && stage.frames.Length > 0)
            {
                frames = stage.frames;
                framesPerSecond = stage.framesPerSecond;
                spriteRenderer.sprite = frames[0];
            }
        }

        private void Update()
        {
            if (frames == null || frames.Length < 2 || framesPerSecond <= 0f)
            {
                return;
            }

            timer += Time.deltaTime;
            float frameDuration = 1f / framesPerSecond;
            while (timer >= frameDuration)
            {
                timer -= frameDuration;
                currentFrame = (currentFrame + 1) % frames.Length;
                spriteRenderer.sprite = frames[currentFrame];
            }
        }
    }
}
