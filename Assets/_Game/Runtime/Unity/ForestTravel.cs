using System.Collections.Generic;
using Ashbound.Application;
using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>마을·숲·갈림길 화면을 준비한다. 고정 카메라, 플레이어와 외곽 벽은 공유한다.</summary>
    [DefaultExecutionOrder(450)]
    public sealed class ForestTravel : MonoBehaviour
    {
        [SerializeField] private ForestSettings _settings;
        [SerializeField] private Texture2D _forest;
        [SerializeField] private Texture2D _forestposts;
        private readonly List<GameObject> _village = new List<GameObject>();
        private readonly Transform[] _posts = new Transform[3];
        private readonly List<Sprite> _sprites = new List<Sprite>();
        internal const string Crossroads = "crossroads";
        internal const string ToCrossroads = "dock_crossroads_a";
        internal const string ToVillage = "dock_crossroads_b";
        private readonly Dictionary<string, Transform> _entrances = new Dictionary<string, Transform>();
        private GameObject _woods, _crossroads;
        private Texture2D _crossroadsGround;
        private string _visible = GameSession.StartRegionId;
        private Rigidbody2D _player;
        private SessionHost _host;

        internal bool Outside => _woods && _woods.activeSelf;
        internal Transform Post(int index) => _posts[index];
        internal int Minutes => _settings.Minutes;

        private void Start()
        {
            if (!_settings || !_settings.Valid || !_forest || !_forestposts)
            {
                Debug.LogError("[AB-030] 숲 배치와 원화를 확인하세요.", this);
                enabled = false;
                return;
            }
            _host = GetComponent<SessionHost>();
            _player = GetComponentInChildren<PlayerMotor>().GetComponent<Rigidbody2D>();
            foreach (Transform child in transform)
            {
                if (child == _player.transform || !child.gameObject.activeSelf) continue;
                if (child.name == "North" || child.name == "South" || child.name == "West" || child.name == "East") continue;
                if (child.GetComponent<SpriteRenderer>() || child.GetComponent<BoxCollider2D>() ||
                    child.GetComponentInChildren<SpriteRenderer>()) _village.Add(child.gameObject);
            }
            _woods = new GameObject("숲길");
            _woods.transform.SetParent(transform, false);
            Draw(_woods, _forest, new Rect(0, 0, _forest.width, _forest.height), Vector2.one * .5f, -2);
            var labels = new[] { "숲지기", "약초꾼", "마을로 돌아가기" };
            for (int i = 0; i < 3; i++)
            {
                var post = new GameObject(labels[i]);
                _posts[i] = post.transform;
                post.transform.SetParent(_woods.transform, false);
                post.transform.localPosition = _settings.Point(i);
                post.transform.localScale = Vector3.one * _settings.Size;
                Draw(post, _forestposts, new Rect(i * 16, 0, 16, 24), new Vector2(.5f, 0), 2);
            }
            _woods.SetActive(false);
            BuildCrossroads();
        }

        private void BuildCrossroads()
        {
            // AB-048에서는 왕복 연결을 먼저 검증한다. 주요 지역 배치와 원화는 AB-049 이후 범위다.
            _crossroads = Child("갈림길 (임시)", transform, Vector2.zero).gameObject;
            var ground = Child("흙길 바닥", _crossroads.transform, Vector2.zero);
            _crossroadsGround = new Texture2D(1, 1) { filterMode = FilterMode.Point };
            _crossroadsGround.SetPixel(0, 0, new Color32(103, 88, 70, 255));
            _crossroadsGround.Apply();
            Draw(ground.gameObject, _crossroadsGround, new Rect(0, 0, 1, 1), Vector2.one * .5f, -2);
            // 1px 스프라이트(16 PPU)를 공용 화면과 같은 크기로 펼친다.
            ground.localScale = new Vector3(320, 180, 1);
            AddEntrance(ToVillage, "나루 마을로 돌아가기", _crossroads.transform, new Vector2(0, -3.5f));
            _crossroads.SetActive(false);

            Transform villageExit = AddEntrance(ToCrossroads, "갈림길로 나가기", transform, new Vector2(0, -3.5f));
            _village.Add(villageExit.gameObject);
        }

        private static Transform Child(string title, Transform parent, Vector2 local)
        {
            var child = new GameObject(title).transform;
            child.SetParent(parent, false);
            child.localPosition = local;
            return child;
        }

        private Transform AddEntrance(string id, string title, Transform parent, Vector2 position)
        {
            var marker = Child(title, parent, position);
            Draw(marker.gameObject, _forestposts, new Rect(32, 0, 16, 24), new Vector2(.5f, 0), 3);
            _entrances.Add(id, marker);
            return marker;
        }

        internal Transform Entrance(string id) => id != null && _entrances.TryGetValue(id, out var marker)
            ? marker : null;

        private void Draw(GameObject target, Texture2D texture, Rect rect, Vector2 pivot, int order)
        {
            var sprite = Sprite.Create(texture, rect, pivot, 16, 0, SpriteMeshType.FullRect);
            _sprites.Add(sprite);
            var view = target.AddComponent<SpriteRenderer>();
            view.sprite = sprite;
            view.sortingOrder = order;
        }

        private bool Supports(string region) => _woods && (region == GameSession.StartRegionId ||
            region == GameSession.LegacyForestId || (region == Crossroads && _crossroads));

        private void Display(string region)
        {
            if (!Supports(region)) throw new System.InvalidOperationException("이 지역의 화면이 연결되지 않았습니다.");
            if (_visible == region) return;
            bool village = region == GameSession.StartRegionId;
            foreach (var obj in _village) if (obj) obj.SetActive(village);
            _woods.SetActive(region == GameSession.LegacyForestId);
            _crossroads.SetActive(region == Crossroads);
            _visible = region;
            Physics2D.SyncTransforms();
        }

        private bool IsOpen(Vector2 position)
        {
            var feet = _player.GetComponent<CircleCollider2D>();
            float radius = feet.bounds.extents.x * .98f;
            Vector2 local = transform.InverseTransformPoint(position);
            // 외곽 벽 바깥은 겹치는 충돌체가 없어도 정상 위치가 아니다.
            if (Mathf.Abs(local.x) > 8f || local.y < -4.25f || local.y > 3.9375f) return false;
            foreach (var hit in Physics2D.OverlapCircleAll(position, radius))
                if (!hit.isTrigger && hit.attachedRigidbody != _player) return false;
            return true;
        }

        private void Place(Vector2 position)
        {
            _player.linearVelocity = Vector2.zero;
            _player.position = position;
            Physics2D.SyncTransforms();
        }

        // 양쪽 화면은 같은 원점과 카메라를 사용한다. 도착 화면의 충돌체로 발 위치를 먼저 검사한다.
        // 거절하면 오브젝트 표시만 원복하고, 플레이어와 시계에는 손대지 않는다.
        private bool CheckArrival(string region, Transform marker, out Vector2 position)
        {
            position = default;
            if (!marker || !Supports(region)) return false;
            string previous = _visible;
            Display(region);
            position = marker.position;
            if (IsOpen(position)) return true;
            Display(previous);
            return false;
        }

        internal bool MoveTo(bool forest)
        {
            if (!_woods || (forest ? _host.Session.CurrentRegionId != GameSession.StartRegionId ||
                _host.Session.World.GateBlocked : !_host.Session.InForest)) return false;
            string previous = _visible;
            var marker = forest ? _posts[2] : GetComponent<VillageSigns>().Post(3);
            if (!CheckArrival(forest ? GameSession.LegacyForestId : GameSession.StartRegionId, marker, out var position))
                return false;
            try
            {
                if (!_host.Session.Travel(forest, Minutes)) return false;
                Place(position);
                return true;
            }
            finally { if (_visible != _host.Session.CurrentRegionId) Display(previous); }
        }

        /// <summary>현재 지역의 실물 출입구와 도착 좌표를 확인해 같은 세션에서 이동한다.</summary>
        internal bool MoveThrough(string id)
        {
            var source = Entrance(id);
            if (!source || !source.gameObject.activeInHierarchy) return false;
            string previous = _visible;
            Vector2 position = default;
            try
            {
                if (!_host.Session.Travel(id, default, arrival =>
                    CheckArrival(arrival.RegionId, Entrance(arrival.EntranceId), out position)))
                    return false;
                Place(position);
                return true;
            }
            finally
            {
                // 정상 승인 시 세션과 대상 화면은 같아야 한다. 예외 시 이전 표시를 돌려놓는다.
                if (_visible != _host.Session.CurrentRegionId) Display(previous);
            }
        }

        /// <summary>검증된 저장 위치로 이동한다. 막힌 좌표는 입구 또는 안전한 중심을 사용한다.</summary>
        internal bool RestorePosition(GameSession candidate, Vector2 local)
        {
            if (!Supports(candidate.CurrentRegionId))
                throw new System.NotSupportedException("이 지역의 화면 연결은 아직 지원되지 않습니다.");
            string previous = _visible;
            bool success = false;
            try
            {
                Display(candidate.CurrentRegionId);
                Vector2 position = transform.TransformPoint(local);
                bool blocked = !IsOpen(position);
                if (blocked)
                {
                    var entrance = Entrance(candidate.LastEntranceId);
                    position = entrance && IsOpen(entrance.position) ? (Vector2)entrance.position : (Vector2)transform.position;
                    if (!IsOpen(position)) throw new System.InvalidOperationException("안전한 복원 위치가 없습니다.");
                }
                Place(position);
                success = true;
                return blocked;
            }
            finally { if (!success) Display(previous); }
        }

        private void OnDestroy()
        {
            foreach (var sprite in _sprites) if (sprite) Destroy(sprite);
            if (_crossroadsGround) Destroy(_crossroadsGround);
        }
    }
}
