using UnityEngine;
using Ashbound.Domain;
using System.Collections.Generic;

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
        private readonly List<Sprite> _districtSprites = new List<Sprite>();
        private SpriteRenderer _gatePanel;
        private Sprite _closedGate, _openGate;
        private BoxCollider2D _gateCollision;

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
                if (i == 3)
                {
                    BuildNorthGate(building);
                    continue;
                }
                building.transform.localPosition = dock
                    ? new Vector3(.2f, .35f, 0)
                    : new Vector3(0, VillageRoutes.Front, 0);
                _facades[i] = Sprite.Create(_buildings, new Rect(i*64, 0, 64, 64),
                    new Vector2(.5f, 0), 16, 0, SpriteMeshType.FullRect);
                var facade = building.AddComponent<SpriteRenderer>();
                facade.sprite = _facades[i];
                if (dock)
                {
                    var quay = Resources.Load<Texture2D>("VillageExpansion/Quay");
                    if (quay && quay.width == 96 && quay.height == 64)
                        facade.sprite = DistrictSprite(quay, new Rect(0, 0, 96, 64));
                }
                // 나루 바닥은 강변에 깔린다. 다른 건물만 별도 벽과 그림자가 필요하다.
                facade.sortingOrder = dock ? 0 : 1;
                if (dock) continue;
                _walls[i] = facade;
                var wall = building.AddComponent<BoxCollider2D>();
                wall.size = new Vector2(2 * VillageRoutes.HalfWidth(i), VillageRoutes.Depth);
                wall.offset = Vector2.up * (VillageRoutes.Depth / 2);
            }
        }

        private Sprite DistrictSprite(Texture2D texture, Rect rect)
        {
            var sprite = Sprite.Create(texture, rect, new Vector2(.5f, 0), 16, 0, SpriteMeshType.FullRect);
            _districtSprites.Add(sprite);
            return sprite;
        }

        private void BuildNorthGate(GameObject gate)
        {
            // 표지는 통로 앞에 있고 문과 성벽 그림은 물리 벽과 동일한 월드 좌표에 둔다.
            gate.transform.localPosition = new Vector3(VillageDistricts.GateX - _posts[3].localPosition.x,
                VillageDistricts.NorthWallY - _posts[3].localPosition.y, 0);
            var walls = Resources.Load<Texture2D>("VillageExpansion/NorthWall");
            if (walls && walls.width == 768 && walls.height == 64)
            {
                var curtain = new GameObject("북쪽 성벽");
                curtain.transform.SetParent(gate.transform, false);
                curtain.transform.localPosition = Vector3.left * VillageDistricts.GateX;
                var renderer = curtain.AddComponent<SpriteRenderer>();
                renderer.sprite = DistrictSprite(walls, new Rect(0, 0, 768, 64));
                renderer.sortingOrder = 0;
            }
            _gatePanel = gate.AddComponent<SpriteRenderer>();
            var doors = Resources.Load<Texture2D>("VillageExpansion/GateLeaves");
            if (doors && doors.width == 128 && doors.height == 64)
            {
                _openGate = DistrictSprite(doors, new Rect(0, 0, 64, 64));
                _closedGate = DistrictSprite(doors, new Rect(64, 0, 64, 64));
            }
            else _openGate = _closedGate = DistrictSprite(_buildings, new Rect(192, 0, 64, 64));
            _gatePanel.sprite = _openGate;
            _gatePanel.sortingOrder = 4;
            _gateCollision = gate.AddComponent<BoxCollider2D>();
            _gateCollision.size = new Vector2(VillageDistricts.GateHalfWidth * 2, .9f);
            _gateCollision.enabled = false;
        }

        /// <summary>F01의 닫힌 성문 표현과 실제 통로 충돌을 함께 바꾼다.</summary>
        internal void SetGateBlocked(bool blocked)
        {
            if (!_gateCollision || !_gatePanel) return;
            _gateCollision.enabled = blocked;
            _gatePanel.sprite = blocked ? _closedGate : _openGate;
        }

        // 조명 색을 지정한 후 겹치는 건물만 플레이어 앞쪽에 반투명하게 그린다.
        internal void ApplyOcclusion(Transform player)
        {
            if (!player) return;
            if (_gatePanel)
                _gatePanel.sortingOrder = player.position.y >= _gatePanel.transform.position.y - .15f ? 6 : 3;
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
            foreach (var sprite in _districtSprites)
                if (sprite) Destroy(sprite);
        }
    }
}
