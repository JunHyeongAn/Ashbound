using System.Collections.Generic;
using Ashbound.Application;
using Ashbound.Domain;
using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>마을·숲과 CH01 지역 화면을 관리한다. 지역마다 보행 경계와 카메라 동작을 적용한다.</summary>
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
        private readonly Dictionary<string, GameObject> _areas = new Dictionary<string, GameObject>();
        private readonly Dictionary<int, Texture2D> _grayboxTextures = new Dictionary<int, Texture2D>();
        private GameObject _woods;
        internal IEnumerable<string> TravelEntrances => _entrances.Keys;
        private string _visible = GameSession.StartRegionId;
        private Rigidbody2D _player;
        private SessionHost _host;
        private MovementYard _yard;
        internal VillageSetDressing TownScenery { get; private set; }
        internal TownVillagers Villagers { get; private set; }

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
            _yard = GetComponent<MovementYard>();
            _player = GetComponentInChildren<PlayerMotor>().GetComponent<Rigidbody2D>();
            foreach (Transform child in transform)
            {
                if (child == _player.transform || !child.gameObject.activeSelf) continue;
                if (_yard.OwnsBoundary(child.gameObject)) continue;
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
            BuildGrayboxes();
            Transform districts = Child("나루 마을 바깥 구역", transform, Vector2.zero);
            TownScenery = VillageSetDressing.Mount(districts, _host, _player.transform, _forestposts);
            Villagers = TownVillagers.Mount(districts, _host);
            _village.Add(districts.gameObject);
        }

        private void BuildGrayboxes()
        {
            foreach (var area in RegionGraybox.Areas)
            {
                var root = Child(area.Title + " (임시)", transform, Vector2.zero);
                _areas.Add(area.Id, root.gameObject);
                PaintBlock(root, "지면", 0, 0, 20, 11.25f, area.Ground, -3);
                foreach (var patch in area.Patches)
                {
                    PaintBlock(root, patch.Title, patch.X, patch.Y, patch.Width, patch.Height,
                        patch.Rgb, patch.Solid ? 0 : -2);
                    if (!patch.Solid) continue;
                    // 충돌체와 시각의 좌표는 공유하되 스프라이트 배율은 물리에 전파하지 않는다.
                    var collider = Child(patch.Title + " 충돌체", root, new Vector2(patch.X, patch.Y))
                        .gameObject.AddComponent<BoxCollider2D>();
                    collider.size = new Vector2(patch.Width, patch.Height);
                }
                foreach (var exit in area.Exits)
                {
                    if (exit.Reserved)
                    {
                        // 폐수로는 AB-070이 발견 조건과 상호작용을 연결할 때 열 수 있다.
                        Child(exit.Title, root, new Vector2(exit.X, exit.Y));
                        continue;
                    }
                    AddEntrance(exit.Id, exit.Title, root, _host.EntrancePosition(exit.Id, exit.X, exit.Y));
                }
                root.gameObject.SetActive(false);
            }

            var dock = RegionGraybox.DockExit;
            var villageExit = AddEntrance(dock.Id, dock.Title, transform, _host.EntrancePosition(dock.Id, dock.X, dock.Y));
            _village.Add(villageExit.gameObject);
        }

        private void PaintBlock(Transform parent, string title, float x, float y,
            float width, float height, int rgb, int order)
        {
            if (!_grayboxTextures.TryGetValue(rgb, out var texture))
            {
                texture = new Texture2D(1, 1) { filterMode = FilterMode.Point };
                texture.SetPixel(0, 0, new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
                texture.Apply();
                _grayboxTextures.Add(rgb, texture);
            }
            var tile = Child(title, parent, new Vector2(x, y));
            Draw(tile.gameObject, texture, new Rect(0, 0, 1, 1), Vector2.one * .5f, order);
            tile.localScale = new Vector3(width * 16, height * 16, 1);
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
            region == GameSession.LegacyForestId || _areas.ContainsKey(region));

        private void Display(string region)
        {
            if (!Supports(region)) throw new System.InvalidOperationException("이 지역의 화면이 연결되지 않았습니다.");
            if (_visible == region) return;
            bool village = region == GameSession.StartRegionId;
            foreach (var obj in _village) if (obj) obj.SetActive(village);
            _woods.SetActive(region == GameSession.LegacyForestId);
            foreach (var area in _areas) area.Value.SetActive(area.Key == region);
            _yard.SetVillageMode(village);
            _visible = region;
            Physics2D.SyncTransforms();
        }

        private bool IsOpen(Vector2 position)
        {
            var feet = _player.GetComponent<CircleCollider2D>();
            float radius = feet.bounds.extents.x * .98f;
            Vector2 local = transform.InverseTransformPoint(position);
            // 외곽 벽 바깥은 겹치는 충돌체가 없어도 정상 위치가 아니다.
            if (_visible == GameSession.StartRegionId)
            {
                if (!VillageDistricts.CanStand(local.x, local.y, radius / transform.lossyScale.x)) return false;
            }
            else if (local.x < RegionGraybox.MinX || local.x > RegionGraybox.MaxX ||
                local.y < RegionGraybox.MinY || local.y > RegionGraybox.MaxY) return false;
            foreach (var hit in Physics2D.OverlapCircleAll(position, radius))
                if (!hit.isTrigger && hit.attachedRigidbody != _player) return false;
            return true;
        }

        private void Place(Vector2 position)
        {
            _player.linearVelocity = Vector2.zero;
            _player.position = position;
            Physics2D.SyncTransforms();
            _yard.SnapCamera();
        }

        // 도착 화면의 충돌체로 발 위치를 먼저 검사한다. 카메라는 성공 시에만 갱신한다.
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
                // 임시 여울 다리는 열려 있다. 수위·화물 조건과 지도 단서는 후속 작업이 담당한다.
                var access = new RegionTravelAccess(fordPassable: _host.FordOpen);
                if (!_host.Session.Travel(id, access, arrival =>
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
            foreach (var texture in _grayboxTextures.Values) if (texture) Destroy(texture);
        }
    }
}
