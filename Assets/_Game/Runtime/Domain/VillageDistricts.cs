using System;

namespace Ashbound.Domain
{
    public enum VillageSurface { Grass, Dirt, Stone, Wood }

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

        // Tools/draw_dock_districts.py와 dress_blackriver.py의 도로/포장 좌표.
        private static readonly (float x, float y)[][] Roads =
        {
            new (float,float)[] { (-18.5f,.4f),(-11.5f,.6f),(-6,0),(0,0),(6,-.6f),(12,-2.5f),(17,-2.1f) },
            new (float,float)[] { (0,-14),(0,-9),(-.8f,-5),(0,0),(0,6),(2,9),(2,15.7f) },
            new (float,float)[] { (2,9),(9,9),(16,8) },
            new (float,float)[] { (-15,-11),(-15,-6),(-14.5f,0),(-15.4f,7.5f),(-12,9),(-6,8.7f),(2.8f,9) },
            new (float,float)[] { (-15,-9),(-9,-9.5f),(-3,-9),(3,-9),(9,-8.5f),(15,-8),(16,-7),(15,-2),(15,3),(16,8) },
            new (float,float)[] { (-11,9),(-11,12),(-8,13) },
            new (float,float)[] { (9,9),(9,11.5f),(12,12) }
        };
        private static readonly (float x, float y)[][] Paths =
        {
            new (float,float)[] { (-17.4f,10),(-17.2f,8.8f),(-15.4f,7.8f) },
            new (float,float)[] { (-17.5f,-6.5f),(-16.9f,-7.4f),(-15,-7.2f) },
            new (float,float)[] { (-18.3f,-12.4f),(-17.6f,-13),(-16.25f,-12.3f),(-15,-10.4f) },
            new (float,float)[] { (-12.1f,-12.3f),(-12.2f,-13),(-14,-12.2f),(-15,-10.4f) },
            new (float,float)[] { (11.35f,-12.4f),(12.35f,-13.05f),(13.55f,-11.8f),(14.35f,-8.25f) },
            new (float,float)[] { (16.5f,-12.6f),(16.55f,-13.45f),(17.55f,-12.95f),(17.5f,-9.5f),(16,-7.8f) },
            new (float,float)[] { (-6,-2.15f),(-6.8f,-2.15f),(-7.1f,-1.3f),(-7,.1f) },
            new (float,float)[] { (5,1.75f),(4.3f,1.1f),(3.6f,.05f) }
        };
        private static readonly (float x,float y,float rx,float ry)[] Paving =
        {
            (0,0,110f/16,43f/16),(2,11.4f,23f/16,55f/16),(-13,-8.8f,51f/16,18f/16),
            (13,-2.1f,64f/16,26f/16),(9.4f,8.9f,50f/16,17f/16),(-9.5f,8.7f,37f/16,15f/16)
        };

        private static bool Near(float x, float y, (float x,float y)[][] paths, float radius)
        {
            foreach (var path in paths)
                for (int i=1; i<path.Length; i++)
                {
                    var a=path[i-1]; var b=path[i];
                    float dx=b.x-a.x, dy=b.y-a.y;
                    float t=Math.Max(0,Math.Min(1,((x-a.x)*dx+(y-a.y)*dy)/(dx*dx+dy*dy)));
                    float xx=x-a.x-dx*t, yy=y-a.y-dy*t;
                    if(xx*xx+yy*yy<=radius*radius) return true;
                }
            return false;
        }

        /// <summary>지면 원화의 도로와 널판 범위를 발 위치에서 판정한다.</summary>
        public static VillageSurface SurfaceAt(float x, float y)
        {
            if (x >= 12.5f && x <= 20.1f && y >= -5.43f && y <= -3.13f) return VillageSurface.Wood;
            bool road=Near(x,y,Roads,1.15f);
            if (road && Near(x,y,Roads,1.03f))
                foreach(var p in Paving)
                {
                    float dx=(x-p.x)/p.rx, dy=(y-p.y)/p.ry;
                    if(dx*dx+dy*dy<=1) return VillageSurface.Stone;
                }
            return road || Near(x,y,Paths,.42f) ? VillageSurface.Dirt : VillageSurface.Grass;
        }

        /// <summary>근무지 안에서 보행기가 실시간으로 번갈아 찾아갈 지점이다.</summary>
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
