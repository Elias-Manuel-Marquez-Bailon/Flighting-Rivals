using UnityEngine;

namespace FightingRivals.Data
{
    // Efecto visual que aparece cuando un golpe conecta (impacto) o es bloqueado.
    // Si hay blockFrames se usan para el bloqueo; si no, se usan los mismos cuadros pintados con blockColor.
    [CreateAssetMenu(fileName = "HitEffect", menuName = "Fighting Rivals/Efecto de impacto")]
    public class HitEffectData : ScriptableObject
    {
        [Tooltip("Cuadros del golpe que conecta.")]
        public Sprite[] frames;
        [Tooltip("Cuadros del golpe bloqueado (opcional).")]
        public Sprite[] blockFrames;
        public float framesPerSecond = 21f;

        [Tooltip("Tamaño del efecto (1 = tamaño original del sprite).")]
        public float scale = 1.5f;

        [Tooltip("Blanco = colores originales del sprite.")]
        public Color hitColor = Color.white;
        public Color blockColor = Color.white;
    }
}
