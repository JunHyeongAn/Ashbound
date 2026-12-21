namespace Ashbound.Domain
{
    public enum EnemyState { Idle, Chase, Return, Surrender, Spared, Dead }

    /// <summary>거리 입력과 피해만 받아 이동 의도와 항복 상태를 결정한다.</summary>
    public sealed class ForestOpponent
    {
        public EnemyState State { get; private set; }
        public int Health { get; private set; }
        private readonly int _threshold;
        private readonly EnemyAttack _attack = new EnemyAttack();

        /// <summary>표시와 타격이 공유하는 예고/판정/회복 단계.</summary>
        public EnemyAttackPhase AttackPhase => _attack.Phase;
        public float AttackDirectionX => _attack.DirectionX;
        public float AttackDirectionY => _attack.DirectionY;

        /// <summary>추적 중인 적만 공격을 시작한다. 항복하거나 귀환하면 시도할 수 없다.</summary>
        public bool BeginAttack(float x, float y, float windup, float active, float recovery) =>
            State == EnemyState.Chase && _attack.Begin(x, y, windup, active, recovery);

        /// <summary>활성 구간을 지나는 프레임만 표시한다.</summary>
        public bool StepAttack(float seconds) => State == EnemyState.Chase && _attack.Step(seconds);

        /// <summary>장애물/접촉 확인 후 하나의 플레이어 적중만 예약한다.</summary>
        public bool TryAttackHit(float x, float y, float reach, float minimumDot) =>
            State == EnemyState.Chase && _attack.TryHit(x, y, reach, minimumDot);
        public ForestOpponent(int health, int threshold)
        {
            Health = health;
            _threshold = threshold;
        }
        public void Sense(float distance,float fromHome,float notice,float leash)
        {
            if ((int)State >= (int)EnemyState.Surrender) return;
            if (State == EnemyState.Return && fromHome > .05f) return;
            if (fromHome >= leash || distance > notice*1.5f)
                State = fromHome > .05f ? EnemyState.Return : EnemyState.Idle;
            else if (distance <= notice || State == EnemyState.Chase) State = EnemyState.Chase;
            else State = EnemyState.Idle;
            if (State != EnemyState.Chase) _attack.Cancel();
        }
        public bool Hit(int damage)
        {
            if (damage <= 0 || State == EnemyState.Spared || State == EnemyState.Dead) return false;
            Health = System.Math.Max(0,Health-damage);
            if (Health == 0 || State == EnemyState.Surrender) { Health=0; State=EnemyState.Dead; }
            else if (Health <= _threshold) State=EnemyState.Surrender;
            if (State == EnemyState.Surrender || State == EnemyState.Dead) _attack.Cancel();
            return true;
        }
        public bool Spare()
        {
            if (State != EnemyState.Surrender) return false;
            State=EnemyState.Spared;
            return true;
        }
    }
}
