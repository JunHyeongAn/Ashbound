using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>AB-006 타일맵 도입 전까지 사용하는 이동 검증 공간. 모든 자식은 씬과 함께 제거된다.</summary>
    public sealed class MovementYard : MonoBehaviour
    {
        [SerializeField, Tooltip("직접 그린 480×270 훈련장 원화")]
        private Texture2D _yard;
        [SerializeField, Tooltip("24×32 픽셀 9칸 여행자 시트")]
        private Texture2D _traveler;
        [SerializeField, Range(1f, 12f), Tooltip("Play 진입 시 적용할 초당 이동 거리. 한 칸은 16픽셀")]
        private float _speed = 4f;
        private Sprite _ground;

        private Camera _camera;
        private float _baseSize;

        // AB-005의 픽셀 카메라가 들어오기 전에도 좁은 Game 뷰에서 돌담이 잘리지 않게 한다.
        private void LateUpdate()
        {
            if (_camera != null && _camera.aspect > 0f)
                _camera.orthographicSize = _baseSize * Mathf.Max(1f, (16f / 9f) / _camera.aspect);
        }

        private void Start()
        {
            if (!_yard || !_traveler || _yard.width != 480 || _yard.height != 270 ||
                _traveler.width != 72 || _traveler.height != 96)
            {
                Debug.LogError("[AB-004] MovementYard 원화 연결과 해상도를 확인하세요.", this);
                return;
            }

            _camera = Camera.main;
            if (_camera != null)
            {
                // 매 프레임 보정된 값에 다시 곱하지 않도록 씬의 기준 배율을 보관한다.
                _baseSize = _camera.orthographicSize;
                _camera.backgroundColor = new Color32(33, 32, 43, 255);
            }
            _ground = Sprite.Create(_yard, new Rect(0, 0, _yard.width, _yard.height), Vector2.one * .5f,
                16, 0, SpriteMeshType.FullRect);
            Child("Yard").AddComponent<SpriteRenderer>().sprite = _ground;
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
            feet.radius = .32f;
            player.AddComponent<PlayerMotor>().Initialize(_speed);
            player.AddComponent<TravelerView>().Initialize(_traveler, body);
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
            box.size = new Vector2(width, height) / 16f;
            box.offset = new Vector2(x + width * .5f - 160, 90 - y - height * .5f) / 16f;
        }

        private void OnDestroy()
        {
            if (_ground != null) Destroy(_ground);
        }
    }
}
