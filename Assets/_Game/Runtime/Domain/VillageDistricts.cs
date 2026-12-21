using System;

namespace Ashbound.Domain
{
    /// <summary>나루 마을 확장 규격. 좌표는 16 PPU 기준 지역 로컬 칸이다.</summary>
    public static class VillageDistricts
    {
        public const float HalfWidth = 24, HalfHeight = 15;
        public const float Bank = 19;
        public const float SouthExitY = -13;
        public const float GateX = 2f, GateApproachY = 12.4f, NorthWallY = 13.4f;
        public const float GateHalfWidth = 1.5f;
        public const float DockX = 16.5f, DockY = -3.1f;

        public static bool AtGate(float x, float y) => Math.Abs(x - GateX) <= .45f &&
            y >= 11.75f && y <= GateApproachY + .2f;

        public static bool AtDock(float x, float y) => x >= 15.5f && x <= 17.75f &&
            y >= -4.4f && y <= -2.75f;

        public static bool PassesNorthWall(float x, float y, float clearance, bool closed = false)
        {
            if (Math.Abs(y - NorthWallY) >= .45f + clearance) return true;
            return !closed && Math.Abs(x - GateX) <= GateHalfWidth - clearance;
        }

        /// <summary>강변은 배경만 보인다. 저장/출입구/물리 벽에서 같은 보행 경계를 사용한다.</summary>
        public static bool CanStand(float x, float y, float clearance = 0) =>
            x >= -HalfWidth + clearance && x <= Bank - clearance &&
            y >= -HalfHeight + clearance && y <= HalfHeight - clearance;

        /// <summary>같은 근무지에서도 일·순찰·준비 지점을 반복한다. 첫 시각에는 기준 위치에 선다.</summary>
        public static int WorkLeg(int absoluteMinute, int actor, bool idleAtHome)
        {
            if (idleAtHome || absoluteMinute < WorldTime.StartMinute) return 0;
            int phase = (absoluteMinute - WorldTime.StartMinute + actor * 8) % 24;
            return phase < 1 ? 0 : phase < 6 ? 1 : phase < 12 ? 2 : phase < 18 ? 3 : 0;
        }

        public static (float x, float y) WorkOffset(string place, int leg) => leg <= 0 ? (0, 0) : place switch
        {
            "gate" => leg == 1 ? (-2.25f, -.9f) : leg == 2 ? (2.7f, -.75f) : (.4f, -1.65f),
            "dock" => leg == 1 ? (-1.5f, -.7f) : leg == 2 ? (1.05f, -.75f) : (-.3f, -1.4f),
            "market" => leg == 1 ? (-.9f, -.8f) : leg == 2 ? (1.6f, -.75f) : (.45f, -1.4f),
            "inn" => leg == 1 ? (-1.05f, -.45f) : leg == 2 ? (1.2f, -.6f) : (.6f, -.9f),
            _ => (0, 0)
        };

        /// <summary>플레이어를 따라가되 화면 밖 외부 영역은 보이지 않도록 카메라 중심을 제한한다.</summary>
        public static float ViewCenter(float player, float halfRoom, float halfView)
        {
            float travel = Math.Max(0, halfRoom - halfView);
            return Math.Max(-travel, Math.Min(travel, player));
        }
    }
}
