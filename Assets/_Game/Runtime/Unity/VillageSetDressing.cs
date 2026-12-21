using System.Collections.Generic;
using Ashbound.Domain;
using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>강변·민가·추모 구역의 원화와 발 충돌 영역. 등불은 해가 지면 단계적으로 살아난다.</summary>
    [DefaultExecutionOrder(520)]
    public sealed class VillageSetDressing : MonoBehaviour
    {
        private readonly List<Sprite> _sprites = new List<Sprite>();
        private readonly List<SpriteRenderer> _solids = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _lamps = new List<SpriteRenderer>();
        private readonly Dictionary<string, Transform> _posts = new Dictionary<string, Transform>();
        private readonly Dictionary<string, string> _stories = new Dictionary<string, string>();
        private SessionHost _host;
        private Transform _player;
        private VillageDaylight _daylight;
        private Texture2D _props, _lampTexture;
        internal IEnumerable<string> Markers => _posts.Keys;
        internal Transform Find(string id) => _posts.TryGetValue(id, out var post) ? post : null;
        internal bool TryDescribe(string id, out string line) => _stories.TryGetValue(id, out line);

        internal static VillageSetDressing Mount(Transform parent, SessionHost host, Transform player, Texture2D boards)
        {
            var view = parent.gameObject.AddComponent<VillageSetDressing>();
            view._host = host;
            view._player = player;
            view._daylight = host.GetComponent<VillageDaylight>();
            view._props = Resources.Load<Texture2D>("VillageExpansion/Props");
            view._lampTexture = Resources.Load<Texture2D>("VillageExpansion/LanternGlow");
            view.Build(boards);
            view.BuildGroundGrowth();
            return view;
        }

        private Transform At(string title, float x, float y)
        {
            var instance = new GameObject(title).transform;
            instance.SetParent(transform, false);
            instance.localPosition = new Vector2(x, y);
            return instance;
        }

        private SpriteRenderer Draw(Transform target, Texture2D texture, Rect bounds, Vector2 pivot, int depth)
        {
            var sprite = Sprite.Create(texture, bounds, pivot, 16, 0, SpriteMeshType.FullRect);
            _sprites.Add(sprite);
            var draw = target.gameObject.AddComponent<SpriteRenderer>();
            draw.sprite = sprite;
            draw.sortingOrder = depth;
            return draw;
        }

        private void Prop(string title, int tile, float x, float y, float size, Vector2 foot, bool lamp = false)
        {
            if (!_props || _props.width != 512 || _props.height != 64) return;
            var peg = At(title, x, y);
            var picture = new GameObject(title + " 원화").transform;
            picture.SetParent(peg, false);
            picture.localScale = new Vector3(size, size, 1);
            var view = Draw(picture, _props, new Rect(tile * 64, 0, 64, 64), new Vector2(.5f, 0), 2);
            // 상하 통행 시 발 기준으로 앞뒤를 뒤집는다. 물리는 지붕 전체가 아니라 바닥만 차지한다.
            _solids.Add(view);
            if (foot.x > 0)
            {
                var block = peg.gameObject.AddComponent<BoxCollider2D>();
                block.size = foot;
                block.offset = new Vector2(0, foot.y * .45f);
            }
            if (lamp && _lampTexture)
            {
                var halo = new GameObject("등불 빛").transform;
                halo.SetParent(peg, false);
                halo.localPosition = new Vector2(0, .75f);
                halo.localScale = new Vector3(2, 2, 1);
                _lamps.Add(Draw(halo, _lampTexture, new Rect(0, 0, _lampTexture.width, _lampTexture.height),
                    new Vector2(.5f, .5f), 0));
            }
        }

        private void Plaque(string id, string title, float x, float y, string line, Texture2D atlas)
        {
            var post = At(title, x, y);
            Draw(post, atlas, new Rect(32, 0, 16, 24), new Vector2(.5f, 0), 3);
            _posts.Add(id, post);
            _stories.Add(id, line);
        }

        private void Build(Texture2D boards)
        {
            // 북쪽: 추모각은 번듯한 신전보다 오래된 묘표가 모인 생활 공간처럼 보이게 한다.
            Prop("재의 추모각", 2, 9.5f, 11.8f, 1.05f, new Vector2(2.4f, .85f));
            Prop("추모각 고목", 6, 12.8f, 12.4f, 1.1f, new Vector2(1f, .7f));
            Prop("남겨 둔 등", 3, 7, 10.5f, .8f, Vector2.zero, true);
            Prop("북쪽 방풍벽 곁 고목", 6, -5f, 12.5f, .9f, new Vector2(.7f, .55f));
            Prop("북쪽 마른 약초집", 0, -11.75f, 11.3f, .98f, new Vector2(2.6f, 1f));

            // 서쪽: 집 사이 작은 간격과 다른 방향의 뒷길을 남긴다.
            Prop("서쪽 돌지붕 민가", 0, -17.4f, 10.9f, 1.03f, new Vector2(2.3f, 1.15f));
            Prop("재봉된 지붕 민가", 0, -12.1f, -11.5f, 1.05f, new Vector2(2.5f, 1.1f));
            Prop("서쪽 굴뚝 여관", 1, -18.3f, -11.6f, 1, new Vector2(2.2f, 1.2f));
            Prop("등불지기의 집", 0, -17.5f, -5.75f, .74f, new Vector2(1.6f, .75f));
            Prop("여관 옆 등", 3, -16.5f, -12.6f, .76f, Vector2.zero, true);
            Prop("장작 더미", 5, -11.85f, -10f, .76f, new Vector2(.8f, .55f));
            Prop("마을 끝에 세워둔 수레", 4, -18.25f, -3.4f, .92f, new Vector2(1.35f, .75f));
            Prop("서쪽 고샅 등", 3, -12.5f, .7f, .88f, Vector2.zero, true);
            Prop("민가 입구 등", 3, -12.5f, -7.3f, .9f, Vector2.zero, true);

            // 동쪽: 짐을 옮긴 흔적과 부서진 수레, 젖은 갈대가 부두 안팎을 이어 준다.
            Prop("그물 고치는 작업장", 1, 11.35f, -11.6f, 1.13f, new Vector2(2.2f, 1.2f));
            Prop("젖은 짐 상자", 5, 13.1f, -10.9f, .9f, new Vector2(1.05f, .65f));
            Prop("어부의 숙소", 0, 16.5f, -11.85f, .83f, new Vector2(1.8f, .85f));
            Prop("널판 입구 등", 3, 13f, -4.2f, .82f, Vector2.zero, true);
            Prop("검은 강변 등", 3, 17.7f, 4.1f, .9f, Vector2.zero, true);
            Prop("남쪽 들길 등", 3, 2.1f, -11.4f, .9f, Vector2.zero, true);
            Prop("나루 골목 등", 3, 9.4f, -3.5f, .86f, Vector2.zero, true);
            for (int i = 0; i < 14; i++)
                Prop("젖은 갈대 " + i, 7, 19.35f + (i % 3) * .46f,
                    -13.75f + i * 2f, .55f + i % 4 * .12f, Vector2.zero);

            Plaque("town_memorial", "재의 추모각", 9, 9.2f,
                "이름을 모르는 마을 사람들은 돌에 빈 줄을 한 칸씩 새겨 뒀다. 등은 아침까지 끄지 않는다.", boards);
            Plaque("town_wharf", "검은 강 나루", 17.3f, -6.1f,
                "‘마지막 배가 떠난 뒤 종이 울리면, 대답하지 말 것.’ 젖은 밧줄 아래 같은 문장이 다시 새겨져 있다.", boards);
            Plaque("town_lane", "서쪽 고샅", -12.35f, -7.8f,
                "처마마다 남은 장작을 말린다. 맞은편 두 집은 문 하나를 벽돌로 막고, 나란히 옆문을 냈다.", boards);
        }

        private void BuildGroundGrowth()
        {
            var atlas = Resources.Load<Texture2D>("VillageExpansion/GroundGrowth");
            if (!atlas || atlas.width != 192 || atlas.height != 32) return;
            var frames = new Sprite[6];
            for (int i = 0; i < frames.Length; i++)
            {
                frames[i] = Sprite.Create(atlas, new Rect(i * 32, 0, 32, 32),
                    new Vector2(.5f, 0), 16, 0, SpriteMeshType.FullRect);
                _sprites.Add(frames[i]);
            }

            // 고정 군락만 둔다. 바닥 소품은 이동이나 조사 판정에 참여하지 않는다.
            (float x, float y, int tile, float scale)[] clusters =
            {
                (-22, -8.6f, 0, 1.18f), (-21.8f, -11.1f, 5, .73f),
                (-21.2f, 4.8f, 0, 1.13f), (-19.6f, 6.2f, 3, .95f),
                (-18.1f, 3.8f, 1, 1.02f), (-18.4f, -7.9f, 3, .8f),
                (-12, 4.7f, 3, 1f), (-9.75f, 4.15f, 1, .85f),
                (-8.2f, 11.9f, 5, .88f), (-6.4f, 12.25f, 4, .89f),
                (-4, 5.9f, 0, .97f), (-3.15f, 5.3f, 1, .78f),
                (5.4f, 4.8f, 3, 1.05f), (7.8f, 4.9f, 1, .88f),
                (9.4f, 3.4f, 5, 1.03f), (11.6f, 5.9f, 3, 1.1f),
                (10.5f, 12.5f, 4, .75f), (14.4f, 12.4f, 4, .81f),
                (16.9f, 11.7f, 0, 1.02f), (18.15f, 9.3f, 2, .93f),
                (17.77f, 5.5f, 2, .86f), (18.2f, .8f, 2, .92f),
                (16.2f, -12.2f, 1, .89f), (18.05f, -8.6f, 2, .94f),
                (15.8f, -13.1f, 3, 1.02f), (9, -12.6f, 5, 1.13f),
                (3.7f, -12.85f, 1, .93f), (-5, -12.55f, 3, 1.21f),
                (-8.8f, -12.9f, 5, 1.1f), (-10.2f, -6.5f, 1, .83f),
                (-7, -6.85f, 3, .98f), (-4.5f, -5.8f, 5, .98f),
            };

            for (int i = 0; i < clusters.Length; i++)
            {
                var (x, y, tile, scale) = clusters[i];
                var peg = At("돌틈 식생 " + i, x, y);
                peg.localScale = new Vector3(scale, scale, 1);
                var view = peg.gameObject.AddComponent<SpriteRenderer>();
                view.sprite = frames[tile];
                view.sortingOrder = -1;
                view.flipX = i % 2 != 0;
            }
        }

        private void LateUpdate()
        {
            foreach (var item in _solids)
            {
                bool inFront = item.transform.position.y < _player.position.y;
                item.sortingOrder = inFront ? 6 : 2;
                Color tint = item.color;
                float scale = transform.lossyScale.x;
                Vector2 delta = _player.position - item.transform.position;
                tint.a = inFront && Mathf.Abs(delta.x) < 1.05f * scale && delta.y < 2.1f * scale ? .62f : 1;
                item.color = tint;
            }
            double minute = _daylight && _daylight.PreviewMinute >= 0
                ? _daylight.PreviewMinute : _host.Session.Clock.MinuteOfDay;
            // 진짜 초에는 빛만 흔들린다. 켜지는 시각은 회차 세계 시각을 사용한다.
            float dark = Mathf.Max(Mathf.InverseLerp(18 * 60, 20 * 60, (float)minute),
                Mathf.InverseLerp(7 * 60, 5 * 60, (float)minute));
            for (int i = 0; i < _lamps.Count; i++)
            {
                float pulse = .85f + .15f * Mathf.Sin(Time.unscaledTime * 3.4f + 2.18f * i);
                _lamps[i].color = new Color(1, .88f, .72f, dark * pulse);
            }
        }

        private void OnDestroy()
        {
            foreach (var sprite in _sprites) if (sprite) Destroy(sprite);
        }
    }
}
