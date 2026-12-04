using UnityEngine;

namespace FightingRivals.Data
{
    // Un escenario de pelea: los cuadros del fondo animado.
    // Los genera el menú "Fighting Rivals > Fondos > Crear datos de escenarios" en Assets/_Project/Data/Stages/.
    [CreateAssetMenu(fileName = "NewStage", menuName = "Fighting Rivals/Escenario")]
    public class StageData : ScriptableObject
    {
        public string displayName = "Escenario";

        [Tooltip("Cuadros del fondo animado en orden.")]
        public Sprite[] frames;

        public float framesPerSecond = 8f;
    }
}
