using UnityEngine;

namespace FightingRivals.Data
{
    // Lista de todos los personajes jugables (en el orden en que aparecen en la selección).
    [CreateAssetMenu(fileName = "CharacterRoster", menuName = "Fighting Rivals/Lista de personajes")]
    public class CharacterRoster : ScriptableObject
    {
        public CharacterData[] characters;
    }
}
