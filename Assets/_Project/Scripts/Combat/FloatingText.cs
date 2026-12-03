using UnityEngine;

namespace FightingRivals.Combat
{
    // Texto que aparece sobre un luchador, sube un poco y se desvanece (por ejemplo "¡CONTRA!").
    // Se crea por código con FloatingText.Spawn; no necesita prefab ni Canvas.
    public class FloatingText : MonoBehaviour
    {
        private const float Duration = 0.9f;
        private const float RiseSpeed = 1.2f;

        private TextMesh textMesh;
        private Color color;
        private float timer;

        public static void Spawn(string message, Vector3 position, Color color)
        {
            var textObject = new GameObject("Texto " + message);
            textObject.transform.position = position;

            var text = textObject.AddComponent<FloatingText>();
            text.color = color;
            text.textMesh = textObject.AddComponent<TextMesh>();
            text.textMesh.text = message;
            text.textMesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.textMesh.fontSize = 64;
            text.textMesh.characterSize = 0.08f;
            text.textMesh.fontStyle = FontStyle.Bold;
            text.textMesh.anchor = TextAnchor.MiddleCenter;
            text.textMesh.color = color;

            var meshRenderer = textObject.GetComponent<MeshRenderer>();
            meshRenderer.material = text.textMesh.font.material;
            meshRenderer.sortingOrder = 200; // Delante de todo.
        }

        private void Update()
        {
            timer += Time.deltaTime;
            transform.position += Vector3.up * RiseSpeed * Time.deltaTime;

            // Se desvanece en la segunda mitad.
            var alpha = Mathf.Clamp01(2f * (1f - timer / Duration));
            textMesh.color = new Color(color.r, color.g, color.b, alpha);

            if (timer >= Duration)
            {
                Destroy(gameObject);
            }
        }
    }
}
