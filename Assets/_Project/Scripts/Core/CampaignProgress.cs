using UnityEngine;

namespace FightingRivals.Core
{
    // Guarda en el dispositivo las estrellas de cada punto del mapa (PlayerPrefs).
    // El progreso es por cuenta y por personaje: cada personaje de cada cuenta recorre el campus por su cuenta.
    //   0 estrellas = no se ha ganado ese punto.
    //   1 = ganó, 2 = ganó sin perder ronda, 3 = además con más de la mitad de vida.
    // Un punto está desbloqueado si es el primero o si ya se ganó el anterior.
    public static class CampaignProgress
    {
        // Puntos del mapa del campus (el último es el jefe).
        public const int NodeCount = 6;

        public static int GetStars(string account, string characterName, int nodeIndex)
        {
            return PlayerPrefs.GetInt(Key(account, characterName, nodeIndex), 0);
        }

        public static bool IsUnlocked(string account, string characterName, int nodeIndex)
        {
            return nodeIndex == 0 || GetStars(account, characterName, nodeIndex - 1) > 0;
        }

        // Solo se guarda si mejora el récord de ese punto.
        public static void SaveStars(string account, string characterName, int nodeIndex, int stars)
        {
            if (stars > GetStars(account, characterName, nodeIndex))
            {
                PlayerPrefs.SetInt(Key(account, characterName, nodeIndex), stars);
                PlayerPrefs.Save();
            }
        }

        public static void ResetCharacter(string account, string characterName, int nodeCount)
        {
            for (int i = 0; i < nodeCount; i++)
            {
                PlayerPrefs.DeleteKey(Key(account, characterName, i));
            }

            PlayerPrefs.Save();
        }

        // Sin cuenta (por ejemplo, "Probar pelea" desde el editor) se usa la clave vieja.
        private static string Key(string account, string characterName, int nodeIndex)
        {
            var prefix = string.IsNullOrEmpty(account) ? "Mapa_" : "Mapa_" + account + "_";
            return prefix + characterName + "_" + nodeIndex;
        }
    }
}
