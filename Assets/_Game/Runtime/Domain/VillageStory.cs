namespace Ashbound.Domain
{
    /// <summary>표시 문구와 실제 명령을 분리해 대화가 바뀌어도 다른 행동을 실행하지 않는다.</summary>
    public enum VillageCommand { None, Share, Ship, Buy, Rest, Pass, Petition, Escort, Persuade, TakeManifest, ShowManifest, CollectSack, DeliverSack }

    /// <summary>현재 장소에서 선택할 수 있는 행동과 결과. 대화창은 실행 직전에 조건을 재확인한다.</summary>
    public static class VillageStory
    {
        public static VillageCommand ActionAt(WorldState w, string place)
        {
            switch (place)
            {
                case "warehouse": return w.Route == GrainRoute.Open ? VillageCommand.Share : VillageCommand.None;
                case "dock":
                    if (w.Route == GrainRoute.Open) return VillageCommand.Ship;
                    if (w.Shipment) return VillageCommand.Escort;
                    if (w.Applied && w.Route == GrainRoute.Missed) return VillageCommand.Persuade;
                    break;
                case "market": return w.Stock > 0 ? VillageCommand.Buy : VillageCommand.None;
                case "home": return VillageCommand.Rest;
                case "gate": return VillageCommand.Pass;
            }
            return VillageCommand.None;
        }

        /// <summary>표지나 건물은 주민 ID로 취급하지 않는다.</summary>
        public static Resident FindResident(WorldState world, string id) => id switch
        {
            "npc.baker" => world.Baker,
            "npc.guard" => world.Guard,
            "npc.boatman" => world.Boatman,
            _ => null
        };

        /// <summary>사람의 ID와 영업 상태로 명령을 결정한다. 표지 앞에 서도 거래할 수 없다.</summary>
        public static VillageCommand ResidentAction(WorldState world, string id)
        {
            var actor = FindResident(world, id);
            if (actor == null || world.Location(actor) == "home") return VillageCommand.None;
            if (actor == world.Baker)
            {
                if (world.Applied && world.Route == GrainRoute.Missed) return VillageCommand.Persuade;
                return world.Location(actor) == "market" && world.Stock > 0 ? VillageCommand.Buy : VillageCommand.None;
            }
            if (actor == world.Boatman)
            {
                if (world.Route == GrainRoute.Open) return VillageCommand.Ship;
                if (world.Shipment) return VillageCommand.Escort;
            }
            return VillageCommand.None;
        }

        /// <summary>확정 시점에 같은 인물의 현재 선택지를 다시 확인한다.</summary>
        public static string ExecuteResident(WorldState world, string id, VillageCommand command)
        {
            var actor = FindResident(world, id);
            if (actor == null || world.Location(actor) == "home") return "지금은 대화할 수 없다.";
            if (command == VillageCommand.Petition && actor == world.Baker && world.GateBlocked)
                return Execute(world, "market", command);
            if (command == VillageCommand.None || command != ResidentAction(world, id))
                return "지금은 선택할 수 없다.";
            return Execute(world, command == VillageCommand.Buy ? "market" : "dock", command);
        }

        /// <summary>실제 플레이에서 가능한 행동만 노출한다. 이전 회차의 F01 명령은 재현/회귀용으로 남긴다.</summary>
        public static VillageCommand PlayAction(WorldState w, string id)
        {
            var actor = FindResident(w, id);
            if (actor != null && w.Location(actor) == "home") return VillageCommand.None;
            if (w.GrainErrandActive)
            {
                if (id == "npc.boatman" && w.GrainErrand == GrainErrandStage.None && w.Location(w.Boatman) == "dock") return VillageCommand.TakeManifest;
                if (id == "npc.guard" && w.GrainErrand == GrainErrandStage.Manifest && w.Location(w.Guard) == "gate") return VillageCommand.ShowManifest;
                if (id == "warehouse" && w.GrainErrand == GrainErrandStage.Permit) return VillageCommand.CollectSack;
                if (id == "npc.baker" && w.GrainErrand == GrainErrandStage.Carrying) return VillageCommand.DeliverSack;
            }
            if (id == "npc.baker" && w.Location(w.Baker) == "market" && w.Stock > 0) return VillageCommand.Buy;
            if (id == "gate") return VillageCommand.Pass;
            if (id == "home") return VillageCommand.Rest;
            return VillageCommand.None;
        }

        public static bool IsErrandAction(VillageCommand command) => command >= VillageCommand.TakeManifest && command <= VillageCommand.DeliverSack;

        public static string ExecutePlayAction(WorldState w, string id, VillageCommand command)
        {
            if (command == VillageCommand.None || PlayAction(w, id) != command) return "지금은 그렇게 할 수 없다.";
            switch (command)
            {
                case VillageCommand.TakeManifest:
                    if (w.ReceiveGrainManifest())
                        return "“여기, 붉은 줄 친 칸이 나루에 남길 몫이야. 창고지기가 숫자를 잘못 옮겼군. 북문 경비에게 이 장부를 보여 줘. 난 배를 비울 수가 없어서 말이지.”";
                    break;
                case VillageCommand.ShowManifest:
                    if (w.GrantLocalGrainPermit())
                        return "“흠… 보관분을 선적분에 적었군. 내 도장을 찍어 주지. 창고지기에게 나루 몫은 남기라고 하마. 문 밖에 내놓은 밀가루 한 포대는 빵집에 가져다줘. 나머지는 일꾼들이 옮길 거다.”";
                    break;
                case VillageCommand.CollectSack:
                    if (w.CollectGrainSack())
                        return "봉인은 그대로 두었다. 경비의 표식이 붙은 밀가루 포대를 들어 올렸다. 제빵사에게 가져가자.";
                    break;
                case VillageCommand.DeliverSack:
                    if (w.DeliverGrainSack())
                        return "“세상에, 드디어 왔군요. 여기 내려 주세요. 남은 밀가루도 일꾼들이 가져온대요. 반죽을 시작해야겠어요. 정말 고마워요. 길 떠나기 전에 들르시면 따뜻한 빵 냄새라도 맡고 가실 수 있겠네요.”";
                    break;
                case VillageCommand.Buy: return ExecuteResident(w, id, command);
                default: return Execute(w, id, command);
            }
            return "상황이 바뀌었다.";
        }

        public static string ResidentOpening(WorldState w, string id)
        {
            var actor = FindResident(w, id);
            if (actor == null) return "";
            if (w.Location(actor) == "home") return "“오늘은 이만 쉬어야겠어.”";
            if (actor == w.Baker)
            {
                if (w.GrainErrand == GrainErrandStage.Carrying) return "“그 포대, 창고에서 가져오신 거예요? 어서 이쪽에 내려 주세요.”";
                if (w.GrainErrand == GrainErrandStage.Delivered)
                    return w.Applied ? "“어서 와요. 아침부터 화덕이 뜨끈하네요. 오늘은 어린애들 몫도 챙겨 둘 수 있겠어요.”"
                        : "“이제 반죽을 해야겠네요. 새벽 전에 불을 피워야 하니 오늘은 좀 바쁘겠어요.”";
                if (w.GrainErrand == GrainErrandStage.Permit) return "“경비가 반출을 허락했다면서요? 창고 앞에 내놓은 포대 하나만 먼저 부탁드릴게요.”";
                if (w.Route == GrainRoute.Open)
                    return w.GrainQuest == GrainQuestIntent.Accepted
                        ? "“어떻게, 장부는 찾으셨어요? 여기선 화덕을 비울 수가 없어서요.”"
                        : "“죄송해요, 오늘은 빵이 몇 개 안 남았어요. 창고에 우리 몫의 곡물이 있는데 장부가 잘못됐대요. 제가 화덕을 비울 수가 없어서… 혹시 동쪽 부두의 뱃사공에게 장부를 받아 주실 수 있을까요?”";
                if (w.Route == GrainRoute.Share)
                    return w.Applied ? "“오늘은 화덕에 다시 불을 피웠어요. 다행이에요.”" : "“이제 밀가루가 들어오겠네요. 반죽부터 준비해야겠어요.”";
                if (w.Route == GrainRoute.Ship)
                    return w.Applied ? "“다시 사 온 밀값이 너무 비싸요. 오늘은 조금만 구웠어요.”" : "“배가 떠난다니 걱정이에요. 남은 밀로 버텨 봐야죠.”";
                return w.Applied ? "“화덕은 식었고… 짐을 챙겼어요. 이곳에 남아 있어 봐야 할 일이 없네요.”"
                    : "“오늘 장부가 닫혔대요. 남은 밀가루로는 내일을 버티기 어렵겠네요.”";
            }
            if (actor == w.Guard)
            {
                if (w.GateBlocked) return "“봉인 훼손 기록이 있어. 북문은 통과할 수 없다.”";
                if (w.GrainErrand == GrainErrandStage.Manifest && w.GrainErrandActive) return "“그 장부, 부두에서 가져온 건가? 나루 보관분이 확인되면 내 권한으로 정정할 수 있어.”";
                if (w.GrainErrand >= GrainErrandStage.Permit) return "“나루 몫은 정정했다. 창고 문은 건드리지 말고 일꾼들이 내놓은 포대만 가져가게.”";
                return "“무슨 일인가? 창고는 운송 장부에 적힌 대로 관리한다. 근거 없이 봉인을 풀 수는 없어.”";
            }
            if (actor == w.Boatman)
            {
                if (w.GrainErrandActive && w.GrainErrand == GrainErrandStage.None) return "“빵집에서 보냈다고? 마침 장부 숫자가 이상하더군. 나루에 남길 포대까지 선적분에 적혀 있어. 원본 사본을 가져가겠나?”";
                if (w.GrainErrand >= GrainErrandStage.Permit) return "“경비가 장부를 고쳤다더군. 나루 몫은 빼 두고 나머지 짐만 실을 거야. 이제야 일이 풀리네.”";
                if (w.GrainErrand == GrainErrandStage.Manifest) return "“경비에게 그 장부를 보여 줘. 도장이 없으면 창고지기가 짐을 내주지 않을 거야.”";
                return "“오늘은 장부 맞추느라 정신이 없군. 강물이 더 불기 전에 일을 끝내야지.”";
            }
            return "";
        }

        public static string BakerQuestion(WorldState w, int question)
        {
            if (w.Route == GrainRoute.Open && w.GrainQuest != GrainQuestIntent.Accepted)
                return question == 0 ? "장부를 받아 올게요." : "미안해요, 지금은 갈 길이 있어서요.";
            if (w.Route == GrainRoute.Open && w.GrainQuest == GrainQuestIntent.Accepted)
                return question == 0 ? "누구에게 가면 되죠?" : "미안해요, 더는 도와드리기 어려워요.";
            return question == 0 ? "이 근처 길은 어떤가요?" : "빵은 언제 구우세요?";
        }

        public static string BakerReply(WorldState w, int question)
        {
            if (w.Route != GrainRoute.Open)
                return question == 0 ? "“남쪽 큰길은 갈림길로 이어져요. 강가 길은 비가 오면 미끄러우니 조심하세요.”"
                    : "“해 뜨기 전에 화덕에 불을 붙여요. 밀가루가 없으면 그날은 쉬어야죠.”";
            if (question == 1)
            {
                w.ChooseGrainQuest(false);
                return "“알겠어요. 붙잡지 않을게요. 좋은 길 되세요.”";
            }
            w.OfferGrainQuest();
            w.ChooseGrainQuest(true);
            return w.GrainErrand == GrainErrandStage.Manifest
                ? "“그 장부를 북문 경비에게 보여 주세요. 그분 도장이 있어야 창고에서 밀가루를 받을 수 있어요.”"
                : "“정말 고마워요. 동쪽 부두의 뱃사공에게 나루 보관분이 적힌 장부를 받아 주세요. 경비에게 보여 주면 창고에서 우리 몫을 받을 수 있을 거예요.”";
        }

        /// <summary>첫날의 손익과 다음 날의 후속 단서를 표시한다. 수치는 회차 규칙에서 읽는다.</summary>
        public static string Describe(WorldState w, string place, string note)
        {
            if (place == "ranger" || place == "herbalist") return note;
            var r = w.Rules;
            string cutoff = $"{r.Deadline / 60:00}:00";
            string market = $"빵 {w.Stock}개 · 개당 {w.Price}닢 · 소지금 {w.Coins}닢 · 가방 {w.Bread}개";
            if (place == "market")
                return w.Stock == 0 ? (w.Applied && w.Route == GrainRoute.Missed
                    ? "화덕이 식었다. 제빵사가 떠날 채비를 하러 부두로 갔다." : "오늘 준비한 빵이 모두 팔렸다.") : market;
            if (w.Route == GrainRoute.Open)
            {
                if (place == "gate" || place == "home")
                    return place == "home" ? "여행자가 쉬어 갈 수 있는 숙소다." : $"경비대 공고: 오늘 {cutoff}까지 반출 장부를 정리한다. 허가 없는 곡물 반출을 금한다.";
                return place == "warehouse" ? "문에 붉은 봉인이 걸려 있다. 정식 반출 허가가 없는 포대는 건드릴 수 없다." : $"{note}";
            }
            if (place == "warehouse" && w.GrainErrand >= GrainErrandStage.Permit)
                return w.GrainErrand == GrainErrandStage.Permit ? "문 밖에 경비 표식이 붙은 밀가루 포대가 놓여 있다. 빵집에서 기다리고 있다." : "붉은 봉인은 그대로다. 나루 보관분은 반출 명부에 따로 기록됐다.";
            if (place == "warehouse")
                return w.Route == GrainRoute.Share ? "끊어진 봉인이 문에 매달려 있다. 경비가 위반을 기록했다." :
                    "자물쇠가 걸려 있다. 배급 결정은 이미 끝났다.";
            if (place == "dock" && w.Shipment) return "잔교에 짐이 쌓여 있다. 뱃사공이 다음 일을 맡아 달라고 한다.";
            if (place == "dock" && w.Applied && w.Route == GrainRoute.Missed) return "제빵사가 마지막 짐을 묶고 있다. 아직 배는 떠나지 않았다.";
            if (place == "gate")
                return w.GateBlocked ? "경비가 내 이름을 짚었다. “창고 봉인을 부순 사람은 통과할 수 없다.”" :
                    w.Route == GrainRoute.Missed ? "배급 공고가 뜯겨 나갔다. 게시판에는 못 두 개만 남았다." : "공고가 마감됐다. 통행이 허용된다.";
            return w.Applied ? note : "오늘의 곡물 결정은 끝났다. 시장의 변화는 다음 날 확인할 수 있다. 지금도 남쪽 갈림길로 여행할 수 있다.";
        }

        public static string Caption(VillageCommand command) => command switch
        {
            VillageCommand.TakeManifest => "장부 사본을 받는다",
            VillageCommand.ShowManifest => "장부를 건넨다",
            VillageCommand.CollectSack => "밀가루 포대를 든다",
            VillageCommand.DeliverSack => "밀가루 포대를 내려놓는다",
            VillageCommand.Share => "봉인을 끊고 주민에게 배급한다",
            VillageCommand.Ship => "공식 운송을 승인한다",
            VillageCommand.Rest => "다음 새벽까지 잔다",
            VillageCommand.Buy => "빵 한 개를 산다",
            VillageCommand.Pass => "성문을 지나 숲으로 간다",
            VillageCommand.Petition => "제빵사에게 탄원서를 부탁한다",
            VillageCommand.Escort => "호송 일감을 묻는다",
            VillageCommand.Persuade => "제빵사에게 남아 달라고 부탁한다",
            _ => ""
        };

        public static string Consequence(WorldState w, VillageCommand command) => command switch
        {
            VillageCommand.Share => $"주민에게 곡물을 풀어 준다. 다음 날 빵 {w.Rules.ShareStock}개, 개당 {w.Rules.SharePrice}닢. 경비가 위반을 기록하고 다음 날 북문을 막는다. 남쪽 길은 이용할 수 있다. 결정은 되돌릴 수 없다.",
            VillageCommand.Ship => $"공식 운송장에 서명한다. 마을 곡물은 외지로 나가고 내일 빵 {w.Rules.ShipStock}개, 개당 {w.Rules.ShipPrice}닢이 된다. 북문은 열린다. 결정은 되돌릴 수 없다.",
            VillageCommand.Rest => $"다음 {w.Rules.Dawn % 1440 / 60:00}:00까지 시간이 흐른다." +
                (w.Route == GrainRoute.Open ? " 배급 마감을 넘기면 내일 빵을 팔 수 없다." : ""),
            VillageCommand.Buy => $"여행용 빵 한 개를 가방에 넣는다. {w.Price}닢이며 지금 {w.Coins}닢이 있다. 곡물 의뢰와는 관계없는 선택적 구매다.",
            _ => Caption(command)
        };

        /// <summary>현재 지점과 명령이 일치하는 경우만 실행한다. 후속 일감은 첫 대사까지만 제공한다.</summary>
        public static string Execute(WorldState w, string place, VillageCommand command)
        {
            if (command != ActionAt(w, place) && !(place == "market" && w.GateBlocked && command == VillageCommand.Petition))
                return "상황이 바뀌었다. 다시 주변을 살펴보자.";
            switch (command)
            {
                case VillageCommand.Share:
                    if (w.Choose(place, GrainRoute.Share)) return $"봉인을 끊었다. 주민에게 곡물을 풀기로 결정했다. 제빵사 신뢰 +{w.Baker.Trust}. 경비가 위반을 기록했다. 오늘의 의뢰는 끝났다. 제빵사와 이야기하거나 남쪽 갈림길로 떠나자.";
                    break;
                case VillageCommand.Ship:
                    if (w.Choose(place, GrainRoute.Ship)) return $"운송장에 서명했다. 뱃사공 신뢰 +{w.Boatman.Trust}. 정식 반출이 확정됐다. 오늘의 의뢰는 끝났다. 북문 또는 남쪽 갈림길로 여행을 이어가자.";
                    break;
                case VillageCommand.Rest:
                    w.Sleep();
                    return $"{w.Clock.Day}일째 아침. " + Describe(w,"market","");
                case VillageCommand.Buy:
                    return w.BuyBread() ? $"빵을 샀다. 가방 {w.Bread}개 · 남은 돈 {w.Coins}닢." : "소지금이 부족하다.";
                case VillageCommand.Pass: return w.GateBlocked ? "성문이 잠겨 있다. 제빵사에게 탄원서를 부탁해 보자." : "성문 통로가 열려 있다.";
                case VillageCommand.Petition: return "“당신 덕에 화덕에 불을 붙였어요. 이웃들에게도 서명을 받아 볼게요.”";
                case VillageCommand.Escort: return "“다음 배에는 호위가 필요해. 강 상류에 도적이 있거든.”";
                case VillageCommand.Persuade: return "“하루만 더 기다려 보지. 내일도 밀이 오지 않으면 떠날 거야.”";
            }
            return "지금은 선택할 수 없다.";
        }
    }
}
