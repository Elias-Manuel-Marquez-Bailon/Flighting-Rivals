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
        [Tooltip("Usos seguidos antes de que empiece el tiempo de espera (Leo = 3 ondas). 1 = espera después de cada uso.")]
        public int charges = 1;
        [Tooltip("Barra de súper que cuesta (0 = gratis; el súper cuesta la barra completa, 100).")]
        public int superCost = 0;

        [Header("Varios golpes / armadura / proyectiles (p. ej. Panchito)")]
        [Tooltip("Cuántas veces puede golpear al mismo rival durante la fase activa (Tornado = 4).")]
        public int hitCount = 1;
        [Tooltip("Golpes que aguanta sin ser interrumpido durante el arranque y la fase activa (recibe el daño igual).")]
        public int armorHits = 0;
        [Tooltip("Si está activo, destruye los proyectiles del rival que toque.")]
        public bool destroysProjectiles = false;

        [Header("Embestida (p. ej. Moto de Pedro)")]
        [Tooltip("Distancia que avanza el luchador durante la fase activa. Mientras avanza atraviesa al rival.")]
        public float dashDistance = 0f;
        [Tooltip("Si conecta, deja de avanzar (para que la ráfaga del súper le pegue completa).")]
        public bool stopDashOnHit = false;

        [Header("Efecto durante la fase activa (p. ej. llamarada de Pedro)")]
        [Tooltip("Cuadros que se dibujan sobre la hitbox mientras está activa (estirados a su ancho).")]
        public Sprite[] activeEffectFrames;
        [Tooltip("Cuánto crece ese efecto al final de la fase activa (1 = no crece). Crece desde su inicio (la boca).")]
        public float activeEffectGrow = 1f;
        [Tooltip("Cuadros de una onda que sale del luchador una vez por cada golpe (solo visual; p. ej. súper de Leo).")]
        public Sprite[] waveFrames;
        [Tooltip("Aura que rodea al luchador durante todo el ataque, detrás de él (p. ej. fuego del súper de Alex).")]
        public Sprite[] auraFrames;
        [Tooltip("Tamaño del aura (1 = mismo tamaño de pixel que el personaje).")]
        public float auraScale = 1f;
        [Tooltip("Efecto de impacto propio de este ataque (vacío = el efecto normal).")]
        public HitEffectData hitEffectOverride;
        [Tooltip("Dónde sale el efecto de impacto, medido desde el luchador (p. ej. su puño). (0,0) = en el borde del rival.")]
        public Vector2 impactOffset = Vector2.zero;

        [Header("Golpes desde todos lados (súper de Elias)")]
        [Tooltip("Invisible e intocable durante la fase activa (con destello al desaparecer y al reaparecer).")]
        public bool invisibleDuringActive = false;
        [Tooltip("Con cada golpe aparece una imagen fantasma del luchador en un lado distinto del rival.")]
        public Sprite[] ghostFrames;
        [Tooltip("Cada impacto sale en un punto distinto del cuerpo del rival.")]
        public bool scatterImpacts = false;

        [Header("Golpe final (súper de Panchito)")]
        [Tooltip("Daño del ÚLTIMO golpe de un ataque de varios golpes (0 = igual que los demás).")]
        public int finalHitDamage = 0;
        [Tooltip("Efecto en el piso con el golpe final (grietas y rocas).")]
        public HitEffectData finalHitEffect;
        [Tooltip("Segundos que tiembla la cámara con el golpe final (0 = no tiembla).")]
        public float finalHitShake = 0f;

        [Header("Contraataque (p. ej. Guardia del Dragón de Alex)")]
        [Tooltip("Si tiene un ataque aquí, este ataque es una GUARDIA: si lo golpean cuerpo a cuerpo durante " +
                 "la fase activa, no recibe daño y responde con este ataque. No sirve contra proyectiles ni súper.")]
        public AttackData counterAttack;

        [Header("Teletransporte (p. ej. Blink de Elias)")]
        [Tooltip("Si es mayor que 0: durante la fase activa es invisible e intocable y al terminarla " +
                 "reaparece detrás del rival a esta distancia. No golpea.")]
        public float teleportBehindDistance = 0f;
        [Tooltip("Efecto al desaparecer y al reaparecer (vacío = destello azul del bloqueo).")]
        public HitEffectData teleportEffect;

        [Header("Jalón (p. ej. Tentáculo de Oscar)")]
        [Tooltip("Si es mayor que 0 y el golpe conecta (no bloqueado), el rival es jalado hasta quedar a esta distancia.")]
        public float pullToDistance = 0f;

        [Tooltip("Ataque que sale solo cuando este conecta (no bloqueado), p. ej. el zarpazo tras el tentáculo de Oscar.")]
        public AttackData followUpOnHit;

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
        [Tooltip("Proyectiles que salen a la vez, en abanico (Lluvia de Exámenes = 3).")]
        public int projectileCount = 1;
        [Tooltip("Grados entre un proyectil y el siguiente del abanico.")]
        public float projectileSpreadAngle = 0f;
        [Tooltip("Grados por segundo que gira el proyectil (0 = no gira; las hojas del Sinodal giran).")]
        public float projectileSpin = 0f;
        [Tooltip("Si está activo, sube, baja y palpita (ondas de Leo). Apagado = avanza recto (onda del Sello).")]
        public bool projectileWobble = true;

        [Header("Sonidos (opcionales)")]
        [Tooltip("Suena al lanzar el ataque.")]
        public AudioClip swingSound;
        [Tooltip("Suena cuando el ataque conecta.")]
        public AudioClip hitSound;

        public float TotalDuration => startup + active + recovery;

        // Rectángulo de la hitbox en el mundo para un luchador en "position" mirando a "facing".
        public Rect GetWorldHitbox(Vector2 position, int facing)
        {
            var center = position + new Vector2(hitboxOffset.x * facing, hitboxOffset.y);
            return new Rect(center - hitboxSize * 0.5f, hitboxSize);
        }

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
