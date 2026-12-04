using FightingRivals.Characters;
using FightingRivals.Data;

namespace FightingRivals.Combat
{
    // ÚNICO lugar donde se decide qué pasa cuando un golpe conecta:
    // ¿lo bloqueó? ¿cuánto daño recibe? Ningún otro script aplica daño.
    public enum HitResult
    {
        None,
        Hit,
        Blocked
    }

    public static class CombatResolver
    {
        // isProjectile = true cuando el golpe viene de un proyectil (la guardia de Alex no lo detiene).
        // damageOverride >= 0 reemplaza el daño (golpe final del súper de Panchito).
        public static HitResult ResolveHit(FighterController attacker, FighterController defender, AttackData attack,
            bool isProjectile = false, int damageOverride = -1)
        {
            if (attacker == null || defender == null || attack == null)
            {
                return HitResult.None;
            }

            // KO o invisible (Blink de Elias): el golpe no le hace nada.
            if (defender.State == FighterState.KO || defender.IsInvisible)
            {
                return HitResult.None;
            }

            // Guardia del Dragón: golpe cuerpo a cuerpo (no súper) durante la ventana = sin daño y contraataque.
            if (!isProjectile && attack.superCost == 0 && defender.Attack.IsGuarding)
            {
                attacker.ReceiveCounterFreeze();
                defender.StartCounter();
                return HitResult.None;
            }

            var attackerX = attacker.Body.position.x;
            var pushDirection = defender.Body.position.x >= attackerX ? 1 : -1;

            // Bloqueo frontal: anula todo el daño (sin chip damage).
            if (defender.IsBlockingAgainst(attackerX))
            {
                defender.ReceiveBlock(attack, pushDirection);
                GiveSuperMeter(defender, defender.stats != null ? defender.stats.meterOnBlock : 0);
                return HitResult.Blocked;
            }

            defender.ReceiveHit(attack, pushDirection);
            var distance = UnityEngine.Mathf.Abs(defender.Body.position.x - attackerX);
            defender.Health.TakeDamage(damageOverride >= 0 ? damageOverride : attack.GetDamage(distance));

            if (attack.pullToDistance > 0f)
            {
                defender.PullToward(attackerX, attack.pullToDistance);
            }

            // El súper no carga barra (si no, se podría encadenar uno tras otro).
            if (attack.superCost == 0)
            {
                GiveSuperMeter(attacker, attacker.stats != null ? attacker.stats.meterOnHit : 0);
            }

            GiveSuperMeter(defender, defender.stats != null ? defender.stats.meterOnGetHit : 0);
            return HitResult.Hit;
        }

        private static void GiveSuperMeter(FighterController fighter, int amount)
        {
            if (fighter.State != FighterState.KO)
            {
                fighter.AddSuperMeter(amount);
            }
        }
    }
}
