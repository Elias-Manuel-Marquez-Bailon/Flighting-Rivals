using UnityEngine;

namespace FightingRivals.Data
{
    // Normal: golpe con la hitbox del luchador. Projectile: lanza un proyectil que avanza solo.
    public enum AttackKind
    {
        Normal,
        Projectile
    }

    // Datos de UN ataque (ligero, pesado...). Se crea como archivo en Assets/_Project/Data/Combat/
    // y se puede ajustar desde el Inspector sin tocar código.
    [CreateAssetMenu(fileName = "NewAttack", menuName = "Fighting Rivals/Datos de ataque")]
    public class AttackData : ScriptableObject
    {
        [Header("Identidad")]
        public string attackName = "Ataque";

        [Header("Daño")]
        public int damage = 50;

        [Header("Daño según la distancia (p. ej. Látigo de Oscar)")]
        [Tooltip("Daño en la punta del alcance. 0 = siempre hace el daño normal.")]
        public int farDamage = 0;
        [Tooltip("Hasta esta distancia entre los luchadores hace el daño completo; más lejos va bajando hasta farDamage.")]
        public float fullDamageDistance = 2f;

        [Header("Tiempos (segundos)")]
        [Tooltip("Tiempo antes de que el golpe pueda conectar.")]
        public float startup = 0.08f;
        [Tooltip("Tiempo durante el cual la hitbox está activa.")]
        public float active = 0.1f;
        [Tooltip("Tiempo después del golpe en que el luchador no puede actuar.")]
        public float recovery = 0.2f;

        [Header("Hitbox (relativa al luchador mirando a la derecha)")]
        public Vector2 hitboxOffset = new Vector2(0.9f, 0.2f);
        public Vector2 hitboxSize = new Vector2(0.8f, 0.5f);

        [Header("Reacción del rival")]
        [Tooltip("Segundos que el rival queda aturdido al recibir el golpe.")]
        public float hitstun = 0.3f;
        [Tooltip("Segundos que el rival queda inmóvil si bloquea el golpe.")]
        public float blockstun = 0.15f;
        [Tooltip("Velocidad con la que el golpe empuja al rival.")]
        public float knockback = 3f;

        [Header("Especial / súper")]
        [Tooltip("Normal = golpe cuerpo a cuerpo. Projectile = lanza un proyectil (usa Hitbox como tamaño y punto de salida).")]
        public AttackKind kind = AttackKind.Normal;
        [Tooltip("Segundos de espera antes de poder usarlo otra vez (0 = sin espera).")]
        public float cooldown = 0f;
        [Tooltip("Barra de súper que cuesta (0 = gratis; el súper cuesta la barra completa, 100).")]
        public int superCost = 0;

        [Header("Embestida (p. ej. Moto de Pedro)")]
        [Tooltip("Distancia que avanza el luchador durante la fase activa. Mientras avanza atraviesa al rival.")]
        public float dashDistance = 0f;

        [Header("Jalón (p. ej. Tentáculo de Oscar)")]
        [Tooltip("Si es mayor que 0 y el golpe conecta (no bloqueado), el rival es jalado hasta quedar a esta distancia.")]
        public float pullToDistance = 0f;

        [Header("Extremidad que se estira (p. ej. tentáculo)")]
        [Tooltip("Tramo que se repite desde el inicio de la hitbox hasta la punta. Vacío = no se dibuja nada.")]
        public Sprite stretchSegment;
        [Tooltip("Pieza final (la punta).")]
        public Sprite stretchTip;

        [Header("Proyectil (solo si kind = Projectile)")]
        public Sprite[] projectileFrames;
        [Tooltip("Velocidad en unidades por segundo.")]
        public float projectileSpeed = 9f;
        [Tooltip("Altura con la que se ve el proyectil (unidades del mundo).")]
        public float projectileHeight = 0.9f;
        public float projectileFramesPerSecond = 12f;

        [Header("Sonidos (opcionales)")]
        [Tooltip("Suena al lanzar el ataque.")]
        public AudioClip swingSound;
        [Tooltip("Suena cuando el ataque conecta.")]
        public AudioClip hitSound;

        public float TotalDuration => startup + active + recovery;

        // Hasta dónde llega la hitbox, medido desde el centro del luchador.
        public float Reach => Mathf.Abs(hitboxOffset.x) + hitboxSize.x * 0.5f + dashDistance;

        // Daño según la distancia: completo de cerca y baja poco a poco hasta farDamage en la punta.
        public int GetDamage(float distance)
        {
            if (farDamage <= 0 || Reach <= fullDamageDistance)
            {
                return damage;
            }

            var t = Mathf.Clamp01((distance - fullDamageDistance) / (Reach - fullDamageDistance));
            return Mathf.RoundToInt(Mathf.Lerp(damage, farDamage, t));
        }
    }
}
