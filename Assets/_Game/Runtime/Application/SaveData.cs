using System;
using System.IO;
using Ashbound.Domain;

namespace Ashbound.Application
{
    /// <summary>F01 전용 버전 2. JsonUtility가 읽는 필드 이름과 규칙 배열 순서를 유지한다.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 4;
        public int version;
        public int[] outcomes;
        public int equipped;
        public int[] condition;
        /// <summary>v1은 마을 고정, v2는 village 또는 forest다.</summary>
        public string area;
        public string eventId;
        public int[] rules;
        public int minute;
        public double fraction;
        public int route, decision, boughtBefore, boughtAfter, coins, stock;
        public float tileX, tileY;
        public string endMarker;

        /// <summary>화면 배율 변경에 무관한 마을 로컬 좌표를 기록한다.</summary>
        public static SaveData Capture(GameSession session, float x, float y)
        {
            var w = session.World;
            var r = w.Rules;
            return new SaveData
            {
                version = CurrentVersion, eventId = "event.grain",
                rules = new[] { r.Coins, r.Stock, r.Price, r.ShareStock, r.SharePrice, r.ShipStock,
                    r.ShipPrice, r.Deadline / 60, r.Dawn % 1440 / 60, r.WorkHour, r.InnHour, r.HomeHour, r.Trust },
                minute = session.AbsoluteMinute, fraction = w.Clock.MinuteOfDay % 1,
                route = (int)w.Route, decision = w.DecisionMinute,
                boughtBefore = w.BoughtBeforeDawn, boughtAfter = w.Bread - w.BoughtBeforeDawn,
                coins = w.Coins, stock = w.Stock, tileX = x, tileY = y, area = session.InForest ? "forest" : "village",
                outcomes = session.Outcomes(), equipped = session.Equipment.Slot, condition = session.Equipment.Snapshot(), endMarker = "ashbound-v4"
            };
        }

        private static void Require(bool ok)
        {
            if (!ok) throw new InvalidDataException("저장 값이 누락됐거나 서로 일치하지 않습니다.");
        }

        /// <summary>별도의 회차에서 선택과 소비 기록을 한 번씩 재현한다. 실패해도 현재 회차는 유지된다.</summary>
        public GameSession Restore()
        {
            if (version > CurrentVersion) throw new NotSupportedException("더 새 버전의 저장 파일입니다.");
            Require(eventId == "event.grain");
            if (version == 1) Require(endMarker == "ashbound-v1" && string.IsNullOrEmpty(area));
            else Require(((version == 2 && endMarker == "ashbound-v2") || (version == 3 && endMarker == "ashbound-v3") || (version == 4 && endMarker == "ashbound-v4")) && (area == "forest" || area == "village"));
            Require(rules != null && rules.Length == 13 && minute >= WorldTime.StartMinute &&
                minute < int.MaxValue - 2880 && fraction >= 0 && fraction < 1);
            Require(Math.Abs(tileX) <= 8 && Math.Abs(tileY) <= 4.25f);
            var r = new WorldRules(rules[0],rules[1],rules[2],rules[3],rules[4],rules[5],rules[6],
                rules[7],rules[8],rules[9],rules[10],rules[11],rules[12]);
            Require(boughtBefore >= 0 && boughtBefore <= r.Stock && boughtAfter >= 0 && boughtAfter <= 99);
            var candidate = new GameSession(r);
            var w = candidate.World;
            for (int i=0; i<boughtBefore; i++) Require(w.BuyBread());
            var choice = (GrainRoute)route;
            if (choice == GrainRoute.Share || choice == GrainRoute.Ship)
            {
                Require(decision >= WorldTime.StartMinute && decision <= minute && decision < r.Deadline);
                w.Clock.Advance(decision - candidate.AbsoluteMinute);
                Require(w.Choose(choice == GrainRoute.Share ? "warehouse" : "dock", choice));
            }
            // 방관과 익일 예약은 시계를 전진시키면서 원래 순서로 처리한다.
            w.Clock.Advance(minute - candidate.AbsoluteMinute);
            w.Clock.Advance(fraction);
            Require(w.Route == choice && w.DecisionMinute == decision);
            Require(w.Applied || boughtAfter == 0);
            for (int i=0; i<boughtAfter; i++) Require(w.BuyBread());
            Require(coins == w.Coins && stock == w.Stock);
            if (version == 4)
            {
                Require(outcomes != null && outcomes.Length == 3);
                for (int i=0;i<3;i++)
                {
                    Require(outcomes[i]>=0 && outcomes[i]<=2);
                    if (outcomes[i]!=0) candidate.Resolve(i,outcomes[i]==1);
                }
            }
            if (version >= 3) Require(candidate.Equipment.Restore(equipped,condition));
            candidate.RestoreArea(area == "forest");
            return candidate;
        }
    }
}
