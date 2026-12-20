using System.Collections.Generic;
using Ashbound.Domain;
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
        private readonly Queue<Vector2>[] _paths = { new Queue<Vector2>(), new Queue<Vector2>(), new Queue<Vector2>() };
        private SpriteRenderer _barrier, _cargo, _notice, _bag, _seal;
        private SessionHost _host;
        private VillageSigns _signs;
        private VillageDialogue _dialogue;
        private BoxCollider2D[] _walls;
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

            _walls = GetComponentsInChildren<BoxCollider2D>();
            for (int i = 0; i < _sprites.Length; i++)
                _sprites[i] = Sprite.Create(_residents,new Rect(16*i,0,16,24),new Vector2(.5f,0),16,0,SpriteMeshType.FullRect);
            for (int i = 0; i < 3; i++)
            {
                _actors[i] = Instantiate(_templates[i], transform, false);
                _actors[i].name = _templates[i].name;
                _people[i] = _actors[i].Bind(_sprites);
            }
            for (int i = 0; i < 4; i++)
                _loaves[i] = Make(_sprites[3], "빵", At(0) + new Vector2(-1.05f + .69f*i, .89f), 2, .68f);
            _barrier = Make(_sprites[4], "통행 금지", At(3) + new Vector2(.66f,.5f), 2);
            _cargo = Make(_sprites[5], "선적 물자", At(2) + Vector2.right, 2);
            _notice = Make(_sprites[6], "배급 공고", At(3) + new Vector2(-1,.6f), 2);
            _bag = Make(_sprites[7], "제빵사의 짐", At(2) + new Vector2(-1,.22f), 2);
            _seal = Make(_sprites[8], "창고 봉인", At(1) + Vector2.up*.95f, 2, .65f);
            Refresh();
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

        // 지역을 배치할 때 만든 정적 벽의 로컬 사각형을 사용한다. 부모 배율과 무관하다.
        private bool Walkable(Vector2 p)
        {
            if (Mathf.Abs(p.x) > 7.5f || Mathf.Abs(p.y) > 3.75f) return false;
            foreach (var wall in _walls)
            {
                Vector2 center = (Vector2)transform.InverseTransformPoint(wall.transform.position) + wall.offset;
                Vector2 d = p - center;
                if (Mathf.Abs(d.x) < wall.size.x*.5f + .25f && Mathf.Abs(d.y) < wall.size.y*.5f + .25f)
                    return false;
            }
            return true;
        }

        private Vector2 Target(int i, string location)
        {
            // 여관 건물이 들어오기 전까지 중앙 공터를 저녁 모임 장소로 쓴다.
            Vector2 anchor = location switch
            {
                "market" => At(0), "dock" => At(2), "gate" => At(3),
                "home" => At(4), _ => Vector2.zero
            };
            Vector2 offset = _actors[i].Offset(location);
            return Walkable(anchor + offset) ? anchor + offset : anchor;
        }

        // 일정 경계에서만 1/4칸 너비 우선 탐색을 실행한다. 경로를 매 프레임 다시 만들지 않는다.
        private void Route(int i, Vector2 goal, bool warp)
        {
            var path = _paths[i];
            path.Clear();
            var actor = _people[i].transform;
            if (warp) { actor.localPosition = goal; return; }
            var start = Vector2Int.RoundToInt((Vector2)actor.localPosition * 4);
            var queue = new Queue<Vector2Int>();
            var previous = new Dictionary<Vector2Int,Vector2Int> { [start] = start };
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                if (((Vector2)cell*.25f - goal).sqrMagnitude <= .0625f)
                {
                    var stack = new Stack<Vector2>();
                    for (var at = cell; at != start; at = previous[at]) stack.Push((Vector2)at*.25f);
                    while (stack.Count != 0) path.Enqueue(stack.Pop());
                    path.Enqueue(goal);
                    return;
                }
                foreach (var step in Steps)
                {
                    var next = cell + step;
                    if (previous.ContainsKey(next) || !Walkable((Vector2)next*.25f)) continue;
                    previous[next] = cell;
                    queue.Enqueue(next);
                }
            }
            actor.localPosition = goal;
        }

        private void LateUpdate() => Refresh();

        private void Refresh()
        {
            var w = _host.Session.World;
            int now = w.Clock.AbsoluteMinute;
            bool warp = _previous != w || now - _minute > 30;
            if (warp || now != _minute)
            {
                for (int i = 0; i < 3; i++)
                {
                    string location = w.Location(i == 0 ? w.Baker : i == 1 ? w.Guard : w.Boatman);
                    if (warp || location != _destinations[i]) Route(i,Target(i,location),warp);
                    _destinations[i] = location;
                }
                _previous = w;
                _minute = now;
            }
            for (int i = 0; i < 3; i++)
            {
                var actor = _people[i].transform;
                actor.localScale = Vector3.one * (_rules.ResidentScale * _actors[i].Size);
                if (_dialogue.Locked || _paths[i].Count == 0) continue;
                Vector2 next = _paths[i].Peek();
                Vector2 current = actor.localPosition;
                var moved = Vector2.MoveTowards(current, next, Time.deltaTime * _rules.WalkSpeed * _actors[i].Speed);
                if (moved.x != current.x) _people[i].flipX = moved.x < current.x;
                actor.localPosition = moved;
                if (moved == next) _paths[i].Dequeue();
            }
            for (int i = 0; i < _loaves.Length; i++) _loaves[i].enabled = i < w.Stock;
            _notice.enabled = w.Route == GrainRoute.Open;
            _barrier.enabled = w.GateBlocked;
            _cargo.enabled = w.Shipment;
            _bag.enabled = w.Applied && w.Route == GrainRoute.Missed;
            _seal.enabled = w.Route != GrainRoute.Share;
        }

        private void OnDestroy()
        {
            foreach (var sprite in _sprites) if (sprite) Destroy(sprite);
        }
    }
}
