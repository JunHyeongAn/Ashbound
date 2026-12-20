using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>발밑을 기준으로 시트를 나누고 실제 이동 거리에 맞춰 보행을 표시한다.</summary>
    public sealed class TravelerView : MonoBehaviour
    {
        private readonly Sprite[,] _frames = new Sprite[3, 3];
        private readonly Sprite[,] _slashes = new Sprite[3,4];
        private int _slash = -1;
        private Vector2 _direction;

        internal void LoadAttack(Texture2D sheet)
        {
            for (int row = 0; row < 3; row++)
            for (int col = 0; col < 4; col++)
                _slashes[row,col] = Sprite.Create(sheet,new Rect(col*48,(2-row)*48,48,48),
                    new Vector2(.5f,11f/48f),_frames[0,0].pixelsPerUnit,0,SpriteMeshType.FullRect);
        }

        internal void Pose(int frame, Vector2 direction) { _slash = frame; _direction = direction; }
        private SpriteRenderer _view;
        private Rigidbody2D _body;
        private Vector2 _last;
        private int _row;
        private float _distance;

        /// <summary>위에서부터 정면·오른쪽·뒷면, 왼쪽부터 정지·왼발·오른발 순이다.</summary>
        public void Initialize(Texture2D sheet, Rigidbody2D body, float size)
        {
            _body = body;
            _last = body.position;
            _view = gameObject.AddComponent<SpriteRenderer>();
            _view.sortingOrder = 4;
            for (int row = 0; row < 3; row++)
            for (int column = 0; column < 3; column++)
            {
                // 원화는 좌상단, Unity의 텍스처 좌표는 좌하단에서 시작한다.
                var rect = new Rect(column * 24, (2 - row) * 32, 24, 32);
                _frames[row, column] = Sprite.Create(sheet, rect, new Vector2(.5f, 3f/32f),
                    16f / size, 0, SpriteMeshType.FullRect);
            }
            _view.sprite = _frames[0, 0];
        }

        private void LateUpdate()
        {
            if (_body == null) return;
            Vector2 delta = _body.position - _last;
            _last = _body.position;
            if (_slash >= 0)
            {
                _row = Mathf.Abs(_direction.x) > Mathf.Abs(_direction.y) ? 1 : _direction.y > 0 ? 2 : 0;
                _view.flipX = _row == 1 && _direction.x < 0;
                _view.sprite = _slashes[_row,_slash];
                return;
            }
            if (delta.sqrMagnitude > .000001f)
            {
                _row = Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? 1 : delta.y > 0 ? 2 : 0;
                _view.flipX = _row == 1 && delta.x < 0;
                // 보행 프레임은 화면 배율과 무관하게 같은 칸 간격으로 전환한다.
                _distance = (_distance + delta.magnitude / transform.lossyScale.x) % 1.6f;
            }
            // 렌더 프레임 사이에 물리 갱신이 없을 수 있으므로 속도로 정지를 판정한다.
            int phase = _body.linearVelocity.sqrMagnitude < .001f ? 0 : (int)(_distance / .4f);
            _view.sprite = _frames[_row, phase == 1 ? 1 : phase == 3 ? 2 : 0];
        }

        private void OnDestroy()
        {
            foreach (var slash in _slashes) if (slash) Destroy(slash);
            foreach (var frame in _frames)
                if (frame != null) Destroy(frame);
        }
    }
}
