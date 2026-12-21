using System;

namespace Ashbound.Domain
{
    public enum ImpactOutcome { Ignored, Evaded, Parried, Blocked, Hurt }

    /// <summary>세계 시계와 독립적인 전투 자원. 모든 시간은 시뮬레이션 초 단위다.</summary>
    public sealed class CombatResources
    {
        public const int MaximumStamina = 100;
        public const int FieldMaximumHealth = 100;
        public const float MaximumTimerSeconds = 10;
        public int MaximumHealth { get; }
        public int Health { get; private set; }
        public float Stamina { get; private set; } = MaximumStamina;
        public float RecoveryDelay { get; private set; }
        public float StaggerRemaining { get; private set; }
        public bool Alive => Health > 0;
        public bool CanAct => Alive && StaggerRemaining <= 0;

        public CombatResources(int maximumHealth = FieldMaximumHealth)
        {
            if (maximumHealth <= 0) throw new ArgumentOutOfRangeException(nameof(maximumHealth));
            Health = MaximumHealth = maximumHealth;
        }

        /// <summary>행동 비용을 한 번 지불한다. 거절 시 타이머와 자원은 불변이다.</summary>
        public bool TrySpend(float cost, float recoveryDelay = 0)
        {
            if (!CanAct || !(cost >= 0 && cost <= Stamina) || !ValidTimer(recoveryDelay)) return false;
            Stamina -= cost;
            RecoveryDelay = Math.Max(RecoveryDelay, recoveryDelay);
            return true;
        }

        /// <summary>회피·패링·방어·피격 중 하나만 적용한다. 방향·시간 판정의 입력은 호출자가 제공한다.</summary>
        public ImpactOutcome Receive(int damage, float stagger, bool evading, bool parrying, bool guarding,
            float parryCost, float guardCost, float recoveryDelay = 0)
        {
            if (!Alive || damage <= 0 || !ValidTimer(stagger) || !ValidTimer(recoveryDelay) ||
                !ValidCost(parryCost) || !ValidCost(guardCost)) return ImpactOutcome.Ignored;
            if (evading) return ImpactOutcome.Evaded;
            if (parrying && TrySpend(parryCost, recoveryDelay)) return ImpactOutcome.Parried;
            if (guarding && TrySpend(guardCost, recoveryDelay)) return ImpactOutcome.Blocked;
            Health = Math.Max(0, Health - damage);
            StaggerRemaining = Math.Max(StaggerRemaining, stagger);
            RecoveryDelay = Math.Max(RecoveryDelay, recoveryDelay);
            return ImpactOutcome.Hurt;
        }

        /// <summary>회복 지연이 끝난 뒤 남은 프레임 시간만 적용한다. 세계 분 진행과 무관하다.</summary>
        public void Advance(float seconds, float staminaPerSecond, bool recover = true)
        {
            if (!(seconds > 0 && seconds <= float.MaxValue) || !(staminaPerSecond >= 0 && staminaPerSecond <= float.MaxValue))
                return;
            float eligible = Math.Max(0, seconds - Math.Max(RecoveryDelay, StaggerRemaining));
            RecoveryDelay = Math.Max(0, RecoveryDelay - seconds);
            StaggerRemaining = Math.Max(0, StaggerRemaining - seconds);
            if (Alive && recover) Stamina = Math.Min(MaximumStamina, Stamina + eligible * staminaPerSecond);
        }

        /// <summary>저장값을 모두 검사한 뒤 적용한다. 누락/비정상 값은 거절한다.</summary>
        public bool Restore(int health, float stamina, float recoveryDelay, float stagger)
        {
            if (health < 0 || health > MaximumHealth || !ValidCost(stamina) ||
                !ValidTimer(recoveryDelay) || !ValidTimer(stagger)) return false;
            Health = health;
            Stamina = stamina;
            RecoveryDelay = recoveryDelay;
            StaggerRemaining = stagger;
            return true;
        }

        private static bool ValidCost(float value) => value >= 0 && value <= MaximumStamina;
        private static bool ValidTimer(float value) => value >= 0 && value <= MaximumTimerSeconds;
    }
}
