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

        /// <summary>상인이 실제로 시장에서 영업하는지 현재 일정으로 표시한다.</summary>
        public static string ResidentOpening(WorldState world, string id)
        {
            var actor = FindResident(world, id);
            if (actor != null && world.Location(actor) == "home")
                return "“오늘 일은 끝났어. 이제 집에 들어가야겠어.”";
            if (actor == world.Baker)
            {
                if (world.Applied && world.Route == GrainRoute.Missed)
                    return "“화덕 열쇠는 이웃에게 맡겼어요. 아직 배는 떠나지 않았어요.”";
                if (world.Location(actor) != "market")
                    return $"“오늘 장사는 끝났어요. {world.Rules.WorkHour:00}:00에 다시 문을 열어요.”";
                return Describe(world, "market", "");
            }

            if (actor == world.Guard)
                return world.GateBlocked ? "“창고의 봉인을 끊은 사람은 성문을 지나갈 수 없다.”"
                    : "“성문 앞에 오늘 공고가 붙어 있다. 나가거든 돌아올 시간을 잘 봐.”";
            if (actor == world.Boatman)
                return world.Shipment ? "“물자는 실었어. 다음 배에는 품삯을 받고 함께 갈 사람이 필요해.”"
                    : "“창고에서 곡물을 보내면 잔교에서 배를 준비할 수 있어.”";
            return "";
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
                    return $"{cutoff}까지 창고를 열면 빵값이 내리지만 통행이 막힌다. 부두 운송은 통행을 지키지만 빵값이 오른다. 미결이면 내일은 빵이 없다.";
                return $"{note}  배급 마감 {cutoff}.";
            }
            if (place == "warehouse")
                return w.Route == GrainRoute.Share ? "끊어진 봉인이 문에 매달려 있다. 경비가 내 얼굴을 기억한다." :
                    "자물쇠가 걸려 있다. 배급 결정은 이미 끝났다.";
            if (place == "dock" && w.Shipment) return "잔교에 짐이 쌓여 있다. 뱃사공이 다음 일을 맡아 달라고 한다.";
            if (place == "dock" && w.Applied && w.Route == GrainRoute.Missed) return "제빵사가 마지막 짐을 묶고 있다. 아직 배는 떠나지 않았다.";
            if (place == "gate")
                return w.GateBlocked ? "경비가 내 이름을 짚었다. “창고 봉인을 부순 사람은 통과할 수 없다.”" :
                    w.Route == GrainRoute.Missed ? "배급 공고가 뜯겨 나갔다. 게시판에는 못 두 개만 남았다." : "공고가 마감됐다. 통행이 허용된다.";
            return w.Applied ? note : $"결정이 끝났다. 내일 {r.Dawn % 1440 / 60:00}:00에 결과가 드러난다.";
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
            VillageCommand.Share => $"내일 빵 {w.Rules.ShareStock}개, 개당 {w.Rules.SharePrice}닢. 경비가 목격해 성문 통행이 막힌다. 되돌릴 수 없다.",
            VillageCommand.Ship => $"내일 빵 {w.Rules.ShipStock}개, 개당 {w.Rules.ShipPrice}닢. 성문 통행은 유지된다. 되돌릴 수 없다.",
            VillageCommand.Rest => $"다음 {w.Rules.Dawn % 1440 / 60:00}:00까지 시간이 흐른다." +
                (w.Route == GrainRoute.Open ? " 배급 마감을 넘기면 내일 빵을 팔 수 없다." : ""),
            VillageCommand.Buy => $"빵 한 개에 {w.Price}닢이다. 지금 {w.Coins}닢이 있다.",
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
                    if (w.Choose(place, GrainRoute.Share)) return $"봉인을 끊었다. 제빵사 신뢰 +{w.Baker.Trust}. 경비가 위반을 기록했다.";
                    break;
                case VillageCommand.Ship:
                    if (w.Choose(place, GrainRoute.Ship)) return $"운송장에 서명했다. 뱃사공 신뢰 +{w.Boatman.Trust}. 창고가 잠겼다.";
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
