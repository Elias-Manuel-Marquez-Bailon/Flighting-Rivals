using UnityEngine;

namespace FightingRivals.Core
{
    // Guarda en el dispositivo las estrellas de cada punto del mapa (PlayerPrefs).
    // El progreso es por personaje: cada uno recorre el campus por su cuenta.
    //   0 estrellas = no se ha ganado ese punto.
    //   1 = ganó, 2 = ganó sin perder ronda, 3 = además con más de la mitad de vida.
    // Un punto está desbloqueado si es el primero o si ya se ganó el anterior.
    public static class CampaignProgress
    {
        public static int GetStars(string characterName, int nodeIndex)
        {
            return PlayerPrefs.GetInt(Key(characterName, nodeIndex), 0);
        }

        public static bool IsUnlocked(string characterName, int nodeIndex)
        {
            return nodeIndex == 0 || GetStars(characterName, nodeIndex - 1) > 0;
        }

        // Solo se guarda si mejora el récord de ese punto.
        public static void SaveStars(string characterName, int nodeIndex, int stars)
        {
            if (stars > GetStars(characterName, nodeIndex))
            {
                PlayerPrefs.SetInt(Key(characterName, nodeIndex), stars);
                PlayerPrefs.Save();
            }
        }

        public static void ResetCharacter(string characterName, int nodeCount)
        {
            for (int i = 0; i < nodeCount; i++)
            {
                PlayerPrefs.DeleteKey(Key(characterName, i));
            }

            PlayerPrefs.Save();
        }

        private static string Key(string characterName, int nodeIndex)
        {
            return "Mapa_" + characterName + "_" + nodeIndex;
        }
    }
}
