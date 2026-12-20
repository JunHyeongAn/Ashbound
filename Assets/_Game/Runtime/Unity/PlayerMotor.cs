using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashbound.Unity
{
    /// <summary>입력 프레임과 물리 프레임 사이에서 최신 이동 의도를 보관한다.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        private Rigidbody2D _body;
        private InputAction _move;
        private Vector2 _intent;
        internal Vector2 Intent => _intent;
        internal float PracticeSpeed { get; set; } = 1;
        internal Vector2 DodgeDirection { get; set; }
        private float _speed;
        private MovementSettings _settings;

        /// <summary>마을에서는 설정 파일을 참조해 도구의 변경을 즉시 반영한다.</summary>
        public void Initialize(MovementSettings settings)
        {
            Initialize(settings.Speed);
            _settings = settings;
        }

        /// <summary>호출자가 제공한 초당 월드 단위 속도와 프로젝트 공용 입력을 연결한다.</summary>
        public void Initialize(float speed)
        {
            _speed = Mathf.Max(0f, speed);
            _body = GetComponent<Rigidbody2D>();
            _body.gravityScale = 0;
            _body.freezeRotation = true;
            _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _move = InputSystem.actions.FindAction("Player/Move", true);
            _move.Enable();
        }

        /// <summary>아날로그 입력 크기를 보존하면서 대각선 최대 속도를 제한한다.</summary>
        public static Vector2 CalculateVelocity(Vector2 input, float speed) =>
            Vector2.ClampMagnitude(input, 1f) * Mathf.Max(0f, speed);

        private void Update()
        {
            // 공용 맵이 UI에서 비활성화되면 이전 방향으로 계속 걷지 않는다.
            _intent = _move != null && _move.enabled ? _move.ReadValue<Vector2>() : Vector2.zero;
        }

        private void FixedUpdate()
        {
            if (_body != null)
            {
                // 속도 설정은 칸/초, Rigidbody2D는 월드 단위/초를 사용한다.
                float tilesPerSecond = _settings ? _settings.Speed : _speed;
                _body.linearVelocity = CalculateVelocity(DodgeDirection == Vector2.zero ? _intent : DodgeDirection, tilesPerSecond * PracticeSpeed * transform.lossyScale.x);
            }
        }

        private void OnDisable()
        {
            PracticeSpeed = 1;
            DodgeDirection = Vector2.zero;
            _intent = Vector2.zero;
            if (_body != null)
                _body.linearVelocity = Vector2.zero;
        }
    }
}
