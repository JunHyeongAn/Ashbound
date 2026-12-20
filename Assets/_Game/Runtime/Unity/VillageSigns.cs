using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>동선 점검용 표지다. 충돌체 없이 발밑까지 걸어갈 수 있다.</summary>
    public sealed class VillageSigns : MonoBehaviour
    {
        [SerializeField, Tooltip("열 순서대로 시장·창고·부두·성문·집")] private Texture2D _signs;
        [SerializeField, Tooltip("표지 좌표 설정")] private VillageSettings _layout;
        private readonly Transform[] _posts = new Transform[5];
        private readonly Sprite[] _sprites = new Sprite[5];

        private void Start()
        {
            if (!_layout || !_layout.IsValid() || !_signs || _signs.width != 60 || _signs.height != 16)
            {
                Debug.LogError("[AB-006] 마을 좌표 또는 표지 원화를 확인하세요.", this);
                enabled = false;
                return;
            }
            string[] names = { "시장", "창고", "부두", "성문", "귀가" };
            for (int i = 0; i < names.Length; i++)
            {
                _posts[i] = new GameObject(names[i]).transform;
                _posts[i].SetParent(transform, false);
                _sprites[i] = Sprite.Create(_signs, new Rect(i * 12, 0, 12, 16),
                    new Vector2(.5f, 0), 16, 0, SpriteMeshType.FullRect);
                var view = _posts[i].gameObject.AddComponent<SpriteRenderer>();
                view.sprite = _sprites[i];
                // 배경 -2, 그림자 -1, 표지 1, 플레이어 2 순서로 가림을 방지한다.
                view.sortingOrder = 1;
            }
        }

        private void LateUpdate()
        {
            if (!_layout || !_layout.IsValid()) return;
            for (int i = 0; i < _posts.Length; i++)
                _posts[i].localPosition = _layout.Position(i);
        }

        private void OnDestroy()
        {
            foreach (var sprite in _sprites)
                if (sprite) Destroy(sprite);
        }
    }
}
