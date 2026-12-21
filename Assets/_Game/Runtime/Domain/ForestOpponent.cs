namespace Ashbound.Domain
{
    public enum EnemyState { Idle, Chase, Return, Surrender, Spared, Dead }

    /// <summary>거리 입력과 피해만 받아 이동 의도와 항복 상태를 결정한다.</summary>
    public sealed class ForestOpponent
    {
        public EnemyState State { get; private set; }
        public int Health { get; private set; }
        private readonly int _threshold;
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
        }
        public bool Hit(int damage)
        {
            if (damage <= 0 || State == EnemyState.Spared || State == EnemyState.Dead) return false;
            Health = System.Math.Max(0,Health-damage);
            if (Health == 0 || State == EnemyState.Surrender) { Health=0; State=EnemyState.Dead; }
            else if (Health <= _threshold) State=EnemyState.Surrender;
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
