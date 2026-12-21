using System;

namespace Ashbound.Domain
{
    public enum EnemyAttackPhase { Idle, Windup, Active, Recovery }

    /// <summary>적이 한 사람을 향해 내는 한 번의 공격. 방향은 시작 시 고정하고 시간은 실제 초로 진행한다.</summary>
    public sealed class EnemyAttack
    {
        private readonly AttackSwing _swing = new AttackSwing();
        public EnemyAttackPhase Phase
        {
            get
            {
                int frame = _swing.Frame;
                return frame < 0 ? EnemyAttackPhase.Idle : frame == 0 ? EnemyAttackPhase.Windup :
                    frame == 1 ? EnemyAttackPhase.Active : EnemyAttackPhase.Recovery;
            }
        }

        /// <summary>공격 예고와 실제 판정이 공유하는 잠긴 방향의 정규화 X 성분.</summary>
        public float DirectionX { get; private set; }
        /// <summary>공격 예고와 실제 판정이 공유하는 잠긴 방향의 정규화 Y 성분.</summary>
        public float DirectionY { get; private set; }

        /// <summary>방향과 각 단계 길이를 확정한다. 이미 진행 중이거나 잘못된 입력이면 아무 것도 바꾸지 않는다.</summary>
        public bool Begin(float aimX, float aimY, float windup, float active, float recovery)
        {
            double length = Math.Sqrt((double)aimX * aimX + (double)aimY * aimY);
            double total = (double)windup + active + recovery;
            if (!(length > 0 && length <= double.MaxValue) ||
                !(windup > 0 && active > 0 && recovery >= 0 && total <= CombatResources.MaximumTimerSeconds) ||
                !_swing.Begin(windup, active, recovery)) return false;
            DirectionX = (float)(aimX / length);
            DirectionY = (float)(aimY / length);
            return true;
        }

        /// <summary>현재 프레임이 판정 구간과 겹쳤는지 반환한다. 프레임이 공격 전체를 지나도 판정은 처리할 수 있다.</summary>
        public bool Step(float seconds) =>
            _swing.Step(seconds > 0 && seconds <= float.MaxValue ? seconds : 0);

        /// <summary>현재 프레임에 고정 방향·거리 조건을 충족한 플레이어만 이번 공격에서 한 번 적중한다.</summary>
        public bool TryHit(float targetX, float targetY, float reach, float minimumDot)
        {
            if (!(reach >= 0 && reach <= float.MaxValue && minimumDot >= -1 && minimumDot <= 1)) return false;
            double length = Math.Sqrt((double)targetX * targetX + (double)targetY * targetY);
            if (!(length >= 0 && length <= reach)) return false;
            float alignment = length == 0 ? 1 :
                (float)((targetX * (double)DirectionX + targetY * (double)DirectionY) / length);
            // 부동소수점 방향 정규화 오차로 정확히 정면인 대상이 제외되지 않게 한다.
            alignment = Math.Max(-1, Math.Min(1, alignment));
            return _swing.Hit(0, (float)length, alignment, reach, minimumDot);
        }

        /// <summary>현재 프레임에 이미 열린 판정까지 닫는다.</summary>
        public void Cancel()
        {
            _swing.Cancel();
            DirectionX = 0;
            DirectionY = 0;
        }
    }
}
