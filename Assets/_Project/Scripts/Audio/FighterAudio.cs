using FightingRivals.Characters;
using FightingRivals.Data;
using UnityEngine;

namespace FightingRivals.Audio
{
    // Sonidos de UN luchador. Va en el objeto raíz del prefab del luchador.
    // Escucha lo que hace el luchador (saltar, atacar, recibir golpe...) y pide a AudioManager que suene.
    //
    // PARA EL EQUIPO DE AUDIO:
    //   - Los sonidos del ataque (al lanzarlo y al conectar) están en cada archivo de ataque
    //     (Assets/_Project/Data/Combat/LightAttack y HeavyAttack): campos "Swing Sound" y "Hit Sound".
    //   - Aquí van los sonidos propios del personaje.
    [RequireComponent(typeof(FighterController))]
    public class FighterAudio : MonoBehaviour
    {
        public AudioClip jumpClip;
        public AudioClip hurtClip;
        public AudioClip blockClip;
        public AudioClip knockoutClip;

        private FighterController fighter;

        private void Awake()
        {
            fighter = GetComponent<FighterController>();
        }

        private void OnEnable()
        {
            fighter.Jumped += OnJumped;
            fighter.HitReceived += OnHitReceived;
            fighter.HitBlocked += OnHitBlocked;
            fighter.KnockedOut += OnKnockedOut;
            fighter.GetComponent<FighterAttack>().AttackStarted += OnAttackStarted;
            fighter.GetComponent<FighterAttack>().ArmorAbsorbed += OnArmorAbsorbed;
        }

        private void OnDisable()
        {
            fighter.Jumped -= OnJumped;
            fighter.HitReceived -= OnHitReceived;
            fighter.HitBlocked -= OnHitBlocked;
            fighter.KnockedOut -= OnKnockedOut;
            fighter.GetComponent<FighterAttack>().AttackStarted -= OnAttackStarted;
            fighter.GetComponent<FighterAttack>().ArmorAbsorbed -= OnArmorAbsorbed;
        }

        private void OnJumped()
        {
            Play(jumpClip != null ? jumpClip : SfxLibrary.Get(SfxLibrary.Jump));
        }

        // Al lanzar: sonido propio del ataque (archivo con el mismo nombre que el asset) o el "whoosh" común.
        private void OnAttackStarted(AttackData attack)
        {
            if (attack.swingSound != null)
            {
                Play(attack.swingSound);
                return;
            }

            CharacterData character = fighter.Character;
            if (character != null && attack == character.superAttack)
            {
                Play(SfxLibrary.Get(SfxLibrary.SuperStart));
            }

            AudioClip own = SfxLibrary.Get(attack.name);

            // Ataques compartidos (LightAttack/HeavyAttack): se busca "<Personaje>_Pesado" o "<Personaje>_Ligero".
            if (own == null && character != null)
            {
                if (attack.name == "HeavyAttack") own = SfxLibrary.Get(character.name + "_Pesado");
                else if (attack.name == "LightAttack") own = SfxLibrary.Get(character.name + "_Ligero");
            }

            Play(own != null ? own : SfxLibrary.Get(IsHeavy(attack) ? SfxLibrary.HeavySwing : SfxLibrary.LightSwing));
        }

        private void OnHitReceived(AttackData attack)
        {
            AudioClip hit = attack.hitSound != null ? attack.hitSound : SfxLibrary.Get(attack.name + "_Impacto");
            Play(hit != null ? hit : SfxLibrary.Get(IsHeavy(attack) ? SfxLibrary.HeavyHit : SfxLibrary.LightHit));
            Play(hurtClip != null ? hurtClip : SfxLibrary.Get(SfxLibrary.Hurt));
        }

        private void OnHitBlocked(AttackData attack)
        {
            Play(blockClip != null ? blockClip : SfxLibrary.Get(SfxLibrary.Block));
        }

        private void OnKnockedOut()
        {
            Play(knockoutClip != null ? knockoutClip : SfxLibrary.Get(SfxLibrary.Knockout));
        }

        private void OnArmorAbsorbed()
        {
            Play(SfxLibrary.Get(SfxLibrary.Armor));
        }

        private static bool IsHeavy(AttackData attack)
        {
            return attack.damage >= SfxLibrary.HeavyDamageThreshold;
        }

        private static void Play(AudioClip clip)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx(clip);
            }
        }
    }
}
