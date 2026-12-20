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
        // Play 중 설정 창에서 바꾼 시야를 다음 렌더 프레임에 적용한다.
        private void LateUpdate()
        {
            if (_cameraSettings && _camera != null && _camera.aspect > 0f)
                _camera.orthographicSize = _cameraSettings.SizeFor(_camera.aspect);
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
            _ground = Sprite.Create(_yard, new Rect(0, 0, _yard.width, _yard.height), Vector2.one * .5f,
                16, 0, SpriteMeshType.FullRect);
            var floor = Child("Yard").AddComponent<SpriteRenderer>();
            floor.sprite = _ground;
            floor.sortingOrder = -2;
            _crate = Sprite.Create(_crateTexture, new Rect(0, 0, 16, 16), new Vector2(.5f, 0),
                16, 0, SpriteMeshType.FullRect);
            // 중앙 320×180 영역의 좌상단 픽셀 좌표. 위쪽 돌담에는 캐릭터 머리가 잘리지 않을 여백을 둔다.
            Block("North", 0, 0, 320, 27);
            Block("South", 0, 158, 320, 22);
            Block("West", 0, 0, 32, 180);
            Block("East", 288, 0, 32, 180);
            Block("East crates", 192, 82, 32, 16);
            Block("West crates", 80, 46, 32, 16);
            Block("West crate", 80, 62, 16, 16);

            var player = Child("Player");
            var body = player.AddComponent<Rigidbody2D>();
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

        private void Block(string label, int x, int y, int width, int height)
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
        }

        private void OnDestroy()
        {
            if (_ground != null) Destroy(_ground);
            if (_crate != null) Destroy(_crate);
        }
    }
}
