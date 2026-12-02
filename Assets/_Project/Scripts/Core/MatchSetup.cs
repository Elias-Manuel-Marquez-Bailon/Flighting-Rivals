using FightingRivals.Data;

namespace FightingRivals.Core
{
    // Qué personajes pelean en la siguiente pelea, en qué escenario y desde qué punto del mapa.
    // El mapa (y luego la selección) lo llena y FightScene lo lee al cargar.
    // Si algo está vacío (null), FightScene usa lo que ya tiene la escena.
    //
    // Es estático a propósito: así sobrevive al cambio de escena.
    public static class MatchSetup
    {
        public static CharacterData PlayerCharacter;
        public static CharacterData CpuCharacter;
        public static StageData Stage;

        // Punto del mapa que se está jugando (0 = primero). -1 = pelea suelta, sin mapa.
        public static int MapNodeIndex = -1;

        // Estrellas ganadas en la última pelea (0 si se perdió). Lo llena RoundManager.
        public static int LastStars;

        public static bool IsFromMap => MapNodeIndex >= 0;

        public static void Clear()
        {
            PlayerCharacter = null;
            CpuCharacter = null;
            Stage = null;
            MapNodeIndex = -1;
            LastStars = 0;
        }
    }
}
