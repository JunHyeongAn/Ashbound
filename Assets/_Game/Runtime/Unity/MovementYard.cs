using Ashbound.Domain;
using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>AB-006 타일맵 도입 전까지 사용하는 이동 검증 공간. 모든 자식은 씬과 함께 제거된다.</summary>
    public sealed class MovementYard : MonoBehaviour
    {
        [SerializeField, Tooltip("직접 그린 1344×768 훈련장 원화")]
        private Texture2D _yard;
        [SerializeField, Tooltip("24×32 픽셀 9칸 여행자 시트")]
        private Texture2D _traveler;
        [SerializeField, Tooltip("시야와 화면 비율 보정")]
        private CameraSettings _cameraSettings;
        [SerializeField, Tooltip("플레이어 이동 속도")]
        private MovementSettings _movementSettings;

        /// <summary>현재 씬에 연결된 설정으로 계산한 16:9 기준 크기다.</summary>
        public float ReferenceSize => _cameraSettings.SizeFor(16f / 9f);

        [SerializeField, Tooltip("캐릭터·소품·지형·충돌체가 공유하는 크기")]
        private WorldScaleSettings _worldScale;

        // 물리 오브젝트를 생성하기 전에 한 번만 적용한다. Play 도중 배율을
        // 바꿔도 이동 중인 Rigidbody2D가 벽 안으로 순간이동하지 않는다.
        private void Awake()
        {
            if (!_worldScale)
            {
                Debug.LogError("[AB-005] WorldScaleSettings 연결을 확인하세요.", this);
                return;
            }
            float scale = _worldScale.UnitsPerTile;
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        [SerializeField, Tooltip("바닥과 독립된 16×16 나무 상자")]
        private Texture2D _crateTexture;
        private Sprite _crate;
        /// <summary>현재 씬에서 생성한 여행자의 상대 크기다.</summary>
        public float PlayerScale { get; private set; }
        private Sprite _ground;

        private Camera _camera;
        private Rigidbody2D _walker;
        private bool _wide = true;
        private readonly GameObject[] _smallWalls = new GameObject[4];
        private readonly GameObject[] _townWalls = new GameObject[6];

        internal void SetVillageMode(bool village)
        {
            _wide = village;
            foreach (var wall in _smallWalls) if (wall) wall.SetActive(!village);
            foreach (var wall in _townWalls) if (wall) wall.SetActive(village);
        }

        // 성공한 지역 이동/복원에서 카메라를 즉시 대상에 맞춰 이전 구역이 한 프레임 비치지 않게 한다.
        internal void SnapCamera() => FollowCamera(true);

        private void FollowCamera(bool snap)
        {
            if (!_camera || !_walker || _camera.aspect <= 0) return;
            var current = _camera.transform.position;
            var target = (Vector2)transform.position;
            if (_wide)
            {
                Vector2 local = transform.InverseTransformPoint(_walker.position);
                float halfY = _camera.orthographicSize / transform.lossyScale.y;
                float halfX = _camera.orthographicSize * _camera.aspect / transform.lossyScale.x;
                target = transform.TransformPoint(new Vector2(
                    VillageDistricts.ViewCenter(local.x, VillageDistricts.HalfWidth, halfX),
                    VillageDistricts.ViewCenter(local.y, VillageDistricts.HalfHeight, halfY)));
            }
            float blend = snap || !_wide ? 1 : 1 - Mathf.Exp(-12 * Time.unscaledDeltaTime);
            Vector2 center = Vector2.Lerp(current, target, blend);
            _camera.transform.position = new Vector3(center.x, center.y, current.z);
        }

        // Play 중 설정 창에서 바꾼 시야를 다음 렌더 프레임에 적용한다.
        private void LateUpdate()
        {
            if (_cameraSettings && _camera != null && _camera.aspect > 0f)
                _camera.orthographicSize = _cameraSettings.SizeFor(_camera.aspect);
            FollowCamera(false);
        }

        private void Start()
        {
            if (!_crateTexture || _crateTexture.width != 16 || _crateTexture.height != 16 || !_cameraSettings || !_movementSettings || !_yard || !_traveler || _yard.width != 1344 || _yard.height != 768 ||
                _traveler.width != 72 || _traveler.height != 96)
            {
                Debug.LogError("[AB-004] MovementYard 설정 및 원화 연결과 해상도를 확인하세요.", this);
                return;
            }

            _camera = Camera.main;
            if (_camera != null)
            {
                _camera.backgroundColor = new Color32(33, 32, 43, 255);
            }
            var districts = Resources.Load<Texture2D>("VillageExpansion/DistrictGround");
            var groundTexture = districts ? districts : _yard;
            _ground = Sprite.Create(groundTexture, new Rect(0, 0, groundTexture.width, groundTexture.height),
                Vector2.one * .5f, 16, 0, SpriteMeshType.FullRect);
            var floor = Child("Yard").AddComponent<SpriteRenderer>();
            floor.sprite = _ground;
            floor.sortingOrder = -2;
            _crate = Sprite.Create(_crateTexture, new Rect(0, 0, 16, 16), new Vector2(.5f, 0),
                16, 0, SpriteMeshType.FullRect);
            // 중앙 320×180 영역의 좌상단 픽셀 좌표. 위쪽 돌담에는 캐릭터 머리가 잘리지 않을 여백을 둔다.
            _smallWalls[0] = Block("North", 0, 0, 320, 27);
            _smallWalls[1] = Block("South", 0, 158, 320, 22);
            _smallWalls[2] = Block("West", 0, 0, 32, 180);
            _smallWalls[3] = Block("East", 288, 0, 32, 180);
            float x = VillageDistricts.HalfWidth, y = VillageDistricts.HalfHeight;
            _townWalls[0] = Wall("Town North", new Vector2(0, y + .5f), new Vector2(x * 2 + 2, 1));
            _townWalls[1] = Wall("Town South", new Vector2(0, -y - .5f), new Vector2(x * 2 + 2, 1));
            _townWalls[2] = Wall("Town West", new Vector2(-x - .5f, 0), new Vector2(1, y * 2 + 2));
            _townWalls[3] = Wall("Black River Bank", new Vector2(VillageDistricts.Bank + .5f, 0), new Vector2(1, y * 2 + 2));
            float gateLeft = VillageDistricts.GateX - VillageDistricts.GateHalfWidth;
            float gateRight = VillageDistricts.GateX + VillageDistricts.GateHalfWidth;
            float north = VillageDistricts.NorthWallY;
            _townWalls[4] = Wall("North Curtain West", new Vector2((-x + gateLeft) * .5f, north),
                new Vector2(gateLeft + x, .9f));
            _townWalls[5] = Wall("North Curtain East", new Vector2((gateRight + x) * .5f, north),
                new Vector2(x - gateRight, .9f));
            SetVillageMode(true);
            Block("East crates", 192, 82, 32, 16);
            Block("West crates", 80, 46, 32, 16);
            Block("West crate", 80, 62, 16, 16);

            var player = Child("Player");
            var body = player.AddComponent<Rigidbody2D>();
            _walker = body;
            var feet = player.AddComponent<CircleCollider2D>();
            // 루트 스케일은 그대로 두어 속도와 표지까지의 거리가 바뀌지 않게 한다.
            PlayerScale = _movementSettings.PlayerScale;
            feet.radius = .32f * PlayerScale;
            player.AddComponent<PlayerMotor>().Initialize(_movementSettings);
            player.AddComponent<TravelerView>().Initialize(_traveler, body, PlayerScale);
        }

        private GameObject Child(string label)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            return child;
        }

        private GameObject Wall(string label, Vector2 point, Vector2 size)
        {
            var wall = Child(label).AddComponent<BoxCollider2D>();
            wall.transform.localPosition = point;
            wall.size = size;
            return wall.gameObject;
        }

        internal bool OwnsBoundary(GameObject candidate)
        {
            foreach (var wall in _smallWalls) if (wall == candidate) return true;
            foreach (var wall in _townWalls) if (wall == candidate) return true;
            return false;
        }

        private GameObject Block(string label, int x, int y, int width, int height)
        {
            var box = Child(label).AddComponent<BoxCollider2D>();
            // 상자 묶음에 속한 개별 원화를 같은 충돌 영역 기준으로 배치한다.
            if (height == 16 && width % 16 == 0)
            {
                for (int left = x; left < x + width; left += 16)
                {
                    var view = Child("Crate").AddComponent<SpriteRenderer>();
                    view.transform.localPosition = new Vector3(left + 8 - 160, 90 - y - height) / 16f;
                    view.sprite = _crate;
                    view.sortingOrder = 1;
                }
            }
            box.size = new Vector2(width, height) / 16f;
            box.offset = new Vector2(x + width * .5f - 160, 90 - y - height * .5f) / 16f;
            return box.gameObject;
        }

        private void OnDestroy()
        {
            if (_ground != null) Destroy(_ground);
            if (_crate != null) Destroy(_crate);
        }
    }
}
