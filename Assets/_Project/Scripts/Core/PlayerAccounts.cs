using System.Collections.Generic;
using UnityEngine;

namespace FightingRivals.Core
{
    // Cuentas de jugador guardadas en el dispositivo (PlayerPrefs). Una cuenta es solo un nombre.
    // Cada cuenta tiene su propio progreso del mapa por personaje (ver CampaignProgress):
    // Leo de "Ana" y Leo de "Luis" avanzan por separado, y Elias de "Ana" es independiente de su Leo.
    //
    // Puntaje total = suma de las estrellas de todos sus personajes.
    // Nivel = cuántos puntos del mapa lleva ganados su mejor personaje.
    public static class PlayerAccounts
    {
        public const int MaxAccounts = 6;
        public const int MaxNameLength = 12;

        private const string ListKey = "Cuentas_Lista";
        private const string Separator = "|";

        // Cuenta con la que se está jugando ahora (se elige en el menú principal).
        // Es estática para que sobreviva al cambio de escena.
        public static string Current;

        public static bool HasCurrent => !string.IsNullOrEmpty(Current);

        public static List<string> GetAll()
        {
            var list = new List<string>();
            var saved = PlayerPrefs.GetString(ListKey, "");
            foreach (var name in saved.Split(Separator[0]))
            {
                if (name.Length > 0)
                {
                    list.Add(name);
                }
            }

            return list;
        }

        // Limpia el nombre que escribió el jugador (espacios de más y caracteres no permitidos).
        public static string CleanName(string name)
        {
            if (name == null)
            {
                return "";
            }

            name = name.Replace(Separator, "").Replace("_", " ").Trim();
            return name.Length > MaxNameLength ? name.Substring(0, MaxNameLength).Trim() : name;
        }

        // Devuelve un mensaje de error, o null si la cuenta se creó bien.
        public static string Create(string name)
        {
            name = CleanName(name);
            var list = GetAll();

            if (name.Length == 0)
            {
                return "Escribe un nombre.";
            }

            if (Exists(list, name))
            {
                return "Ya existe una cuenta con ese nombre.";
            }

            if (list.Count >= MaxAccounts)
            {
                return "Máximo " + MaxAccounts + " cuentas.";
            }

            list.Add(name);
            PlayerPrefs.SetString(ListKey, string.Join(Separator, list));
            PlayerPrefs.Save();
            return null;
        }

        // Personaje con el que jugó la última vez (para dejarlo marcado en la selección).
        public static string GetLastCharacter(string account)
        {
            return PlayerPrefs.GetString("Cuenta_" + account + "_Ultimo", "");
        }

        public static void SetLastCharacter(string account, string characterName)
        {
            PlayerPrefs.SetString("Cuenta_" + account + "_Ultimo", characterName);
            AddPlayedCharacter(account, characterName);
            PlayerPrefs.Save();
        }

        // Personajes que la cuenta ya usó (para sumar su puntaje sin conocer la lista de personajes).
        public static List<string> GetPlayedCharacters(string account)
        {
            var list = new List<string>();
            foreach (var name in PlayerPrefs.GetString("Cuenta_" + account + "_Personajes", "").Split(Separator[0]))
            {
                if (name.Length > 0)
                {
                    list.Add(name);
                }
            }

            return list;
        }

        public static int GetTotalStars(string account)
        {
            int total = 0;
            foreach (var character in GetPlayedCharacters(account))
            {
                for (int i = 0; i < CampaignProgress.NodeCount; i++)
                {
                    total += CampaignProgress.GetStars(account, character, i);
                }
            }

            return total;
        }

        public static int GetLevel(string account)
        {
            int best = 0;
            foreach (var character in GetPlayedCharacters(account))
            {
                int won = 0;
                while (won < CampaignProgress.NodeCount && CampaignProgress.GetStars(account, character, won) > 0)
                {
                    won++;
                }

                best = Mathf.Max(best, won);
            }

            return best;
        }

        private static void AddPlayedCharacter(string account, string characterName)
        {
            var list = GetPlayedCharacters(account);
            if (!list.Contains(characterName))
            {
                list.Add(characterName);
                PlayerPrefs.SetString("Cuenta_" + account + "_Personajes", string.Join(Separator, list));
            }
        }

        private static bool Exists(List<string> list, string name)
        {
            foreach (var existing in list)
            {
                if (string.Equals(existing, name, System.StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
