using UnityEngine;
using Ashbound.Domain;

namespace Ashbound.Unity
{
    /// <summary>입구를 기준으로 건물과 충돌체를 배치한다. 표지까지 걸어갈 수 있다.</summary>
    public sealed class VillageSigns : MonoBehaviour
    {
        [SerializeField, Tooltip("열 순서대로 시장·창고·부두·성문·집")] private Texture2D _signs;
        [SerializeField, Tooltip("표지 좌표 설정")] private VillageSettings _layout;
        [SerializeField, Tooltip("64×64 픽셀 건물 5종을 가로로 배치한 원화")]
        private Texture2D _buildings;
        private readonly SpriteRenderer[] _walls = new SpriteRenderer[5];
        private readonly Sprite[] _facades = new Sprite[5];
        private readonly Transform[] _posts = new Transform[5];
        private readonly Sprite[] _sprites = new Sprite[5];

        /// <summary>표지 시트의 고정 순서로 실제 조사 기준점을 제공한다.</summary>
        public Transform Post(int index) => _posts[index];

        private void Start()
        {
            if (!_buildings || _buildings.width != 320 || _buildings.height != 64 || !_layout || !_layout.IsValid() || !_signs || _signs.width != 60 || _signs.height != 16)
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
                view.sortingOrder = 3;
                _posts[i].localPosition = _layout.Position(i);

                var building = new GameObject(names[i] + " 외관");
                building.transform.SetParent(_posts[i], false);
                bool dock = i == 2;
                building.transform.localPosition = dock
                    ? new Vector3(1.75f, -.75f, 0)
                    : new Vector3(0, VillageRoutes.Front, 0);
                _facades[i] = Sprite.Create(_buildings, new Rect(i*64, 0, 64, 64),
                    new Vector2(.5f, 0), 16, 0, SpriteMeshType.FullRect);
                var facade = building.AddComponent<SpriteRenderer>();
                facade.sprite = _facades[i];
                // 나루 바닥은 강변에 깔린다. 다른 건물만 별도 벽과 그림자가 필요하다.
                facade.sortingOrder = dock ? 0 : 1;
                if (dock) continue;
                _walls[i] = facade;
                var wall = building.AddComponent<BoxCollider2D>();
                wall.size = new Vector2(2 * VillageRoutes.HalfWidth(i), VillageRoutes.Depth);
                wall.offset = Vector2.up * (VillageRoutes.Depth / 2);
            }
        }

        // 조명 색을 지정한 후 겹치는 건물만 플레이어 앞쪽에 반투명하게 그린다.
        internal void ApplyOcclusion(Transform player)
        {
            if (!player) return;
            foreach (var wall in _walls)
            {
                if (!wall) continue;
                Vector3 feet = wall.transform.InverseTransformPoint(player.position);
                bool behind = Mathf.Abs(feet.x) < 1.875f && feet.y > 0 && feet.y < 3.75f;
                wall.sortingOrder = behind ? 5 : 1;
                Color tint = wall.color;
                tint.a = behind ? _layout.OcclusionAlpha : 1;
                wall.color = tint;
            }
        }

        private void OnDestroy()
        {
            foreach (var sprite in _facades)
                if (sprite) Destroy(sprite);
            foreach (var sprite in _sprites)
                if (sprite) Destroy(sprite);
        }
    }
}
