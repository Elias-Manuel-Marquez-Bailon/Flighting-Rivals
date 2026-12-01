using FightingRivals.Data;

namespace FightingRivals.Core
{
    // Qué personajes pelean en la siguiente pelea.
    // La pantalla de selección lo llena y FightScene lo lee al cargar.
    // Si está vacío (null), cada luchador usa el personaje que ya tiene su prefab.
    //
    // Es estático a propósito: así sobrevive al cambio de escena.
    public static class MatchSetup
    {
        public static CharacterData PlayerCharacter;
        public static CharacterData CpuCharacter;

        public static void Clear()
        {
            PlayerCharacter = null;
            CpuCharacter = null;
        }
    }
}
