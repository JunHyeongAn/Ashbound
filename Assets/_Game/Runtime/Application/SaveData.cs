using System;
using System.IO;
using System.Linq;
using Ashbound.Domain;

namespace Ashbound.Application
{
    /// <summary>버전 6 전투 자원 저장. 이전 F01 필드 이름과 규칙 배열 순서는 유지한다.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 7;
        public int version;
        public int trainingMask;
        /// <summary>선택적 v7 의뢰 의사 기록. 기존 파일의 누락값은 미발견으로 처리한다.</summary>
        public int grainQuest;
        public int grainErrand;
        public int harborNotes;
        public int lodgingNights;
        public int[] outcomes;
        public int equipped;
        public int[] condition;
        /// <summary>v1은 마을 고정, v2~4는 village/forest, v5는 지역 ID의 호환 표현이다.</summary>
        public string area;
        public string regionId;
        public string entranceId;
        /// <summary>v6 필수 전투 값: HP, 스태미나, 회복 지연 초, 경직 초. 이전 저장에는 없다.</summary>
        public float[] combat;
        /// <summary>선택적 v6 소금 수레 사건 스냅샷. 필드 도입 전 회차는 시간으로 이관한다.</summary>
        public SaltRecord saltWagon;

        [Serializable]
        public sealed class SaltRecord
        {
            public int phase, player;
            public bool tracked;
            public string source;
            public string[] applied;
        }
        public string eventId;
        public int[] rules;
        public int minute;
        public double fraction;
        public int route, decision, boughtBefore, boughtAfter, coins, stock;
        public float tileX, tileY;
        public string endMarker;

        private static string AreaName(string region) => region == GameSession.StartRegionId ? "village" : region;

        /// <summary>화면 배율 변경에 무관한 지역 로컬 좌표를 기록한다.</summary>
        public static SaveData Capture(GameSession session, float x, float y)
        {
            var w = session.World;
            var r = w.Rules;
            var salt = w.Events.Find(WorldEventLedger.SaltWagon);
            return new SaveData
            {
                trainingMask = session.Training.Mask, grainQuest = (int)w.GrainQuest, grainErrand = (int)w.GrainErrand, harborNotes = (int)w.HarborNotes, lodgingNights = w.LodgingNights, version = CurrentVersion, eventId = "event.grain",
                rules = new[] { r.Coins, r.Stock, r.Price, r.ShareStock, r.SharePrice, r.ShipStock,
                    r.ShipPrice, r.Deadline / 60, r.Dawn % 1440 / 60, r.WorkHour, r.InnHour, r.HomeHour, r.Trust },
                minute = session.AbsoluteMinute, fraction = w.Clock.MinuteOfDay % 1,
                route = (int)w.Route, decision = w.DecisionMinute,
                boughtBefore = w.BoughtBeforeDawn, boughtAfter = w.Bread - w.BoughtBeforeDawn,
                coins = w.Coins, stock = w.Stock, tileX = x, tileY = y, area = AreaName(session.CurrentRegionId),
                regionId = session.CurrentRegionId, entranceId = session.LastEntranceId,
                outcomes = session.Outcomes(), equipped = session.Equipment.Slot, condition = session.Equipment.Snapshot(),
                combat = new[] { session.Combat.Health, session.Combat.Stamina, session.Combat.RecoveryDelay, session.Combat.StaggerRemaining },
                saltWagon = new SaltRecord { phase = (int)salt.Phase, player = (int)salt.PlayerStatus,
                    tracked = salt.Tracked, source = salt.FirstSource, applied = w.EventSchedule.CaptureApplied() },
                endMarker = "ashbound-v" + CurrentVersion
            };
        }

        private static void Require(bool ok)
        {
            if (!ok) throw new InvalidDataException("저장 값이 누락됐거나 서로 일치하지 않습니다.");
        }

        /// <summary>별도의 회차에서 선택과 소비 기록을 한 번씩 재현한다. 실패해도 현재 회차는 유지된다.</summary>
        public GameSession Restore(RegionGraph regions = null)
        {
            if (version > CurrentVersion) throw new NotSupportedException("더 새 버전의 저장 파일입니다.");
            Require(eventId == "event.grain");
            if (version == 1) Require(endMarker == "ashbound-v1" && string.IsNullOrEmpty(area));
            else if (version >= 2 && version <= 4)
                Require(endMarker == "ashbound-v" + version && (area == "forest" || area == "village"));
            else Require((version >= 5 && version <= CurrentVersion) && endMarker == "ashbound-v" + version &&
                !string.IsNullOrEmpty(regionId) && area == AreaName(regionId));
            string targetRegion = version < 5
                ? (area == "forest" ? GameSession.LegacyForestId : GameSession.StartRegionId)
                : regionId;
            Require(rules != null && rules.Length == 13 && minute >= WorldTime.StartMinute &&
                minute < int.MaxValue - 2880 && fraction >= 0 && fraction < 1);
            bool forest = targetRegion == GameSession.LegacyForestId;
            bool village = targetRegion == GameSession.StartRegionId;
            bool legacyMap = forest || (village && version <= 5);
            // 구버전 및 숲 좌표 제한은 보존한다. v6 마을 좌표는 확장 지도 경계를 적용한다.
            Require(village && !legacyMap ? VillageDistricts.CanStand(tileX, tileY) :
                Math.Abs(tileX) <= (legacyMap ? 8 : 128) && Math.Abs(tileY) <= (legacyMap ? 4.25f : 128));
            var r = new WorldRules(rules[0],rules[1],rules[2],rules[3],rules[4],rules[5],rules[6],
                rules[7],rules[8],rules[9],rules[10],rules[11],rules[12]);
            Require(boughtBefore >= 0 && boughtBefore <= r.Stock && boughtAfter >= 0 && boughtAfter <= 99);
            var candidate = new GameSession(r, regions, false);
            var w = candidate.World;
            for (int i=0; i<boughtBefore; i++) Require(w.BuyBread());
            var choice = (GrainRoute)route;
            Require(w.RestoreGrainQuest(version >= 7 ? grainQuest : 0));
            Require(w.RestoreGrainErrand(version >= 7 ? grainErrand : 0, choice));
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
            Require(w.RestoreLodging(version >= 7 ? lodgingNights : 0));
            Require(coins == w.Coins && stock == w.Stock);
            if (version >= 4)
            {
                Require(outcomes != null && outcomes.Length == 3);
                for (int i=0;i<3;i++)
                {
                    Require(outcomes[i]>=0 && outcomes[i]<=2);
                    if (outcomes[i]!=0) candidate.Resolve(i,outcomes[i]==1);
                }
            }
            if (version >= 7) Require(candidate.Training.Restore(trainingMask,candidate.ResolvedCount));
            if (version >= 3) Require(candidate.Equipment.Restore(equipped,condition));
            Require(candidate.RestoreRegion(targetRegion, version < 5 ? null : entranceId));
            if (version >= 6)
            {
                Require(combat != null && combat.Length == 4 &&
                    combat[0] >= 0 && combat[0] <= CombatResources.FieldMaximumHealth &&
                    combat[0] == Math.Floor(combat[0]));
                Require(candidate.Combat.Restore((int)combat[0], combat[1], combat[2], combat[3]));
            }
            // 과거 경계는 복원할 뿐 다시 실행하지 않는다. 저장 시점 뒤의 콜백만 연결한다.
            var boundaries = SaltWagonTimeline.AppliedBoundaries(minute);
            var phase = SaltWagonTimeline.PhaseAt(minute);
            if (version >= 6 && saltWagon != null)
            {
                Require(saltWagon.applied != null && boundaries.SequenceEqual(saltWagon.applied) &&
                    saltWagon.phase == (int)phase);
                Require(w.Events.Restore(WorldEventLedger.SaltWagon, phase, (PlayerEventStatus)saltWagon.player,
                    saltWagon.source, saltWagon.tracked));
            }
            else Require(w.Events.Restore(WorldEventLedger.SaltWagon, phase, PlayerEventStatus.Undiscovered, null, false));
            // 이전 버전의 임시 편지 발견은 보존하되 새 편지는 소금 수레 사건을 발견시키지 않는다.
            int notes = version >= 7 ? harborNotes : 0;
            if (saltWagon != null && saltWagon.source == WorldEventLedger.Letter) notes |= (int)HarborEvidence.Letter;
            Require(w.RestoreHarbor(notes));
            Require(w.EventSchedule.RestoreApplied(boundaries));
            candidate.BindSaltTimeline(false);
            return candidate;
        }
    }
}
