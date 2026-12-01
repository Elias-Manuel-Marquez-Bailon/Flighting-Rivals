using UnityEngine;

namespace FightingRivals.Data
{
    // Un personaje jugable: cómo se ve en combate.
    // Lo genera el menú "Fighting Rivals > Sprites en combate..." en Assets/_Project/Data/Characters/.
    // La pantalla de selección elige uno y FighterVisual lo aplica al empezar la pelea.
    [CreateAssetMenu(fileName = "NewCharacter", menuName = "Fighting Rivals/Personaje")]
    public class CharacterData : ScriptableObject
    {
        public string displayName = "Personaje";

        [Tooltip("Animator Controller con Idle, Caminar, ataques, etc.")]
        public RuntimeAnimatorController animator;

        [Tooltip("Escala del objeto Visual para que todos los personajes midan lo mismo.")]
        public float visualScale = 1f;

        [Tooltip("Primer cuadro de Idle (se usa en la selección y antes de que arranque el Animator).")]
        public Sprite idleSprite;
    }
}
