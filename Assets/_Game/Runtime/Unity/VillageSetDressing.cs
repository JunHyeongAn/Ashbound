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
        private Texture2D _props, _lampTexture, _letterTexture, _boatTexture, _ropeTexture;
        private SpriteRenderer _letter, _emptyBoat, _mooringRope;
        internal IEnumerable<string> Markers => _posts.Keys;
        internal Transform Find(string id) => _posts.TryGetValue(id, out var post) ? post : null;
        internal bool TryDescribe(string id, out string line)
        {
            line = null;
            if (!_host || _host.Session == null || !_stories.TryGetValue(id, out line)) return false;
            var world = _host.Session.World;
            if (id == "town_letter")
            {
                world.LearnHarbor(HarborEvidence.Letter);
                line = HarborStory.LetterText + "  (J: 여행 기록)";
                if (_letter) _letter.gameObject.SetActive(false);
            }
            else if (id == "town_memorial")
            {
                world.LearnHarbor(HarborEvidence.Memorial);
                line = HarborStory.MemorialText;
            }
            else if (id == "town_wharf")
            {
                world.LearnHarbor(HarborEvidence.Mooring);
                var phase = HarborStory.PhaseAt(world.Clock.AbsoluteMinute);
                if (HarborStory.BoatPresent(world.Clock.AbsoluteMinute))
                {
                    world.LearnHarbor(HarborEvidence.EmptyBoat);
                    line = phase == HarborPhase.Arrival ? "배가 잔교 쪽으로 천천히 들어온다. 노 젓는 사람도, 돛도 보이지 않는다." : "배가 물 위에 떠 있다. 노도, 선원도 보이지 않는다. 젖은 밧줄이 팽팽하다.";
                }
                else if (phase == HarborPhase.After)
                    line = "밧줄이 물에 젖은 채 느슨하게 늘어져 있다. 잔교에는 배도, 사람도 없다.";
            }
            return true;
        }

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
            view.BuildHarborStory();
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
                HarborStory.MemorialText, boards);
            Plaque("town_wharf", "검은 강 나루", 17.3f, -6.1f,
                "‘마지막 배가 떠난 뒤 종이 울리면, 대답하지 말 것.’ 젖은 밧줄 아래 같은 문장이 다시 새겨져 있다.", boards);
            Plaque("town_lane", "서쪽 고샅", -12.35f, -7.8f,
                "처마마다 남은 장작을 말린다. 맞은편 두 집은 문 하나를 벽돌로 막고, 나란히 옆문을 냈다.", boards);
        }

        private static Texture2D PixelArt(string name, int width, int height, System.Action<Color32[],int> draw)
        {
            var pixels = new Color32[width*height];
            draw(pixels,width);
            var image = new Texture2D(width,height,TextureFormat.RGBA32,false)
                { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            image.SetPixels32(pixels); image.Apply(false,true);
            return image;
        }

        private void BuildHarborStory()
        {
            // 우편 자루에서 흘러나온 봉투는 실제 물건이다. 원화와 조사 지점을 같은 자식에 둔다.
            _letterTexture = PixelArt("반송되지 않은 편지",16,12,(pixels,w) =>
            {
                for(int y=2;y<10;y++) for(int x=2;x<14;x++)
                    pixels[y*w+x] = x==2||x==13||y==2||y==9 ? new Color32(70,53,42,255) : new Color32(191,166,114,255);
                for(int x=3;x<13;x++) pixels[(x<8?9-(x-2):2+(x-7))*w+x] = new Color32(109,79,56,255);
                for(int y=4;y<7;y++) for(int x=7;x<10;x++) pixels[y*w+x]=new Color32(116,54,46,255);
                pixels[8*w+4]=new Color32(218,191,145,255);
                pixels[3*w+12]=new Color32(100,78,59,255);
                pixels[6*w+8]=new Color32(164,86,62,255);
            });
            var letter = At("그을린 봉투",16.2f,-5.5f);
            _letter = Draw(letter,_letterTexture,new Rect(0,0,16,12),new Vector2(.5f,.2f),1);
            _posts.Add("town_letter",letter);
            _stories.Add("town_letter",HarborStory.LetterText);

            // 얕은 물 위에 별도 픽셀 배/등불을 그린다. 물가 충돌 경계는 건드리지 않는다.
            _boatTexture = PixelArt("주인 없는 배",64,32,(pixels,w) =>
            {
                void P(int x,int y,Color32 c) { if(x>=0&&x<w&&y>=0&&y<32) pixels[y*w+x]=c; }
                var edge=new Color32(74,105,110,255);
                var wood=new Color32(48,68,73,255);
                var trim=new Color32(132,163,155,255);
                for(int x=3;x<61;x++)
                {
                    int taper=Mathf.Min(x-3,60-x);
                    int half=Mathf.Min(7,taper/3+1);
                    for(int y=15-half;y<=15+half;y++)
                    {
                        bool rim=y==15-half||y==15+half||x==3||x==60;
                        P(x,y,rim?edge:wood);
                        if(rim&&y>15)P(x,y,trim);
                        if(!rim&&x%8==0)P(x,y,new Color32(64,90,89,255));
                    }
                }
                for(int x=12;x<54;x++) if(x%3==0) P(x,15,new Color32(104,132,127,255));
                // 가로 걸상 세 개와 노가 비어 있는 노받이.
                foreach(int seat in new[]{17,31,44})
                    for(int j=11;j<=19;j++){P(seat,j,edge);P(seat+1,j,trim);}
                for(int y=17;y<=26;y++) P(48,y,edge);
                for(int y=23;y<=27;y++) for(int x=46;x<=50;x++)
                    P(x,y,new Color32(114,175,167,(byte)(x==48?255:180)));
                for(int x=8;x<57;x++) if(x%4!=0) P(x,5,new Color32(94,148,145,80));
            });
            _emptyBoat = Draw(At("안개 속 빈 배",21.1f,-1.2f),_boatTexture,new Rect(0,0,64,32),new Vector2(.5f,.5f),1);
            _emptyBoat.enabled = false;
            _ropeTexture = PixelArt("젖은 밧줄",32,12,(pixels,w) =>
            {
                for(int x=1;x<31;x++)
                {
                    int y=3+Mathf.RoundToInt(3*Mathf.Sin(x*Mathf.PI/31));
                    pixels[y*w+x]=new Color32(129,122,99,255);
                    pixels[(y+1)*w+x]=new Color32(79,83,70,255);
                }
            });
            _mooringRope = Draw(At("팽팽한 계류줄",19.1f,-4.5f),_ropeTexture,new Rect(0,0,32,12),new Vector2(.5f,.5f),0);
            _mooringRope.enabled = false;
        }

        private void UpdateHarborStory()
        {
            if (!_host || _host.Session == null) return;
            var world = _host.Session.World;
            int minute = world.Clock.AbsoluteMinute;
            if (_letter) _letter.gameObject.SetActive(!world.KnowsHarbor(HarborEvidence.Letter));
            bool present = HarborStory.BoatPresent(minute);
            if (_emptyBoat)
            {
                _emptyBoat.enabled = present;
                if (present)
                {
                    float t = Mathf.InverseLerp(HarborStory.ArrivalMinute,HarborStory.MooredMinute,minute);
                    _emptyBoat.transform.localPosition = new Vector3(21.05f+3f*(1-t),
                        Mathf.Lerp(5f,-4.45f,t)+.05f*Mathf.Sin(Time.unscaledTime*2.1f),0);
                    _emptyBoat.color = new Color(.67f,.87f,.84f,.65f+.16f*Mathf.Sin(Time.unscaledTime*1.4f));
                    // 화면에 배가 있고 강가에 실제로 서 있는 경우에만 관찰 사실을 남긴다.
                    var cam = Camera.main;
                    if (_player && cam && Vector2.Distance(_player.position,_emptyBoat.transform.position) < 7f * transform.lossyScale.x)
                    {
                        var point = cam.WorldToViewportPoint(_emptyBoat.transform.position);
                        if (point.z > 0 && point.x > .05f && point.x < .95f && point.y > .08f && point.y < .92f)
                            world.LearnHarbor(HarborEvidence.EmptyBoat);
                    }
                }
            }
            if (_mooringRope)
            {
                var phase=HarborStory.PhaseAt(minute);
                _mooringRope.enabled = phase == HarborPhase.Moored || phase == HarborPhase.After;
                _mooringRope.transform.localScale = phase == HarborPhase.After ? new Vector3(.6f,1.1f,1) : Vector3.one;
                _mooringRope.transform.localPosition = phase == HarborPhase.After ? new Vector3(18.1f,-4.5f,0) : new Vector3(19.1f,-4.5f,0);
                _mooringRope.color = new Color(.75f,.8f,.76f,.84f);
            }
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
            UpdateHarborStory();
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
            foreach (var image in new[] { _letterTexture, _boatTexture, _ropeTexture }) if (image) Destroy(image);
        }
    }
}
