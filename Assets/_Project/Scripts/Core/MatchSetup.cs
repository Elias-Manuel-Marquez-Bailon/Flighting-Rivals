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

        // ---------- Modo prueba (solo desde "Probar pelea" en el editor) ----------
        // Sirven para ver bien los sprites de especiales y súper. En el juego normal quedan apagados.
        public static bool TestCpuIdle;          // La CPU se queda quieta (no camina, no ataca, no bloquea).
        public static bool TestFullSuper;        // El jugador siempre tiene la barra de súper llena.
        public static bool TestCpuAggressive;    // La CPU ataca sin parar y nunca bloquea (para probar la guardia de Alex).
        public static float TimeScale = 1f;      // 1 = normal, 0.5 = cámara lenta.

        public static void ClearTestMode()
        {
            TestCpuIdle = false;
            TestFullSuper = false;
            TestCpuAggressive = false;
            TimeScale = 1f;
        }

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
