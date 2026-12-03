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
        public static HitResult ResolveHit(FighterController attacker, FighterController defender, AttackData attack)
        {
            if (attacker == null || defender == null || attack == null)
            {
                return HitResult.None;
            }

            if (defender.State == FighterState.KO)
            {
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
            defender.Health.TakeDamage(attack.GetDamage(distance));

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
