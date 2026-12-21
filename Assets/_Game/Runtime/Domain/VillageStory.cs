namespace Ashbound.Domain
{
    /// <summary>표시 문구와 실제 명령을 분리해 대화가 바뀌어도 다른 행동을 실행하지 않는다.</summary>
    public enum VillageCommand { None, Share, Ship, Buy, Rest, Pass, Petition, Escort, Persuade }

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

        /// <summary>첫 만남에 사건의 원인, 각자의 사정과 플레이어에게 바라는 행동을 설명한다.</summary>
        public static string ResidentOpening(WorldState world, string id)
        {
            var actor = FindResident(world, id);
            if (actor == null) return "";
            if (world.Location(actor) == "home")
                return "“오늘 일은 끝났어. 이제 집에 들어가야겠어.”";
            string cutoff = $"{world.Rules.Deadline / 60:00}:00";
            if (actor == world.Baker)
            {
                if (world.Route == GrainRoute.Open)
                    return $"“여행자님, 잠시만요. 밀가루가 바닥났어요. 창고에는 곡물이 있지만 경비대가 반출을 막고 있죠. {cutoff}까지 부두로 보내면 우리 몫은 줄어요. 가족들이 굶기 전에 방법을 찾아 주시겠어요?”";
                if (world.Route == GrainRoute.Share)
                    return world.Applied
                        ? "“덕분에 화덕에 다시 불을 붙였어요. 하지만 경비가 당신을 찾고 있어요. 북문은 막혔으니 남쪽 갈림길로 가세요.”"
                        : "“봉인이 풀렸다는 소식 들었어요. 밀을 받아 빵을 구울 수 있겠네요. 경비가 당신을 기억할 테니 북문은 조심하세요.”";
                if (world.Route == GrainRoute.Ship)
                    return world.Applied
                        ? "“배가 돌아왔지만 곡물값이 올랐어요. 오늘은 빵을 조금밖에 못 구웠네요. 그래도 길은 열려 있겠지요.”"
                        : "“운송을 택하셨군요. 내일 밀을 다시 사야 하니 빵값은 오르겠지요. 그래도 성문을 지날 수 있을 거예요.”";
                return world.Applied
                    ? "“밀을 구하지 못했어요. 화덕은 식었고, 부두에서 떠날 채비를 하고 있어요. 당신도 남쪽 길로 떠날 수 있어요.”"
                    : "“명부가 닫혔어요. 이제 곡물을 구할 길이 없네요. 내일이면 화덕도 식겠지요.”";
            }

            if (actor == world.Guard)
                return world.GateBlocked ? "“봉인을 끊은 사람은 북문을 지나갈 수 없다. 남쪽 갈림길은 이 문과 별개다.”"
                    : world.Route == GrainRoute.Open
                        ? $"“대화재 이후 이곳은 곡물을 함부로 풀 수 없다. {cutoff}까지 운송 명부를 닫는다. 창고 봉인을 끊으면 기록할 거다. 부두에서 공식 반출을 선택하면 통행은 허용한다.”"
                        : "“배급 명부는 닫혔다. 북문 밖 숲길이나 남쪽 갈림길로 갈 수 있다.”";
            if (actor == world.Boatman)
            {
                if (world.Route == GrainRoute.Open)
                    return $"“곡물을 배에 실어 외지로 보내야 해. 대신 마을은 곡물을 다시 사 와야 하지. {cutoff} 전에 운송장에 서명하면 정식 반출로 처리할 수 있어. 너는 어떤 쪽을 택할 건가?”";
                if (world.Route == GrainRoute.Share)
                    return "“창고 봉인이 끊겼군. 이번 곡물 운송은 취소됐어. 나루를 떠날 거라면 남쪽 갈림길의 이정표를 찾아.”";
                if (world.Route == GrainRoute.Ship)
                    return world.Applied ? "“운송은 끝났어. 북문과 남쪽 갈림길은 열려 있다. 오늘 네 여행을 이어가도 돼.”"
                        : "“운송장 서명은 끝났어. 곡물은 예정대로 나갈 거야. 네가 더 할 일은 없어. 남쪽 갈림길로 떠나도 된다.”";
                return "“운송 명부가 닫혔어. 이번 배에는 곡물을 못 실어. 길을 떠나려면 남쪽 이정표를 찾아.”";
            }
            return "";
        }

        /// <summary>의뢰 제안과 수행 중 질문의 문구를 구분한다. 구매는 의뢰와 별개의 거래다.</summary>
        public static string BakerQuestion(WorldState w, int question)
        {
            if (w.Route != GrainRoute.Open)
                return question == 0 ? "결정 이후 마을은 어떻게 됐나요?" : "이제 어디로 가면 될까요?";
            if (w.GrainQuest == GrainQuestIntent.Accepted)
                return question == 0 ? "창고에서 무엇을 해야 하죠?" : "의뢰를 그만두겠다";
            return question == 0 ? "방법을 찾아보겠다고 한다 (의뢰 수락)" : "지금은 관여하지 않겠다";
        }

        /// <summary>제빵사의 부탁은 명시적 선택에서만 수락하며 세계 선택을 확정하지 않는다.</summary>
        public static string BakerReply(WorldState w, int question)
        {
            if (w.Route != GrainRoute.Open)
            {
                if (question == 0) return ResidentOpening(w, "npc.baker");
                return w.GateBlocked || w.Route == GrainRoute.Share
                    ? "“남쪽 길 끝의 갈림길 이정표를 찾아요. 북문을 지나지 않고도 여행을 계속할 수 있어요.”"
                    : "“북문은 숲길이고 남쪽 길은 갈림길로 이어져요. 이곳에 더 머무르셔도 돼요.”";
            }
            if (question == 1)
            {
                w.ChooseGrainQuest(false);
                return "“알겠어요. 붙잡지 않을게요. 북문이나 남쪽 갈림길로 떠나셔도 돼요. 곡물 문제는 우리끼리 방법을 찾아볼게요.”";
            }
            w.OfferGrainQuest();
            w.ChooseGrainQuest(true);
            return "“고마워요. 동쪽 부두의 뱃사공에게 운송 이야기를 듣거나 창고 문을 조사해 주세요. 봉인을 끊으면 주민 몫을 지킬 수 있지만 경비가 기억할 거예요. 어느 쪽을 택할지는 당신에게 맡길게요.”";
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
                    return place == "home" ? "여행자가 쉬어 갈 수 있는 숙소다. 잠을 자면 시간이 흐른다. 쉬지 않고도 여행을 이어갈 수 있다." : $"경비대 공고: {cutoff}까지 곡물 반출을 결정한다. 봉인을 끊으면 통행 제재를 받는다. 공식 운송은 동쪽 부두에서 처리한다.";
                return place == "warehouse" ? $"곡물이 든 포대가 문 너머에 쌓여 있다. 주민에게 풀려면 경비대의 붉은 봉인을 끊어야 한다. {cutoff} 마감. 공식 반출은 동쪽 부두의 뱃사공에게 물어보자." : $"{note}  배급 마감 {cutoff}.";
            }
            if (place == "warehouse")
                return w.Route == GrainRoute.Share ? "끊어진 봉인이 문에 매달려 있다. 경비가 내 얼굴을 기억한다." :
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
