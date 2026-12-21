using System;
using System.Collections.Generic;

namespace Ashbound.Domain
{
    /// <summary>AB-049. 공용 화면의 타일 단위 임시 배치. 원화·물리 객체와 분리한다.</summary>
    public static class RegionGraybox
    {
        public const float MinX = -8f, MaxX = 8f, MinY = -4.25f, MaxY = 3.9375f;

        public sealed class Exit
        {
            public readonly string Id, Title;
            public readonly float X, Y;
            public readonly bool Reserved;
            internal Exit(string id, string title, float x, float y, bool reserved = false)
            {
                Id = id;
                Title = title;
                X = x;
                Y = y;
                Reserved = reserved;
            }
        }

        public sealed class Patch
        {
            public readonly string Title;
            public readonly float X, Y, Width, Height;
            public readonly int Rgb;
            public readonly bool Solid;
            internal Patch(string title, float x, float y, float width, float height, int rgb, bool solid = false)
            {
                Title = title;
                X = x;
                Y = y;
                Width = width;
                Height = height;
                Rgb = rgb;
                Solid = solid;
            }

            /// <summary>여유 반경을 포함해 임시 장애물이 발 위치를 막는지 확인한다.</summary>
            public bool Blocks(float x, float y, float clearance) => Solid &&
                Math.Abs(X - x) < Width / 2 + clearance && Math.Abs(Y - y) < Height / 2 + clearance;
        }

        public sealed class Area
        {
            public readonly string Id, Title;
            public readonly int Ground;
            public readonly IReadOnlyList<Exit> Exits;
            public readonly IReadOnlyList<Patch> Patches;
            internal Area(string id, string title, int ground, Exit[] exits, Patch[] patches)
            {
                Id = id;
                Title = title;
                Ground = ground;
                Exits = Array.AsReadOnly(exits);
                Patches = Array.AsReadOnly(patches);
            }

            /// <summary>공용 외곽 벽과 임시 장애물까지 고려한 회귀 검사 기준이다.</summary>
            public bool CanStand(float x, float y, float clearance)
            {
                if (!(x >= MinX + clearance && x <= MaxX - clearance &&
                    y >= MinY + clearance && y <= MaxY - clearance)) return false;
                foreach (var patch in Patches)
                    if (patch.Blocks(x, y, clearance)) return false;
                return true;
            }
        }

        public const string InnId = "blackriver_inn";
        public static readonly Exit InnDoor = new Exit("village_inn_a", "재 묻은 등불 여관에 들어가기", -18.3f, -12.9f);
        public static readonly Exit InnExit = new Exit("village_inn_b", "나루 마을로 나가기", 0, -3.35f);

        public static readonly Exit DockExit = new Exit("dock_crossroads_a", "갈림길로 나가기", 0, VillageDistricts.SouthExitY);

        public static readonly IReadOnlyList<Area> Areas = Array.AsReadOnly(new[]
        {
            new Area("crossroads", "갈림길", 0x675846, new[]
            {
                new Exit("dock_crossroads_b", "나루 마을로 돌아가기", 0, -3.5f),
                new Exit("crossroads_ford_a", "불어난 여울로 가기", 6, 1.5f),
                new Exit("crossroads_mountain_a", "산길로 가기", -6, 1.5f),
            }, new[]
            {
                new Patch("남쪽 흙길", 0, -2, 1.5f, 4.5f, 0x967957),
                new Patch("동서 갈림길", 0, 1.5f, 13, 1.25f, 0x967957),
            }),
            new Area("river_ford", "불어난 여울", 0x807058, new[]
            {
                new Exit("crossroads_ford_b", "갈림길로 돌아가기", -6, -2.5f),
                new Exit("ford_market_a", "여울을 지나 하류 장터로 가기", 6, 2.25f),
                new Exit("ford_aqueduct_a", "폐수로 입구 예약", 6, -2.5f, reserved: true),
            }, new[]
            {
                new Patch("상류 급류", 0, 2.5f, 2.75f, 4f, 0x385a68, true),
                new Patch("하류 급류", 0, -2.6f, 2.75f, 3.7f, 0x385a68, true),
                new Patch("열린 얕은 여울", 0, -.125f, 2.75f, 1.25f, 0x6e9291),
            }),
            new Area("mountain_path", "산길", 0x635b52, new[]
            {
                new Exit("crossroads_mountain_b", "갈림길로 돌아가기", -6, -2.5f),
                new Exit("mountain_inn_a", "고개 숙소로 가기", 6, 2.25f),
            }, new[]
            {
                new Patch("북쪽 절벽", 0, 2.45f, 3f, 4f, 0x343638, true),
                new Patch("남쪽 절벽", 0, -2.6f, 3f, 3.9f, 0x343638, true),
                new Patch("좁은 나무 다리", 0, -.125f, 3f, .9f, 0xb08a60),
            }),
            new Area("lower_market", "하류 장터", 0x776855, new[]
            {
                new Exit("ford_market_b", "불어난 여울로 돌아가기", -6, 1.5f),
                new Exit("inn_market_b", "고개 숙소로 돌아가기", 6, -2.25f),
                new Exit("aqueduct_shortcut_b", "폐수로 빗장 예약", -6, -2.25f, reserved: true),
            }, new[]
            {
                new Patch("장터 진열 구역", 0, 2.1f, 6f, 1.25f, 0x534638, true),
                new Patch("장터 통로", 0, 0, 12f, 1.5f, 0x9a8569),
            }),
            new Area("pass_inn", "고개 숙소", 0x6c6657, new[]
            {
                new Exit("mountain_inn_b", "산길로 돌아가기", -6, -2.25f),
                new Exit("inn_market_a", "하류 장터로 가기", 6, -2.25f),
            }, new[]
            {
                new Patch("숙소 건물 터", 0, 2.35f, 5f, 2.25f, 0x493d34, true),
                new Patch("고개 우회로", 0, -2.25f, 13f, 1.25f, 0x9b8061),
            }),
        });
    }
}
