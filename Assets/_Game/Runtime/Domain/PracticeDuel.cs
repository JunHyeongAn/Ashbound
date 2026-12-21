using System;

namespace Ashbound.Domain
{
    /// <summary>숲 연습전. 실제 초로 예고와 반격을 처리하며 회차 파일에는 영향을 주지 않는다.</summary>
    public sealed class PracticeDuel
    {
        public int MaximumHealth => _resources?.MaximumHealth ?? 1;
        public int Health => _resources?.Health ?? 0;
        public int Target { get; private set; }
        public float Energy => _resources?.Stamina ?? 0;
        public float Countdown { get; private set; }
        public string Notice { get; private set; }
        public bool Playing => Health > 0 && Target > 0;
        private float _period, _parry, _guardAge, _cost, _regen;
        private bool _guard;
        private CombatResources _resources;

        public void Start(int health, int target, float period, float parry, float cost, float regen)
        {
            if (health < 1 || target < 1 || !(period > 0) || float.IsInfinity(period))
                throw new ArgumentOutOfRangeException(nameof(period));
            _resources = new CombatResources(health);
            Target = target;
            _period = Countdown = period;
            _parry = parry;
            _cost = cost;
            _regen = regen;
            _guardAge = 0;
            _guard = false;
            Notice = "READY";
        }

        public bool Spend(float amount)
        {
            return Playing && _resources.TrySpend(amount);
        }

        public bool Attack(float costMultiplier = 1)
        {
            return !_guard && costMultiplier > 0 && Spend(_cost * costMultiplier);
        }

        public void Strike(int damage = 1)
        {
            if (!Playing) return;
            if (damage <= 0) return;
            Target = Math.Max(0, Target - damage);
            Notice = Target == 0 ? "CLEAR" : "HIT";
        }

        public void Step(float dt, bool guard, bool inRange, bool recover = true)
        {
            if (!Playing || !(dt > 0 && dt <= float.MaxValue)) return;
            if (!guard || !_guard) _guardAge = 0;
            _guard = guard;
            _resources.Advance(dt, _regen, !guard && recover);
            // 한 프레임이 예고 경계를 넘더라도 경계 시점의 방어 시간을 사용한다.
            float left = dt;
            while (Playing && left >= Countdown)
            {
                left -= Countdown;
                _guardAge += Countdown;
                if (!inRange) Notice = "MISS";
                else
                {
                    var outcome = _resources.Receive(1, 0, false, guard && _guardAge <= _parry, guard, 0, _cost);
                    if (outcome == ImpactOutcome.Parried) { Strike(); if (Playing) Notice = "PARRY"; }
                    else if (outcome == ImpactOutcome.Blocked) Notice = "BLOCK";
                    else if (outcome == ImpactOutcome.Hurt) Notice = Health == 0 ? "DOWN" : "HURT";
                }
                Countdown = _period;
            }
            Countdown -= left;
            _guardAge += left;
        }
    }
}
