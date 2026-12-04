using System.Collections.Generic;
using UnityEngine;

namespace FightingRivals.Audio
{
    // Busca efectos de sonido por nombre en Assets/_Project/Audio/SFX/Resources/SFX/ (y subcarpetas).
    // Así no hay que arrastrar cada sonido a prefabs, escenas o ataques:
    //   - Un ataque suena con el archivo que se llama igual que su asset (ej. "Leo_Super").
    //   - Al conectar, busca "<ataque>_Impacto"; si no existe usa el golpe común.
    // Si un campo de sonido ya tiene clip asignado en el Inspector, ese tiene prioridad.
    public static class SfxLibrary
    {
        public const string LightSwing = "01_lanzar_ligero";
        public const string LightHit = "02_golpe_ligero";
        public const string HeavySwing = "03_lanzar_fuerte";
        public const string HeavyHit = "04_golpe_fuerte";
        public const string Block = "05_bloqueo";
        public const string Hurt = "06_recibir_dano";
        public const string Jump = "07_salto";
        public const string Knockout = "08_KO";
        public const string Armor = "09_armadura";
        public const string UIClick = "Seleccionar-boton";
        public const string UIClickFallback = "10_clic_menu";
        public const string CardHover = "Pasar-recuadros";
        public const string SuperStart = "11_activar_super";

        // A partir de este daño un golpe suena como "fuerte".
        public const int HeavyDamageThreshold = 90;

        private static Dictionary<string, AudioClip> clips;

        public static AudioClip Get(string clipName)
        {
            if (clips == null)
            {
                clips = new Dictionary<string, AudioClip>();
                foreach (AudioClip clip in Resources.LoadAll<AudioClip>("SFX"))
                {
                    clips[clip.name] = clip;
                }
            }

            return clipName != null && clips.TryGetValue(clipName, out AudioClip found) ? found : null;
        }
    }
}
