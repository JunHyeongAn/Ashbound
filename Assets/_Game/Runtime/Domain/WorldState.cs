using System;
using System.Collections.Generic;

namespace Ashbound.Domain
{
    /// <summary>저장과 예약에서 공통으로 쓰는 F01 결과다. 기존 숫자 값은 변경하지 않는다.</summary>
    public enum GrainRoute { Open = 0, Share = 1, Ship = 2, Missed = 3 }

    /// <summary>마지막 곡물에 대한 여행자의 명시적 의사. 세계의 배급 결과와 독립적이다.</summary>
    public enum GrainQuestIntent { Unknown, Offered, Accepted, Declined }

    /// <summary>마을의 합법적인 곡물 반출 심부름. 배급 결정과 실제 포대 전달은 별개다.</summary>
    public enum GrainErrandStage { None, Manifest, Permit, Carrying, Delivered }

    [Flags]
    public enum HarborEvidence { None = 0, Letter = 1, Memorial = 2, Boatman = 4, Mooring = 8, EmptyBoat = 16, Road = 32 }

    public enum HarborPhase { Before, Arrival, Moored, After }
    public enum HomewardStep { AskBoatman, AskGuard, LeaveVillage }

    /// <summary>나루의 기묘한 물때는 곡물 사건, 소금 수레, 플레이어 의뢰 상태와 무관하게 흐른다.</summary>
    public static class HarborStory
    {
        public const int ArrivalMinute = 18 * 60;
        public const int MooredMinute = 18 * 60 + 20;
        public const int DepartureMinute = 19 * 60 + 30;
        public const string LetterText = "백염항 소인. 사흘 전 발송. 수취인: 돌목의 윤슬. 봉투 안에는 말린 배꽃과 편지가 있다. “올봄엔 제가 키 잡아요. 이번엔 돌아오는 편도 시간표에 써 주세요. — 해원”";
        public const string MemorialText = "대화재 때 돌아오지 못한 사람들의 이름. 그중 '윤슬 · 길잡이, 피난선'이라는 이름이 있다.";
        public const string BoatmanText = "“어젯밤 종이 울렸어. 배는 들어왔는데 노 젓는 사람이 없더군. 해 진 뒤엔 잔교 끝에 가지 않는 게 좋아. 옛길 쪽에서 물살이 이상해.”";
        public const string HomewardPurpose = "대화재 때 떠난 고향 돌목에서 가족의 흔적을 찾는다.";
        public const string RoadText = "“돌목에 가려는 건가? 남쪽 큰길로 나가면 갈림길이 있다. 왼쪽 산길을 따라 고개 숙소로 가게. 옛 우편길은 그 너머로 이어진다고 들었네. 북쪽 숲길에는 약탈자가 있으니 조심하고.”";
        // 편지나 곡물의 선택과 독립적인 귀향 목표. 대화 상대가 잠들어도 출발할 수 있다.
        public static HomewardStep HomewardAt(WorldState w, bool boatmanAvailable, bool guardAvailable)
        {
            if (w.KnowsHarbor(HarborEvidence.Road)) return HomewardStep.LeaveVillage;
            if (boatmanAvailable) return HomewardStep.AskBoatman;
            if (guardAvailable) return HomewardStep.AskGuard;
            return HomewardStep.LeaveVillage;
        }
        public static HarborPhase PhaseAt(int absoluteMinute)
        {
            if (absoluteMinute < ArrivalMinute) return HarborPhase.Before;
            if (absoluteMinute < MooredMinute) return HarborPhase.Arrival;
            if (absoluteMinute < DepartureMinute) return HarborPhase.Moored;
            return HarborPhase.After;
        }
        public static bool BoatPresent(int absoluteMinute)
        {
            var phase = PhaseAt(absoluteMinute);
            return phase == HarborPhase.Arrival || phase == HarborPhase.Moored;
        }
    }

    /// <summary>시작 시 편집기 값에서 복사한 규칙이다. 모든 시간은 마을 현지 시각이다.</summary>
    public sealed class WorldRules
    {
        public readonly int Coins, Stock, Price, ShareStock, SharePrice, ShipStock, ShipPrice;
        public readonly int Deadline, Dawn, WorkHour, InnHour, HomeHour, Trust;

        /// <summary>수량과 가격은 정수다. 마감은 첫날, 효과는 둘째 날 새벽의 절대 분으로 변환한다.</summary>
        public WorldRules(int coins = 10, int stock = 3, int price = 3, int shareStock = 4,
            int sharePrice = 2, int shipStock = 2, int shipPrice = 4, int deadline = 18,
            int dawn = 6, int workHour = 8, int innHour = 18, int homeHour = 22, int trust = 1)
        {
            if (coins < 0 || coins > 9999 || stock < 0 || stock > 99 ||
                shareStock < 1 || shareStock > 99 || shipStock < 1 || shipStock > 99 ||
                price < 1 || price > 999 || sharePrice < 1 || sharePrice > 999 ||
                shipPrice < 1 || shipPrice > 999 || trust < 1 || trust > 10)
                throw new ArgumentException("소지금·재고·가격·신뢰 설정을 확인하세요.");
            if (deadline < 9 || deadline > 23 || dawn < 1 || dawn > 8 ||
                workHour < dawn || workHour >= innHour || innHour >= homeHour || homeHour > 23)
                throw new ArgumentException("새벽 ≤ 출근 < 여관 < 귀가 순서로 지정하세요.");
            Coins = coins; Stock = stock; Price = price;
            ShareStock = shareStock; SharePrice = sharePrice;
            ShipStock = shipStock; ShipPrice = shipPrice;
            Deadline = deadline * 60; Dawn = 1440 + dawn * 60;
            WorkHour = workHour; InnHour = innHour; HomeHour = homeHour; Trust = trust;
        }
    }

    /// <summary>고정 ID를 사용하는 정의 모음. 누락된 참조와 중복은 세션 생성 시 거부한다.</summary>
    public sealed class WorldDefinitions
    {
        private readonly HashSet<string> _ids = new HashSet<string>(StringComparer.Ordinal);

        public WorldDefinitions(params string[] ids)
        {
            foreach (var id in ids)
                if (string.IsNullOrWhiteSpace(id) || !_ids.Add(id))
                    throw new ArgumentException("중복 또는 빈 정의 ID: " + id);
        }

        /// <summary>미등록 ID는 표시명으로 대체하지 않는다.</summary>
        public void Require(string id)
        {
            if (!_ids.Contains(id)) throw new ArgumentException("미등록 정의: " + id);
        }

        public static WorldDefinitions Village() => new WorldDefinitions("market", "warehouse", "dock",
            "gate", "home", "inn", "npc.baker", "npc.guard", "npc.boatman", "item.bread", "event.grain");
    }

    /// <summary>누가 언제 무엇을 어떻게 알게 되었는지 기록한다.</summary>
    public readonly struct Memory
    {
        public readonly string EventId, Subject;
        public readonly int Minute;
        public readonly bool Witnessed;

        public Memory(int minute, bool witnessed)
        {
            EventId = "event.grain"; Subject = "player"; Minute = minute; Witnessed = witnessed;
        }
    }

    /// <summary>주민 한 명의 일터와 이번 회차에 획득한 신뢰·기억이다.</summary>
    public sealed class Resident
    {
        public string Id { get; }
        public string Workplace { get; }
        public int Trust { get; private set; }
        public Memory? GrainMemory { get; private set; }

        internal Resident(string id, string workplace, WorldDefinitions registry)
        {
            registry.Require(id); registry.Require(workplace);
            Id = id; Workplace = workplace;
        }

        internal void Remember(int minute, bool witnessed, int trust)
        {
            if (GrainMemory.HasValue) return;
            GrainMemory = new Memory(minute, witnessed);
            Trust += trust;
        }
    }

    /// <summary>한 회차의 일관된 상태. 시간 경계는 시계의 예약 큐에서만 적용한다.</summary>
    public sealed class WorldState
    {
        public WorldRules Rules { get; }
        public WorldClock Clock { get; } = new WorldClock();
        /// <summary>신규 사건의 세계 진행과 플레이어 기록이다. 기존 F01 규칙과 독립적이다.</summary>
        public WorldEventLedger Events { get; } = WorldEventLedger.CreateCh01();
        /// <summary>기존 세계 시계에 연결한 이름 있는 사건 예약기다.</summary>
        public EventScheduler EventSchedule { get; }
        public Resident Baker { get; }
        public Resident Guard { get; }
        public Resident Boatman { get; }
        public GrainRoute Route { get; private set; }
        public GrainQuestIntent GrainQuest { get; private set; }
        public GrainErrandStage GrainErrand { get; private set; }
        public HarborEvidence HarborNotes { get; private set; }
        public bool KnowsHarbor(HarborEvidence evidence) => (HarborNotes & evidence) == evidence;

        public bool LearnHarbor(HarborEvidence evidence)
        {
            // 직접 얻은 단서 한 개만 기록한다. 실제 배 목격은 그날 해당 시간에만 가능하다.
            if (evidence == HarborEvidence.None || !Enum.IsDefined(typeof(HarborEvidence), evidence)) return false;
            if (evidence == HarborEvidence.EmptyBoat && !HarborStory.BoatPresent(Clock.AbsoluteMinute)) return false;
            if (KnowsHarbor(evidence)) return false;
            HarborNotes |= evidence;
            return true;
        }

        public bool RestoreHarbor(int notes)
        {
            const int allowed = (int)(HarborEvidence.Letter | HarborEvidence.Memorial | HarborEvidence.Boatman |
                HarborEvidence.Mooring | HarborEvidence.EmptyBoat | HarborEvidence.Road);
            if (notes < 0 || (notes & ~allowed) != 0) return false;
            if ((notes & (int)HarborEvidence.EmptyBoat) != 0 && Clock.AbsoluteMinute < HarborStory.ArrivalMinute) return false;
            HarborNotes = (HarborEvidence)notes;
            return true;
        }
        public bool GrainErrandActive => GrainQuest == GrainQuestIntent.Accepted &&
            (Route == GrainRoute.Open || (Route == GrainRoute.Share && GrainErrand >= GrainErrandStage.Permit && GrainErrand < GrainErrandStage.Delivered));

        public bool ReceiveGrainManifest()
        {
            if (!GrainErrandActive || Route != GrainRoute.Open || GrainErrand != GrainErrandStage.None ||
                Location(Boatman) != "dock") return false;
            GrainErrand = GrainErrandStage.Manifest;
            return true;
        }

        public bool GrantLocalGrainPermit()
        {
            if (!GrainErrandActive || Route != GrainRoute.Open || GrainErrand != GrainErrandStage.Manifest ||
                Location(Guard) != "gate" || Clock.AbsoluteMinute >= Rules.Deadline) return false;
            // 경비가 장부를 확인해 보관분 반출을 결정한다. 봉인 훼손 및 플레이어 처벌은 없다.
            GrainErrand = GrainErrandStage.Permit;
            if (Lock(GrainRoute.Share)) return true;
            GrainErrand = GrainErrandStage.Manifest;
            return false;
        }

        public bool CollectGrainSack()
        {
            if (!GrainErrandActive || GrainErrand != GrainErrandStage.Permit || Route != GrainRoute.Share) return false;
            GrainErrand = GrainErrandStage.Carrying;
            return true;
        }

        public bool DeliverGrainSack()
        {
            if (!GrainErrandActive || GrainErrand != GrainErrandStage.Carrying || Location(Baker) == "home") return false;
            GrainErrand = GrainErrandStage.Delivered;
            return true;
        }

        // 저장 복원에서 기존 분기 예약을 재현하기 전에 호출한다.
        public bool RestoreGrainErrand(int value, GrainRoute route)
        {
            if (!Enum.IsDefined(typeof(GrainErrandStage), value)) return false;
            var stage = (GrainErrandStage)value;
            if (stage >= GrainErrandStage.Permit && (route != GrainRoute.Share || GrainQuest != GrainQuestIntent.Accepted)) return false;
            if (stage == GrainErrandStage.Manifest && (route == GrainRoute.Share || route == GrainRoute.Ship)) return false;
            if (stage == GrainErrandStage.Manifest && GrainQuest != GrainQuestIntent.Accepted && GrainQuest != GrainQuestIntent.Declined) return false;
            GrainErrand = stage;
            return true;
        }

        /// <summary>제빵사의 설명을 실제로 들었을 때만 제안을 기록한다.</summary>
        public bool OfferGrainQuest()
        {
            if (Route != GrainRoute.Open || GrainQuest != GrainQuestIntent.Unknown) return false;
            GrainQuest = GrainQuestIntent.Offered;
            return true;
        }

        /// <summary>플레이어가 직접 답한 경우에만 의뢰를 수락하거나 거절한다.</summary>
        public bool ChooseGrainQuest(bool accept)
        {
            if (Route != GrainRoute.Open || GrainQuest == GrainQuestIntent.Unknown) return false;
            var next = accept ? GrainQuestIntent.Accepted : GrainQuestIntent.Declined;
            if (GrainQuest == next) return false;
            GrainQuest = next;
            return true;
        }

        /// <summary>이전 저장의 기본값은 Unknown이다. 복원은 배급 결정이나 보상을 바꾸지 않는다.</summary>
        public bool RestoreGrainQuest(int value)
        {
            if (!Enum.IsDefined(typeof(GrainQuestIntent), value)) return false;
            GrainQuest = (GrainQuestIntent)value;
            return true;
        }
        public int DecisionMinute { get; private set; } = -1;
        public bool Applied { get; private set; }
        public bool GateBlocked => Applied && Guard.GrainMemory?.Witnessed == true;
        public bool Shipment => Applied && Route == GrainRoute.Ship;
        public int Coins { get; private set; }
        public const int LodgingPrice = 8;
        public int LodgingNights { get; private set; }

        /// <summary>여관에서 선불로 숙박한다. 부족하면 세계 시계와 돈 모두 불변이다.</summary>
        public bool TryLodge()
        {
            if (Coins < LodgingPrice) return false;
            Coins -= LodgingPrice;
            LodgingNights++;
            Sleep();
            return true;
        }

        /// <summary>저장 복원에서 이미 기록된 세계 시각은 재생하지 않고 숙박 지출만 복원한다.</summary>
        public bool RestoreLodging(int nights)
        {
            if (LodgingNights != 0 || nights < 0 || nights > Coins / LodgingPrice) return false;
            Coins -= nights * LodgingPrice;
            LodgingNights = nights;
            return true;
        }
        public int Bread { get; private set; }
        /// <summary>첫 재입고 전까지 산 수량이다. 복원 시 적용 단가를 구별한다.</summary>
        public int BoughtBeforeDawn { get; private set; }
        public int Stock { get; private set; }
        public int Price { get; private set; }

        /// <summary>모든 경로에서 마감 예약을 등록하므로 게시판을 읽지 않아도 시간이 진행된다.</summary>
        public WorldState(WorldRules rules, WorldDefinitions registry)
        {
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            EventSchedule = new EventScheduler(Clock);
            foreach (var key in new[] { "event.grain", "item.bread", "warehouse", "home", "inn" })
                registry.Require(key);
            Baker = new Resident("npc.baker", "market", registry);
            Guard = new Resident("npc.guard", "gate", registry);
            Boatman = new Resident("npc.boatman", "dock", registry);
            Coins = rules.Coins; Stock = rules.Stock; Price = rules.Price;
            Clock.Schedule(rules.Deadline, "event.grain/deadline", () =>
            {
                if (Route == GrainRoute.Open) Lock(GrainRoute.Missed);
            });
        }

        /// <summary>장소와 마감 시각을 재검사한다. 다른 장소, 중복, 방관 강제 선택은 거부한다.</summary>
        public bool Choose(string place, GrainRoute route)
        {
            if (Route != GrainRoute.Open || Clock.AbsoluteMinute >= Rules.Deadline) return false;
            if ((place == "warehouse" && route == GrainRoute.Share) ||
                (place == "dock" && route == GrainRoute.Ship))
                return Lock(route);
            return false;
        }

        private bool Lock(GrainRoute route)
        {
            // 예약이 실패한 경우에는 신뢰와 결정 상태도 건드리지 않는다.
            if (!Clock.Schedule(Rules.Dawn, "event.grain/day2", Apply)) return false;
            Route = route;
            DecisionMinute = Clock.AbsoluteMinute;
            if (route == GrainRoute.Share)
            {
                Guard.Remember(DecisionMinute, GrainErrand < GrainErrandStage.Permit, 0);
                Baker.Remember(DecisionMinute, false, Rules.Trust);
            }
            if (route == GrainRoute.Ship) Boatman.Remember(DecisionMinute, true, Rules.Trust);
            return true;
        }

        private void Apply()
        {
            if (Applied) return;
            Applied = true;
            switch (Route)
            {
                case GrainRoute.Share: Stock = Rules.ShareStock; Price = Rules.SharePrice; break;
                case GrainRoute.Ship: Stock = Rules.ShipStock; Price = Rules.ShipPrice; break;
                case GrainRoute.Missed: Stock = 0; Price = 0; break;
            }
        }

        /// <summary>위치 조회는 절대 시간으로 계산해 수면 직후와 일반 진행 결과가 같다.</summary>
        public string Location(Resident resident)
        {
            int minute = Clock.AbsoluteMinute % 1440;
            int hour = minute / 60;
            if (hour >= Rules.HomeHour || minute < Rules.Dawn % 1440) return "home";
            // 배편을 기다리는 제빵사도 밤에는 귀가한다. 새벽에는 기존 F01 단서를 위해 부두로 간다.
            if (Applied && Route == GrainRoute.Missed && resident == Baker) return "dock";
            if (hour < Rules.WorkHour) return "home";
            return hour >= Rules.InnHour ? "inn" : resident.Workplace;
        }

        /// <summary>빵 한 개만 거래한다. 실패 시 금액·재고·가방은 모두 유지된다.</summary>
        public bool BuyBread()
        {
            if (Stock <= 0 || Coins < Price) return false;
            if (!Applied) BoughtBeforeDawn++;
            Stock--; Coins -= Price; Bread++;
            return true;
        }

        /// <summary>현재보다 늦은 첫 새벽까지 이동한다. 마감 시각과 예약 효과를 생략하지 않는다.</summary>
        public void Sleep()
        {
            int hourMinute = Rules.Dawn % 1440;
            int now = Clock.AbsoluteMinute;
            int next = now - now % 1440 + hourMinute;
            Clock.AdvanceUntil(checked(next > now ? next : next + 1440));
        }
    }
}
