using System;

namespace Ashbound.Domain
{
    /// <summary>나루 마을 확장 규격. 좌표는 16 PPU 기준 지역 로컬 칸이다.</summary>
    public static class VillageDistricts
    {
        public const float HalfWidth = 24, HalfHeight = 15;
        public const float Bank = 19;
        public const float SouthExitY = -13;

        /// <summary>강변은 배경만 보인다. 저장/출입구/물리 벽에서 같은 보행 경계를 사용한다.</summary>
        public static bool CanStand(float x, float y, float clearance = 0) =>
            x >= -HalfWidth + clearance && x <= Bank - clearance &&
            y >= -HalfHeight + clearance && y <= HalfHeight - clearance;

        /// <summary>플레이어를 따라가되 화면 밖 외부 영역은 보이지 않도록 카메라 중심을 제한한다.</summary>
        public static float ViewCenter(float player, float halfRoom, float halfView)
        {
            float travel = Math.Max(0, halfRoom - halfView);
            return Math.Max(-travel, Math.Min(travel, player));
        }
    }
}
