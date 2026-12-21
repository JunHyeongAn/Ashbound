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
        private readonly SpriteRenderer[] _loaves = new SpriteRenderer[4];
        private readonly string[] _destinations = new string[3];
        private readonly int[] _routines = new int[3];
        private readonly Sprite[,] _portraits = new Sprite[3, 6];
        private readonly List<Sprite> _walkingSprites = new List<Sprite>();
        private readonly int[] _facing = new int[3];
        private readonly float[] _strides = new float[3];
        private double _motionStamp = -1;
        private readonly Queue<Vector2>[] _paths = { new Queue<Vector2>(), new Queue<Vector2>(), new Queue<Vector2>() };
        private SpriteRenderer _barrier, _cargo, _notice, _bag, _seal;
        private SessionHost _host;
        private VillageSigns _signs;
        private VillageDialogue _dialogue;
        private List<Bounds> _walls;
        private WorldState _previous;
        private int _minute = -1;
        private static readonly Vector2Int[] Steps = {
            Vector2Int.up, Vector2Int.left, Vector2Int.right, Vector2Int.down
        };

        private void Start()
        {
            _host = GetComponent<SessionHost>();
            _signs = GetComponent<VillageSigns>();
            _dialogue = GetComponent<VillageDialogue>();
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
            // 다른 마을 구성 요소의 Start가 끝난 뒤 새 지형의 충돌체를 수집한다.
        }

        private Vector2 At(int i) => _signs.Post(i).localPosition;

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

        private bool Walkable(Vector2 p)
        {
            if (!VillageDistricts.CanStand(p.x, p.y, .32f) ||
                !VillageDistricts.PassesNorthWall(p.x, p.y, .32f)) return false;
            foreach (var wall in _walls)
            {
                Vector2 d = p - (Vector2)wall.center;
                if (Mathf.Abs(d.x) < wall.extents.x + .25f &&
                    Mathf.Abs(d.y) < wall.extents.y + .25f) return false;
            }
            return true;
        }

        private Vector2 Target(int i, string location, int routine)
        {
            // 여관 건물이 들어오기 전까지 중앙 공터를 저녁 모임 장소로 쓴다.
            Vector2 anchor = location switch
            {
                "market" => At(0), "dock" => At(2), "gate" => At(3),
                "home" => At(4), _ => Vector2.zero
            };
            Vector2 offset = _actors[i].Offset(location);
            Vector2 home = Walkable(anchor + offset) ? anchor + offset : anchor;
            var move = VillageDistricts.WorkOffset(location, routine);
            Vector2 destination = home + new Vector2(move.x, move.y);
            return Walkable(destination) ? destination : home;
        }

        // 일정·근무 지점이 바뀔 때만 길을 찾는다. 도달하지 못하면 순간이동하지 않고 원래 위치를 유지한다.
        private void Route(int i, Vector2 goal, bool warp)
        {
            var path = _paths[i];
            path.Clear();
            var actor = _people[i].transform;
            if (warp) { actor.localPosition = goal; return; }
            var start = Vector2Int.RoundToInt((Vector2)actor.localPosition * 2);
            var queue = new Queue<Vector2Int>();
            var previous = new Dictionary<Vector2Int,Vector2Int> { [start] = start };
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                if (((Vector2)cell*.5f - goal).sqrMagnitude <= .16f &&
                    Walkable(((Vector2)cell * .5f + goal) * .5f))
                {
                    var stack = new Stack<Vector2>();
                    for (var at = cell; at != start; at = previous[at]) stack.Push((Vector2)at*.5f);
                    while (stack.Count != 0) path.Enqueue(stack.Pop());
                    path.Enqueue(goal);
                    return;
                }
                foreach (var step in Steps)
                {
                    var next = cell + step;
                    if (previous.ContainsKey(next) || !Walkable((Vector2)next*.5f)) continue;
                    previous[next] = cell;
                    queue.Enqueue(next);
                }
            }
        }

        private void LateUpdate()
        {
            if (_host.Session.CurrentRegionId != GameSession.StartRegionId) return;
            if (_walls == null)
            {
                Physics2D.SyncTransforms();
                _walls = new List<Bounds>();
                foreach (var wall in GetComponentsInChildren<BoxCollider2D>())
                {
                    if (!wall.enabled || wall.isTrigger) continue;
                    Bounds world = wall.bounds;
                    var local = transform.InverseTransformPoint(world.center);
                    var walkSize = new Vector3(world.size.x / transform.lossyScale.x,
                        world.size.y / transform.lossyScale.y, 0);
                    _walls.Add(new Bounds(local, walkSize));
                }
            }
            Refresh();
        }

        private void Refresh()
        {
            var w = _host.Session.World;
            int now = w.Clock.AbsoluteMinute;
            double time = now + w.Clock.MinuteOfDay % 1;
            float elapsed = (float)System.Math.Max(0, time - _motionStamp);
            bool warp = _previous != w || now - _minute > 30;
            _motionStamp = time;
            if (warp || now != _minute)
            {
                for (int i = 0; i < 3; i++)
                {
                    string location = w.Location(i == 0 ? w.Baker : i == 1 ? w.Guard : w.Boatman);
                    bool changed = location != _destinations[i];
                    int routine = VillageDistricts.WorkLeg(now, i, location == "home");
                    bool nearAssignment = Vector2.Distance(_people[i].transform.localPosition, Target(i, location, 0)) < 4;
                    if (warp || changed || (nearAssignment && routine != _routines[i]))
                    {
                        int next = (warp || changed) ? 0 : routine;
                        Route(i, Target(i, location, next), warp);
                        _routines[i] = next;
                    }
                    _destinations[i] = location;
                }
                _previous = w;
                _minute = now;
            }
            for (int i = 0; i < 3; i++)
            {
                var actor = _people[i].transform;
                actor.localScale = Vector3.one * (_rules.ResidentScale * _actors[i].Size);
                float budget = _dialogue.Locked || warp ? 0 : elapsed * _rules.WalkSpeed * _actors[i].Speed;
                while (budget > 0 && _paths[i].Count > 0)
                {
                    Vector2 current = actor.localPosition;
                    Vector2 next = _paths[i].Peek();
                    Vector2 moved = Vector2.MoveTowards(current, next, budget);
                    Vector2 direction = moved - current;
                    float distance = direction.magnitude;
                    if (distance > 0)
                    {
                        _facing[i] = Mathf.Abs(direction.x) >= Mathf.Abs(direction.y) ? 1 : direction.y > 0 ? 2 : 0;
                        _people[i].flipX = _facing[i] == 1 && direction.x < 0;
                        _strides[i] += distance;
                    }
                    actor.localPosition = moved;
                    budget -= distance;
                    if (moved == next) _paths[i].Dequeue();
                    else break;
                }
                int step = _paths[i].Count != 0 && ((int)(_strides[i] * 4) & 1) != 0 ? 1 : 0;
                _people[i].sprite = _portraits[i, _facing[i] * 2 + step];
            }
            for (int i = 0; i < _loaves.Length; i++) _loaves[i].enabled = i < w.Stock;
            _notice.enabled = w.Route == GrainRoute.Open;
            _barrier.enabled = w.GateBlocked;
            _signs.SetGateBlocked(w.GateBlocked);
            _cargo.enabled = w.Shipment;
            _bag.enabled = w.Applied && w.Route == GrainRoute.Missed;
            _seal.enabled = w.Route != GrainRoute.Share;
        }

        private void OnDestroy()
        {
            foreach (var sprite in _sprites) if (sprite) Destroy(sprite);
            foreach (var sprite in _walkingSprites) if (sprite) Destroy(sprite);
        }
    }
}
