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

        [Tooltip("Cuadros del Idle para el retrato animado de la selección.")]
        public Sprite[] idleFrames;

        [Tooltip("Parte del cuadro donde está el personaje (0 a 1, sin el espacio transparente). " +
                 "Sirve para centrarlo y que todos se vean del mismo tamaño en la selección.")]
        public Rect portraitBounds = new Rect(0f, 0f, 1f, 1f);

        [Header("Ataques propios del personaje")]
        [Tooltip("Vida propia (el jefe tiene 1500). 0 = la vida normal de FighterStats.")]
        public int maxHealth = 0;
        [Tooltip("Ataque ligero propio (botón J). Vacío = usa el ligero común de FighterStats.")]
        public AttackData lightAttack;
        [Tooltip("Ataque pesado propio (botón K). Vacío = usa el pesado común de FighterStats.")]
        public AttackData heavyAttack;
        [Tooltip("Ataque especial (botón E). Vacío = este personaje todavía no tiene especial.")]
        public AttackData specialAttack;
        [Tooltip("Súper (botón S). Cuesta la barra de súper completa.")]
        public AttackData superAttack;
        [Tooltip("Segundo especial que solo usa la CPU (Sello de Reprobado del jefe). Vacío = no tiene.")]
        public AttackData extraSpecialAttack;

        [Header("Jefe final (El Sinodal)")]
        [Tooltip("Jefe final: al empezar la pelea se anuncia \"¡JEFE FINAL!\".")]
        public bool isBoss = false;
        [Tooltip("Vida a la que empieza la fase 2 (barra doble). 0 = sin fase 2.")]
        public int phaseTwoHealth = 0;
        [Tooltip("Multiplicador de velocidad al caminar en la fase 2.")]
        public float phaseTwoSpeed = 1.2f;
        [Tooltip("Rayos que salen de su cuerpo durante la fase 2.")]
        public Sprite[] phaseTwoAuraFrames;

        [Tooltip("Habilidades que se muestran en la selección de personaje (solo informativo).")]
        public Ability[] abilities;
    }

    // Una habilidad para el panel "Habilidades" de la selección.
    [System.Serializable]
    public class Ability
    {
        public string name = "Habilidad";
        [Tooltip("Tipo: Ligero, Pesado, Bloqueo, Especial...")]
        public string type = "Ligero";
        [Tooltip("Ícono 1:1 (opcional; si está vacío se ve un cuadro de color).")]
        public Sprite icon;
    }
}
