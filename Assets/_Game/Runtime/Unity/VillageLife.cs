using System.Collections.Generic;
using Ashbound.Domain;
using Ashbound.Application;
using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>일정과 사건 상태를 주민 위치와 마을 소품으로 표현한다. 논리 상태는 변경하지 않는다.</summary>
    [DefaultExecutionOrder(400)]
    public sealed class VillageLife : MonoBehaviour
    {
        [SerializeField, Tooltip("주민 세 명과 사건 소품 시트")] private Texture2D _residents;
        [SerializeField, Tooltip("주민 이동과 크기 설정")] private WorldSettings _rules;
        [SerializeField, Tooltip("제빵사, 경비, 뱃사공 순서")] private ResidentView[] _templates;
        private readonly ResidentView[] _actors = new ResidentView[3];
        private readonly Sprite[] _sprites = new Sprite[9];
        private readonly SpriteRenderer[] _people = new SpriteRenderer[3];
        private static readonly string[] ResidentIds = { "npc.baker", "npc.guard", "npc.boatman" };
        private static readonly string[] ResidentNames = { "린 · 제빵사", "로한 · 경비", "바렌 · 뱃사공" };
        private static readonly Vector2[] Homes =
        {
            new Vector2(-16.4f, 10.8f), new Vector2(-12.1f, -11.65f), new Vector2(15.85f, -12.35f)
        };
        private readonly Vector2[] _goals = new Vector2[3];
        private readonly SpriteRenderer[] _loaves = new SpriteRenderer[4];
        private readonly string[] _destinations = new string[3];
        private readonly int[] _routines = new int[3];
        private readonly Sprite[,] _portraits = new Sprite[3, 6];
        private readonly List<Sprite> _walkingSprites = new List<Sprite>();
        private readonly int[] _facing = new int[3];
        private readonly float[] _strides = new float[3];
        private readonly float[] _taskPause = { .35f, .65f, .95f };
        private VillagePedestrianMap _map;
        private Transform _player;
        private readonly Queue<Vector2>[] _paths = { new Queue<Vector2>(), new Queue<Vector2>(), new Queue<Vector2>() };
        private SpriteRenderer _barrier, _cargo, _notice, _bag, _seal, _waitingSack, _carriedSack, _deliveredSack;
        private SessionHost _host;
        private VillageSigns _signs;
        private VillageDialogue _dialogue;
        private WorldState _previous;
        private readonly Queue<Vector2> _openingPath = new Queue<Vector2>();
        private bool _openingApproach;
        private int _minute = -1;
        private void Start()
        {
            _host = GetComponent<SessionHost>();
            _signs = GetComponent<VillageSigns>();
            _dialogue = GetComponent<VillageDialogue>();
            var motor = GetComponentInChildren<PlayerMotor>();
            _player = motor ? motor.transform : null;
            if (_templates == null || _templates.Length != 3 || System.Array.Exists(_templates, t => !t)
                || !_rules || !_residents || _residents.width != 144 || _residents.height != 24 || !_signs.enabled)
            {
                Debug.LogError("[AB-014] 주민 프리팹·설정·표지·시트를 확인하세요.", this);
                enabled = false;
                return;
            }

            var atlas = Resources.Load<Texture2D>("VillageExpansion/FoundingResidents");
            for (int i = 0; i < _sprites.Length; i++)
                _sprites[i] = Sprite.Create(_residents,new Rect(16*i,0,16,24),new Vector2(.5f,0),16,0,SpriteMeshType.FullRect);
            for (int i = 0; i < 3; i++)
            {
                _actors[i] = Instantiate(_templates[i], transform, false);
                _actors[i].name = _templates[i].name;
                _people[i] = _actors[i].Bind(_sprites);
                for (int frame = 0; frame < 6; frame++)
                {
                    if (!atlas || atlas.width != 48 || atlas.height != 144) { _portraits[i, frame] = _people[i].sprite; continue; }
                    var picture = Sprite.Create(atlas, new Rect(i * 16, (5 - frame) * 24, 16, 24),
                        new Vector2(.5f, 0), 16, 0, SpriteMeshType.FullRect);
                    _walkingSprites.Add(picture);
                    _portraits[i, frame] = picture;
                }
                _people[i].sprite = _portraits[i, 0];
            }
            for (int i = 0; i < 4; i++)
                _loaves[i] = Make(_sprites[3], "빵", At(0) + new Vector2(-1.05f + .69f*i, .89f), 2, .68f);
            _barrier = Make(_sprites[4], "통행 금지", At(3) + new Vector2(.66f,.5f), 2);
            _cargo = Make(_sprites[5], "선적 물자", At(2) + Vector2.right, 2);
            _notice = Make(_sprites[6], "배급 공고", At(3) + new Vector2(-1,.6f), 2);
            _bag = Make(_sprites[7], "제빵사의 짐", At(2) + new Vector2(-1,.22f), 2);
            _seal = Make(_sprites[8], "창고 봉인", At(1) + Vector2.up*.95f, 2, .65f);
            _waitingSack = Make(_sprites[7], "허가된 밀가루 포대", At(1) + new Vector2(.55f,.12f), 3, .8f);
            _deliveredSack = Make(_sprites[7], "빵집에 도착한 밀가루", At(0) + new Vector2(.92f,.15f), 3, .8f);
            if (_player)
            {
                _carriedSack = Make(_sprites[7], "들고 있는 밀가루", Vector2.zero, 5, .65f);
                _carriedSack.transform.SetParent(_player, false);
                _carriedSack.transform.localPosition = new Vector3(.38f,.45f,0);
                _carriedSack.enabled = false;
            }
            _waitingSack.enabled = false;
            _deliveredSack.enabled = false;
            // 다른 마을 구성 요소의 Start가 끝난 뒤 새 지형의 충돌체를 수집한다.
        }

        private Vector2 At(int i) => _signs.Post(i).localPosition;

        internal static string ResidentId(int index) => ResidentIds[index];
        internal static bool IsResident(string id) => System.Array.IndexOf(ResidentIds, id) >= 0;
        internal static string ResidentName(string id)
        {
            int index = System.Array.IndexOf(ResidentIds, id);
            return index < 0 ? "" : ResidentNames[index];
        }

        /// <summary>실제 화면에 남아 있는 주민의 현재 발 위치다. 잠든 주민은 선택할 수 없다.</summary>
        internal Transform Actor(string id)
        {
            int index = System.Array.IndexOf(ResidentIds, id);
            if (index < 0 || !_people[index] || !_people[index].enabled) return null;
            return _people[index].transform;
        }

        /// <summary>연출에서 실제 제빵사가 여행자에게 갈 보행 경로를 찾는다. 벽 안으로 이동시키지 않는다.</summary>
        internal bool BeginOpeningApproach()
        {
            if (!_people[0] || !_player || !Actor("npc.baker")) return false;
            _map ??= new VillagePedestrianMap(transform);
            Vector2 from = _people[0].transform.localPosition;
            Vector2 player = transform.InverseTransformPoint(_player.position);
            var directions = new[] { (from - player).normalized, Vector2.left, Vector2.right, Vector2.down, Vector2.up,
                new Vector2(-1,-1).normalized, new Vector2(1,-1).normalized, new Vector2(-1,1).normalized, new Vector2(1,1).normalized };
            _openingPath.Clear();
            float best = float.PositiveInfinity;
            var candidate = new Queue<Vector2>();
            foreach (var direction in directions)
            {
                if (direction.sqrMagnitude < .1f) continue;
                Vector2 goal = player + direction * .95f;
                _map.Route(candidate, from, goal);
                if (candidate.Count == 0) continue;
                float length = 0;
                Vector2 prev = from;
                foreach (var point in candidate) { length += Vector2.Distance(prev, point); prev = point; }
                if (length >= best) continue;
                best = length;
                _openingPath.Clear();
                foreach (var point in candidate) _openingPath.Enqueue(point);
            }
            _openingApproach = _openingPath.Count != 0;
            return _openingApproach;
        }

        /// <summary>실제 주민 스프라이트와 기존 보행 경계를 이용해 프레임마다 접근한다.</summary>
        internal bool AdvanceOpeningApproach(float dt)
        {
            if (!_openingApproach || !_people[0] || !_player) return false;
            if (_openingPath.Count == 0) return true;
            var actor = _people[0].transform;
            Vector2 current = actor.localPosition;
            Vector2 goal = _openingPath.Peek();
            Vector2 player = transform.InverseTransformPoint(_player.position);
            Vector2 next = _map.Step(current, goal, Mathf.Max(0, dt) * 2.8f, player, 0);
            Vector2 direction = next - current;
            if (direction.sqrMagnitude > .0000001f)
            {
                _facing[0] = Mathf.Abs(direction.x) >= Mathf.Abs(direction.y) ? 1 : direction.y > 0 ? 2 : 0;
                _people[0].flipX = _facing[0] == 1 && direction.x < 0;
                _strides[0] += direction.magnitude;
                actor.localPosition = next;
                _people[0].sprite = _portraits[0, _facing[0] * 2 + ((int)(_strides[0] * 7) & 1)];
            }
            if ((goal - next).sqrMagnitude <= .0025f) _openingPath.Dequeue();
            return _openingPath.Count == 0;
        }

        /// <summary>연출이 끝나면 현재 발 위치에서 정상 일과로 복귀한다.</summary>
        internal void EndOpeningApproach()
        {
            if (!_openingApproach) return;
            _openingApproach = false;
            _openingPath.Clear();
            _destinations[0] = null;
        }

        private SpriteRenderer Make(Sprite sprite, string label, Vector2 location, int order, float scale = 1)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform,false);
            child.transform.localPosition = location;
            child.transform.localScale = Vector3.one * scale;
            var view = child.AddComponent<SpriteRenderer>();
            view.sprite = sprite;
            view.sortingOrder = order;
            return view;
        }

        private Vector2 Target(int i, string location, int routine)
        {
            // 저녁에는 여관 앞 모임 장소까지 기존 보행 경로로 이동한다.
            Vector2 anchor = location switch
            {
                "market" => At(0), "dock" => At(2), "gate" => At(3),
                "home" => Homes[i], "inn" => new Vector2(-17.4f, -11.9f), _ => Vector2.zero
            };
            Vector2 offset = _actors[i].Offset(location);
            Vector2 home = _map.Free(anchor + offset) ? anchor + offset : anchor;
            var move = VillageDistricts.WorkOffset(location, routine);
            // 빵집 주인은 장사 중 진열대·돈통·선반만 오간다.
            float counter = location == "market" ? .42f : 1;
            Vector2 destination = home + new Vector2(move.x, move.y) * counter;
            return _map.Free(destination) ? destination : home;
        }

        private void Route(int i, Vector2 goal, bool warp)
        {
            var actor = _people[i].transform;
            _goals[i] = goal;
            if (warp)
            {
                _paths[i].Clear();
                actor.localPosition = goal;
            }
            else _map.Route(_paths[i], actor.localPosition, goal);
        }

        private void LateUpdate()
        {
            if (_carriedSack) _carriedSack.enabled = _host.Session.World.GrainErrand == GrainErrandStage.Carrying;
            if (_host.Session.CurrentRegionId != GameSession.StartRegionId) return;
            if (_map == null) _map = new VillagePedestrianMap(transform);
            Refresh();
        }

        private void Refresh()
        {
            var w = _host.Session.World;
            int now = w.Clock.AbsoluteMinute;
            bool warp = _previous != w || now - _minute > 30;
            float dt = (_dialogue.Locked && !_dialogue.OpeningActive) || warp ? 0 : Time.deltaTime;
            Vector2 player = _player ? (Vector2)transform.InverseTransformPoint(_player.position) : Vector2.one * 200;
            for (int i = 0; i < 3; i++)
            {
                float actorDt = i == 0 && _openingApproach ? 0 : dt;
                var actor = _people[i].transform;
                actor.localScale = Vector3.one * (_rules.ResidentScale * _actors[i].Size);
                string location = w.Location(i == 0 ? w.Baker : i == 1 ? w.Guard : w.Boatman);
                if (warp || location != _destinations[i])
                {
                    _routines[i] = 0;
                    _taskPause[i] = .35f + .27f * i;
                    _destinations[i] = location;
                    Route(i, Target(i, location, 0), warp);
                }
                else if (location != "home" && _paths[i].Count == 0 && (_taskPause[i] -= actorDt) <= 0)
                {
                    _routines[i] = (_routines[i] + 1) & 3;
                    Route(i, Target(i, location, _routines[i]), false);
                    _taskPause[i] = _routines[i] == 0 ? 1.7f + .2f * i : .7f + .12f * i;
                }

                bool walking = false;
                if (actorDt > 0 && _paths[i].Count > 0)
                {
                    Vector2 current = actor.localPosition;
                    Vector2 goal = _paths[i].Peek();
                    Vector2 moved = _map.Step(current, goal, actorDt * _rules.WalkSpeed * _actors[i].Speed, player, i);
                    Vector2 direction = moved - current;
                    walking = direction.sqrMagnitude > .0000001f;
                    if (walking)
                    {
                        _facing[i] = Mathf.Abs(direction.x) >= Mathf.Abs(direction.y) ? 1 : direction.y > 0 ? 2 : 0;
                        _people[i].flipX = _facing[i] == 1 && direction.x < 0;
                        _strides[i] += direction.magnitude;
                        actor.localPosition = moved;
                    }
                    if ((goal - moved).sqrMagnitude <= .0025f) _paths[i].Dequeue();
                }
                int step = walking && ((int)(_strides[i] * 7) & 1) != 0 ? 1 : 0;
                _people[i].sprite = _portraits[i, _facing[i] * 2 + step];
                _people[i].enabled = location != "home" || (_goals[i] - (Vector2)actor.localPosition).sqrMagnitude > .01f;
            }
            _previous = w;
            _minute = now;
            for (int i = 0; i < _loaves.Length; i++) _loaves[i].enabled = i < w.Stock;
            _notice.enabled = w.Route == GrainRoute.Open;
            _barrier.enabled = w.GateBlocked;
            _signs.SetGateBlocked(w.GateBlocked);
            _cargo.enabled = w.Shipment;
            _bag.enabled = w.Applied && w.Route == GrainRoute.Missed;
            _seal.enabled = w.Route != GrainRoute.Share || w.GrainErrand >= GrainErrandStage.Permit;
            _waitingSack.enabled = w.Route == GrainRoute.Open || w.GrainErrand == GrainErrandStage.Permit;
            _deliveredSack.enabled = w.GrainErrand == GrainErrandStage.Delivered && !w.Applied;
            if (_carriedSack) _carriedSack.enabled = w.GrainErrand == GrainErrandStage.Carrying;
        }

        private void OnDestroy()
        {
            foreach (var sprite in _sprites) if (sprite) Destroy(sprite);
            foreach (var sprite in _walkingSprites) if (sprite) Destroy(sprite);
        }
    }
}
