using System;
using System.Collections.Generic;
using Ashbound.Domain;
using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>기존 상호작용이 조사할 수 있는 마을 주민 지점이다.</summary>
    internal sealed class TownVillagerMarker
    {
        internal string Id { get; }
        internal string Label { get; }
        internal Transform Transform { get; }

        internal TownVillagerMarker(string id, string label, Transform transform)
        { Id = id; Label = label; Transform = transform; }
    }

    /// <summary>마을에 보일 때만 세계 시계를 일과표에 대입한다. 기존 F01 주민은 건드리지 않는다.</summary>
    public sealed class TownVillagers : MonoBehaviour
    {
        private const int Cell = 32;
        private const int PixelsPerUnit = 16;
        // 일과 ID 순서와 스프라이트 열의 직업 순서는 독립적이다.
        private static readonly int[] ArtColumns = { 3, 1, 2, 0, 4, 5 };
        private readonly List<TownVillagerMarker> _markers = new List<TownVillagerMarker>();
        private readonly List<Sprite> _ownedSprites = new List<Sprite>();
        private readonly List<SpriteRenderer> _views = new List<SpriteRenderer>();
        private SessionHost _host;
        private Sprite[,] _atlas;
        private Texture2D _fallback;

        internal IReadOnlyList<TownVillagerMarker> Markers => _markers;

        /// <summary>마을 표시 그룹에 붙인다. 월드 위치와 조명을 맞추려면 지역 준비 중에 한 번 호출한다.</summary>
        public static TownVillagers Mount(Transform villageOnlyParent, SessionHost host)
        {
            if (!villageOnlyParent || !host) throw new ArgumentNullException(!villageOnlyParent ? nameof(villageOnlyParent) : nameof(host));
            var prior = villageOnlyParent.GetComponentInChildren<TownVillagers>(true);
            if (prior) return prior;
            var root = new GameObject("변두리 주민");
            root.transform.SetParent(villageOnlyParent, false);
            var result = root.AddComponent<TownVillagers>();
            result.Initialize(host);
            return result;
        }

        private void Initialize(SessionHost host)
        {
            _host = host;
            var texture = Resources.Load<Texture2D>("VillageExpansion/Townsfolk");
            _atlas = new Sprite[TownResidents.All.Count, 3];
            bool usable = texture && texture.width == TownResidents.All.Count * Cell && texture.height == 3 * Cell;
            Sprite fallback = null;
            if (!usable)
            {
                // 미술 로드 실패가 상호작용 및 일정 검증을 막지는 않게 한다.
                _fallback = new Texture2D(8, 16) { name = "Town resident placeholder", filterMode = FilterMode.Point };
                var pixels = new Color32[8 * 16];
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 8; x++)
                    {
                        bool body = y >= 2 && y < 10 && x >= 1 && x <= 6;
                        bool head = y >= 10 && y <= 14 && x >= 2 && x <= 5;
                        if (body || head) pixels[y * 8 + x] = head ? new Color32(192, 149, 112, 255) : new Color32(96, 89, 79, 255);
                    }
                _fallback.SetPixels32(pixels);
                _fallback.Apply();
                fallback = NewSprite(_fallback, new Rect(0, 0, 8, 16), new Vector2(.5f, .125f));
            }
            for (int i = 0; i < TownResidents.All.Count; i++)
            {
                var schedule = TownResidents.All[i];
                var feet = new GameObject(schedule.Name + " · " + schedule.Job);
                feet.transform.SetParent(transform, false);
                var body = new GameObject("주민 원화");
                body.transform.SetParent(feet.transform, false);
                var view = body.AddComponent<SpriteRenderer>();
                view.sortingOrder = 2;
                _markers.Add(new TownVillagerMarker(schedule.Id, schedule.Name + " (" + schedule.Job + ")", feet.transform));
                _views.Add(view);
                for (int row = 0; row < 3; row++)
                    _atlas[i, row] = usable
                        ? NewSprite(texture, new Rect(ArtColumns[i] * Cell, (2 - row) * Cell, Cell, Cell), new Vector2(.5f, .125f))
                        : fallback;
            }
            UpdateViews();
        }

        private Sprite NewSprite(Texture2D texture, Rect rect, Vector2 pivot)
        {
            var sprite = Sprite.Create(texture, rect, pivot, PixelsPerUnit, 0, SpriteMeshType.FullRect);
            _ownedSprites.Add(sprite);
            return sprite;
        }

        private void OnEnable() => UpdateViews();
        private void Update() => UpdateViews();

        private void UpdateViews()
        {
            if (!_host || _host.Session == null) return;
            double minute = _host.Session.Clock.MinuteOfDay;
            for (int i = 0; i < _markers.Count; i++)
            {
                var sample = TownResidents.All[i].Sample(minute);
                _markers[i].Transform.localPosition = new Vector3(Snap(sample.Position.X), Snap(sample.Position.Y), 0);
                var view = _views[i];
                int row = sample.Facing == TownFacing.South ? 0 : sample.Facing == TownFacing.North ? 2 : 1;
                view.sprite = _atlas[i, row];
                view.flipX = sample.Facing == TownFacing.West;
                // 발 고정점은 움직이지 않는다. 정지 중이거나 타임라인이 멈추면 스프라이트도 더 움직이지 않는다.
                float step = sample.Activity == TownActivity.Walking && ((int)(minute * 6 + i) & 1) == 1
                    ? 1f / PixelsPerUnit : 0;
                view.transform.localPosition = new Vector3(0, step, 0);
            }
        }

        private static float Snap(float tile) => Mathf.Round(tile * PixelsPerUnit) / PixelsPerUnit;

        /// <summary>현재 보이는 주민의 시각대별 짧은 말만 돌려준다. 대화 선택이나 사건 상태는 변경하지 않는다.</summary>
        internal bool TryDescribe(string id, out string line)
        {
            line = null;
            if (!isActiveAndEnabled || !_host || _host.Session == null) return false;
            for (int i = 0; i < _markers.Count; i++)
            {
                if (!string.Equals(id, _markers[i].Id, StringComparison.Ordinal)) continue;
                line = TownResidents.All[i].Sample(_host.Session.Clock.MinuteOfDay).Line;
                return true;
            }
            return false;
        }

        private void OnDestroy()
        {
            foreach (var sprite in _ownedSprites) if (sprite) Destroy(sprite);
            if (_fallback) Destroy(_fallback);
        }
    }
}
