using System;
using System.Collections.Generic;

namespace Ashbound.Domain
{
    /// <summary>새 마을 주민이 사용하는 지역 로컬 타일 좌표다.</summary>
    public readonly struct TownPoint
    {
        public readonly float X, Y;
        public TownPoint(float x, float y) { X = x; Y = y; }
        public static TownPoint Lerp(TownPoint a, TownPoint b, float t) =>
            new TownPoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        internal static float Distance(TownPoint a, TownPoint b) =>
            Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
    }

    public enum TownFacing { South, East, North, West }
    public enum TownActivity { Home, Work, Errand, Evening, Walking }

    /// <summary>이전 목적지에서 출발하여 지정된 길을 거쳐 도착하는 한 방문이다. 시각은 마을 현지 분이다.</summary>
    public sealed class TownVisit
    {
        public int Depart { get; }
        public int Arrive { get; }
        public TownActivity Activity { get; }
        public TownPoint Position { get; }
        public TownPoint? Via { get; }
        public TownFacing Facing { get; }
        public string Line { get; }

        internal TownVisit(int depart, int arrive, TownActivity activity, TownPoint position, TownFacing facing,
            string line, TownPoint? via = null)
        {
            Depart = depart;
            Arrive = arrive;
            Activity = activity;
            Position = position;
            Via = via;
            Facing = facing;
            Line = line;
        }
    }

    /// <summary>현재 분의 위치·방향·대사를 같은 일정에서 계산한 결과다.</summary>
    public readonly struct TownResidentSample
    {
        public readonly TownPoint Position;
        public readonly TownFacing Facing;
        public readonly TownActivity Activity;
        public readonly string Line;
        /// <summary>근무·심부름 중에도 걷고 있는지는 별도로 표시한다.</summary>
        public readonly bool Moving;
        internal TownResidentSample(TownPoint position, TownFacing facing, TownActivity activity, string line, bool moving = false)
        { Position = position; Facing = facing; Activity = activity; Line = line; Moving = moving; }
    }

    /// <summary>회차나 프레임 상태를 저장하지 않는 마을 주민 한 사람의 일과다.</summary>
    public sealed class TownResidentSchedule
    {
        private readonly TownVisit[] _visits;
        private readonly string _walking;
        private readonly TownPoint _round;
        private readonly int _phase;
        public string Id { get; }
        public string Name { get; }
        public string Job { get; }
        public IReadOnlyList<TownVisit> Visits { get; }

        internal TownResidentSchedule(string id, string name, string job, string walking, TownPoint round, int phase,
            params TownVisit[] visits)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(job) ||
                string.IsNullOrWhiteSpace(walking) || visits == null || visits.Length < 2 ||
                visits[0].Depart != 0 || visits[0].Arrive != 0 || visits[0].Activity != TownActivity.Home ||
                visits[visits.Length - 1].Activity != TownActivity.Home ||
                TownPoint.Distance(visits[0].Position, visits[visits.Length - 1].Position) != 0)
                throw new ArgumentException("주민 일정의 이름과 자정 귀가 지점을 확인하세요.");

            for (int i = 1; i < visits.Length; i++)
            {
                var previous = visits[i - 1];
                var next = visits[i];
                if (next.Depart < previous.Arrive || next.Arrive <= next.Depart || next.Arrive > 1439 ||
                    !AlongLane(previous.Position, next.Via ?? next.Position) ||
                    (next.Via.HasValue && !AlongLane(next.Via.Value, next.Position)) ||
                    string.IsNullOrWhiteSpace(next.Line) || next.Activity == TownActivity.Walking)
                    throw new ArgumentException("주민 이동 시각과 가로·세로 이동 경로를 확인하세요.");
            }
            if (round.X == 0 || round.Y == 0 || phase < 0 || phase > 5)
                throw new ArgumentException("작업 순회 폭과 시작 간격을 확인하세요.");
            Id = id; Name = name; Job = job; _walking = walking; _round = round; _phase = phase;
            _visits = (TownVisit[])visits.Clone();
            Visits = Array.AsReadOnly(_visits);
        }

        /// <summary>세계 시계는 다음 볼일을 고를 뿐이다. 실제 좌표와 걷는 속도는 화면 보행기가 관리한다.</summary>
        public TownVisit Appointment(double minuteOfDay)
        {
            double minute = ((minuteOfDay % 1440d) + 1440d) % 1440d;
            for (int i = _visits.Length - 1; i >= 0; i--)
                if (minute >= _visits[i].Depart) return _visits[i];
            return _visits[0];
        }

        /// <summary>도착 후 실제 보행기로 순서대로 찾아갈 작업 지점이다.</summary>
        public TownPoint DutyWaypoint(TownVisit visit, int leg)
        {
            var anchor = visit.Position;
            if (visit.Activity == TownActivity.Home) return anchor;
            switch (leg & 3)
            {
                case 1: return new TownPoint(anchor.X + _round.X, anchor.Y);
                case 2: return new TownPoint(anchor.X + _round.X, anchor.Y + _round.Y);
                case 3: return new TownPoint(anchor.X, anchor.Y + _round.Y);
                default: return anchor;
            }
        }

        public string Speech(TownVisit visit, bool travelling) => travelling ? _walking : visit.Line;

        private static bool AlongLane(TownPoint a, TownPoint b) => a.X == b.X || a.Y == b.Y;

        /// <summary>시간 건너뛰기·재진입 후에도 같은 시각에 같은 위치를 복구한다.</summary>
        public TownResidentSample Sample(double minuteOfDay)
        {
            if (double.IsNaN(minuteOfDay) || double.IsInfinity(minuteOfDay))
                throw new ArgumentOutOfRangeException(nameof(minuteOfDay));
            double minute = ((minuteOfDay % 1440d) + 1440d) % 1440d;
            var previous = _visits[0];
            for (int i = 1; i < _visits.Length; i++)
            {
                var next = _visits[i];
                if (minute < next.Depart) return DuringVisit(previous, next.Depart, minute);
                if (minute < next.Arrive)
                    return Walking(previous.Position, next, (float)((minute - next.Depart) / (next.Arrive - next.Depart)));
                previous = next;
            }
            return Still(previous);
        }

        private static TownResidentSample Still(TownVisit visit) =>
            new TownResidentSample(visit.Position, visit.Facing, visit.Activity, visit.Line);

        private TownResidentSample DuringVisit(TownVisit visit, int depart, double minute)
        {
            if (visit.Activity == TownActivity.Home) return Still(visit);

            // 같은 일터에서도 물건을 정리하고 돌아온다. 마지막에 끝내지 못하는 순회는
            // 시작하지 않아 출발 시점에 앵커로 순간 이동하지 않는다.
            double start = visit.Arrive + 1.25 + _phase * .65;
            if (minute < start) return Still(visit);
            double speed = .68 + _phase * .025;
            double horizontal = Math.Abs(_round.X) / speed;
            double vertical = Math.Abs(_round.Y) / speed;
            double pause = .9 + _phase * .1;
            double interval = 2 * (horizontal + vertical) + 3 * pause + 2.5 +
                (visit.Activity == TownActivity.Evening ? 1.5 : 0);
            double round = Math.Floor((minute - start) / interval);
            double roundStart = start + round * interval;
            if (roundStart + interval > depart) return Still(visit);
            double remaining = minute - roundStart;
            var anchor = visit.Position;
            var to = anchor;
            TownFacing facing = visit.Facing;
            for (int leg = 0; leg < 4; leg++)
            {
                var from = to;
                switch (leg)
                {
                    case 0: to = new TownPoint(anchor.X + _round.X, anchor.Y); break;
                    case 1: to = new TownPoint(anchor.X + _round.X, anchor.Y + _round.Y); break;
                    case 2: to = new TownPoint(anchor.X, anchor.Y + _round.Y); break;
                    default: to = anchor; break;
                }
                facing = Direction(from, to, facing);
                double duration = leg % 2 == 0 ? horizontal : vertical;
                if (remaining < duration)
                {
                    var p = TownPoint.Lerp(from, to, (float)(remaining / duration));
                    return new TownResidentSample(p, facing, visit.Activity, visit.Line, moving: true);
                }
                remaining -= duration;
                if (leg < 3 && remaining < pause)
                    return new TownResidentSample(to, facing, visit.Activity, visit.Line);
                remaining -= pause;
            }
            return Still(visit);
        }

        private TownResidentSample Walking(TownPoint from, TownVisit next, float fraction)
        {
            TownPoint corner = next.Via ?? next.Position;
            float first = TownPoint.Distance(from, corner);
            float second = TownPoint.Distance(corner, next.Position);
            float distance = (first + second) * fraction;
            TownPoint to;
            if (second > 0 && distance >= first)
            {
                from = corner;
                to = next.Position;
                fraction = (distance - first) / second;
            }
            else
            {
                to = corner;
                fraction = first > 0 ? distance / first : 0;
            }
            return new TownResidentSample(TownPoint.Lerp(from, to, fraction),
                Direction(from, to, next.Facing), TownActivity.Walking, _walking, moving: true);
        }

        private static TownFacing Direction(TownPoint from, TownPoint to, TownFacing fallback) =>
            to.X > from.X ? TownFacing.East : to.X < from.X ? TownFacing.West :
            to.Y > from.Y ? TownFacing.North : to.Y < from.Y ? TownFacing.South : fallback;
    }

    /// <summary>고정 ID로 구분하는 변두리 주민 여섯 명. F01의 주민 세 명과 ID·역할을 공유하지 않는다.</summary>
    public static class TownResidents
    {
        private static TownVisit Visit(int depart, int arrive, TownActivity activity, float x, float y,
            TownFacing facing, string line, TownPoint? via = null) =>
            new TownVisit(depart, arrive, activity, new TownPoint(x, y), facing, line, via);

        private static readonly TownResidentSchedule[] Plans =
        {
            new TownResidentSchedule("npc.seoha", "서하", "등불지기", "빈 등잔을 돌려놓기 전에 서쪽 길부터 봐야지.", new TownPoint(1.25f, -0.9f), 0,
                Visit(0, 0, TownActivity.Home, -17.5f, -6.5f, TownFacing.South, "등불은 문밖에 둘게. 넘어지는 사람은 없어야지."),
                Visit(395, 420, TownActivity.Work, -15, 9, TownFacing.East, "그을린 심지를 깎아야 해. 서쪽 등불이 또 꺼졌거든.", new TownPoint(-15, -6.5f)),
                Visit(995, 1015, TownActivity.Errand, -15, 6.5f, TownFacing.North, "어두워지기 전에 이쪽부터 불을 붙일 거야."),
                Visit(1110, 1135, TownActivity.Evening, -11, 6.5f, TownFacing.West, "낮에 못 본 얼굴도 저녁이면 등불 아래로 모이지."),
                Visit(1250, 1285, TownActivity.Home, -17.5f, -6.5f, TownFacing.South, "오늘은 심지가 남았네. 문밖 등잔에 넣어 둘게.", new TownPoint(-17.5f, 6.5f))),
            new TownResidentSchedule("npc.muun", "무운", "장작꾼", "젖기 전에 장작을 처마 밑에 내려놓고 와야겠어.", new TownPoint(1.15f, 0.8f), 4,
                Visit(0, 0, TownActivity.Home, 11.35f, -12.4f, TownFacing.North, "새벽에 장작 패는 소리가 나도 놀라지 마."),
                Visit(400, 435, TownActivity.Work, 15, 6.5f, TownFacing.East, "마른 장작은 숙소보다 이름 없는 집부터 가져가. 밤이 긴 집들이지.", new TownPoint(15, -12.4f)),
                Visit(950, 980, TownActivity.Errand, 15, -6.5f, TownFacing.South, "젖은 나무는 아궁이 말고 처마 밑에 놔 줘."),
                Visit(1065, 1085, TownActivity.Evening, 11, -6.5f, TownFacing.West, "문이 막힌 집에 오늘도 장작 한 묶음을 놨어. 내일도 놓을 거야."),
                Visit(1225, 1245, TownActivity.Home, 11.35f, -12.4f, TownFacing.South, "손에서 잣나무 연기 냄새가 빠지질 않네.", new TownPoint(11, -12.4f))),
            new TownResidentSchedule("npc.yeoul", "여울", "전령", "오늘 편지는 세 통. 답장은 한 통이라도 받았으면.", new TownPoint(1.5f, 1f), 3,
                Visit(0, 0, TownActivity.Home, -11.7f, 10.4f, TownFacing.East, "늦은 답장은 문 아래로 밀어 넣어 줘."),
                Visit(415, 440, TownActivity.Work, -.75f, 2, TownFacing.East, "받는 사람이 떠났어도 주소는 지우지 않아.", new TownPoint(-.75f, 10.4f)),
                Visit(690, 720, TownActivity.Errand, 6, 6.5f, TownFacing.West, "북쪽 길 짐수레가 오면 미처 못 보낸 편지를 맡길 거야.", new TownPoint(-.75f, 6.5f)),
                Visit(1055, 1080, TownActivity.Evening, -6, 9, TownFacing.South, "답장 속 봉인 밀랍이 이슬에 젖었어.", new TownPoint(6, 9)),
                Visit(1220, 1240, TownActivity.Home, -11.7f, 10.4f, TownFacing.South, "답장 쓰는 집은 밤에야 불이 켜지더라.", new TownPoint(-11.7f, 9))),
            new TownResidentSchedule("npc.haejin", "해진", "그물 수선공", "마른 줄부터 골라야 매듭이 오래 가.", new TownPoint(1.3f, 0.9f), 1,
                Visit(0, 0, TownActivity.Home, 16.5f, -12.6f, TownFacing.West, "문 앞에 그물을 널어 뒀어. 발에 걸리지 않게 조심해."),
                Visit(380, 410, TownActivity.Work, 6, -6.5f, TownFacing.East, "잿물 먹은 줄은 당기면 끊어져. 새 줄을 대야지.", new TownPoint(16.5f, -6.5f)),
                Visit(900, 930, TownActivity.Errand, 6, -9, TownFacing.East, "구멍이 크면 물고기만 빠지는 게 아니야."),
                Visit(1040, 1065, TownActivity.Evening, 11, -9, TownFacing.North, "오늘 건진 건 작은 물고기 셋. 그나마 다 엮은 뒤였어."),
                Visit(1205, 1225, TownActivity.Home, 16.5f, -12.6f, TownFacing.West, "바람에 줄 흔들리는 소리야. 밖에 나갈 건 없어.", new TownPoint(16.5f, -9))),
            new TownResidentSchedule("npc.dayeon", "다연", "약초꾼", "덜 마른 잎부터 바람을 쐬어야겠어.", new TownPoint(1.1f, 0.65f), 5,
                Visit(0, 0, TownActivity.Home, -12.05f, -12.3f, TownFacing.East, "문턱에 둔 쓴뿌리는 함부로 달이지 마."),
                Visit(425, 450, TownActivity.Work, -11, -9, TownFacing.North, "검댕이 묻지 않은 잎은 오늘 것도 조금 남았어.", new TownPoint(-11, -12.3f)),
                Visit(775, 800, TownActivity.Errand, -7, -9, TownFacing.West, "바람이 드는 쪽에 약초를 한 묶음 더 펼쳤어."),
                Visit(1095, 1120, TownActivity.Evening, -4, -9, TownFacing.West, "오늘 기침하던 아이가 따뜻한 물은 마셨는지 모르겠네."),
                Visit(1230, 1260, TownActivity.Home, -12.05f, -12.3f, TownFacing.East, "늦게라도 필요한 약초가 있으면 빈 병을 두고 가.", new TownPoint(-12.05f, -9))),
            new TownResidentSchedule("npc.garam", "가람", "추모지기", "빗물이 마르기 전에 닳은 이름을 다시 읽어야겠어.", new TownPoint(-1.45f, -0.85f), 2,
                Visit(0, 0, TownActivity.Home, 9.5f, 11.05f, TownFacing.East, "밤에 읽던 이름을 아침이면 잊지 않으려 적어 둬."),
                Visit(440, 465, TownActivity.Work, 15, 9, TownFacing.West, "묘석에 날짜는 남지만, 사람 목소리는 남지 않더군.", new TownPoint(15, 11.05f)),
                Visit(840, 865, TownActivity.Errand, 11, 6.5f, TownFacing.South, "이름을 모르더라도 잔을 놓아도 돼.", new TownPoint(15, 6.5f)),
                Visit(1070, 1095, TownActivity.Evening, 13, 6.5f, TownFacing.North, "저녁 종소리가 멎을 때까지 여기 있을 거야."),
                Visit(1260, 1285, TownActivity.Home, 9.5f, 11.05f, TownFacing.East, "남은 촛불은 창가에 둬. 늦게 찾는 사람이 있거든.", new TownPoint(9.5f, 6.5f)))
        };

        public static IReadOnlyList<TownResidentSchedule> All { get; } = Array.AsReadOnly(Plans);
    }
}
