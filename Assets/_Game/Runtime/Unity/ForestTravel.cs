using System.Collections.Generic;
using Ashbound.Application;
using Ashbound.Domain;
using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>마을·숲과 CH01 지역 화면을 관리한다. 지역마다 보행 경계와 카메라 동작을 적용한다.</summary>
    [DefaultExecutionOrder(450)]
    public sealed class ForestTravel : MonoBehaviour
    {
        [SerializeField] private ForestSettings _settings;
        [SerializeField] private Texture2D _forest;
        [SerializeField] private Texture2D _forestposts;
        private readonly List<GameObject> _village = new List<GameObject>();
        private readonly Transform[] _posts = new Transform[3];
        private readonly List<Sprite> _sprites = new List<Sprite>();
        internal const string Crossroads = "crossroads";
        internal const string ToCrossroads = "dock_crossroads_a";
        internal const string ToVillage = "dock_crossroads_b";
        private readonly Dictionary<string, Transform> _entrances = new Dictionary<string, Transform>();
        private readonly Dictionary<string, GameObject> _areas = new Dictionary<string, GameObject>();
        private readonly Dictionary<int, Texture2D> _grayboxTextures = new Dictionary<int, Texture2D>();
        private GameObject _woods;
        private Transform _innkeeper;
        private Texture2D _innArt, _innPerson;
        internal Transform Innkeeper => _innkeeper && _innkeeper.gameObject.activeInHierarchy ? _innkeeper : null;
        internal IEnumerable<string> TravelEntrances => _entrances.Keys;
        private string _visible = GameSession.StartRegionId;
        private Rigidbody2D _player;
        private SessionHost _host;
        private MovementYard _yard;
        internal VillageSetDressing TownScenery { get; private set; }
        internal TownVillagers Villagers { get; private set; }

        internal bool Outside => _woods && _woods.activeSelf;
        internal Transform Post(int index) => _posts[index];
        internal int Minutes => _settings.Minutes;

        private void Start()
        {
            if (!_settings || !_settings.Valid || !_forest || !_forestposts)
            {
                Debug.LogError("[AB-030] 숲 배치와 원화를 확인하세요.", this);
                enabled = false;
                return;
            }
            _host = GetComponent<SessionHost>();
            _yard = GetComponent<MovementYard>();
            _player = GetComponentInChildren<PlayerMotor>().GetComponent<Rigidbody2D>();
            foreach (Transform child in transform)
            {
                if (child == _player.transform || !child.gameObject.activeSelf) continue;
                if (_yard.OwnsBoundary(child.gameObject)) continue;
                if (child.GetComponent<SpriteRenderer>() || child.GetComponent<BoxCollider2D>() ||
                    child.GetComponentInChildren<SpriteRenderer>()) _village.Add(child.gameObject);
            }
            _woods = new GameObject("숲길");
            _woods.transform.SetParent(transform, false);
            Draw(_woods, _forest, new Rect(0, 0, _forest.width, _forest.height), Vector2.one * .5f, -2);
            var labels = new[] { "숲지기", "약초꾼", "마을로 돌아가기" };
            for (int i = 0; i < 3; i++)
            {
                var post = new GameObject(labels[i]);
                _posts[i] = post.transform;
                post.transform.SetParent(_woods.transform, false);
                post.transform.localPosition = _settings.Point(i);
                post.transform.localScale = Vector3.one * _settings.Size;
                Draw(post, _forestposts, new Rect(i * 16, 0, 16, 24), new Vector2(.5f, 0), 2);
            }
            _woods.SetActive(false);
            BuildGrayboxes();
            Transform districts = Child("나루 마을 바깥 구역", transform, Vector2.zero);
            TownScenery = VillageSetDressing.Mount(districts, _host, _player.transform, _forestposts);
            Villagers = TownVillagers.Mount(districts, _host);
            _village.Add(districts.gameObject);
            BuildInn();
        }

        private void BuildGrayboxes()
        {
            foreach (var area in RegionGraybox.Areas)
            {
                var root = Child(area.Title + " (임시)", transform, Vector2.zero);
                _areas.Add(area.Id, root.gameObject);
                PaintBlock(root, "지면", 0, 0, 20, 11.25f, area.Ground, -3);
                foreach (var patch in area.Patches)
                {
                    PaintBlock(root, patch.Title, patch.X, patch.Y, patch.Width, patch.Height,
                        patch.Rgb, patch.Solid ? 0 : -2);
                    if (!patch.Solid) continue;
                    // 충돌체와 시각의 좌표는 공유하되 스프라이트 배율은 물리에 전파하지 않는다.
                    var collider = Child(patch.Title + " 충돌체", root, new Vector2(patch.X, patch.Y))
                        .gameObject.AddComponent<BoxCollider2D>();
                    collider.size = new Vector2(patch.Width, patch.Height);
                }
                foreach (var exit in area.Exits)
                {
                    if (exit.Reserved)
                    {
                        // 폐수로는 AB-070이 발견 조건과 상호작용을 연결할 때 열 수 있다.
                        Child(exit.Title, root, new Vector2(exit.X, exit.Y));
                        continue;
                    }
                    AddEntrance(exit.Id, exit.Title, root, _host.EntrancePosition(exit.Id, exit.X, exit.Y));
                }
                root.gameObject.SetActive(false);
            }

            var dock = RegionGraybox.DockExit;
            var villageExit = AddEntrance(dock.Id, dock.Title, transform, _host.EntrancePosition(dock.Id, dock.X, dock.Y));
            _village.Add(villageExit.gameObject);
        }

        // V01: 별도 실내 원화와 가구 충돌. 기본 그래프와 같은 지역 ID를 사용한다.
        private void BuildInn()
        {
            var root = Child("재 묻은 등불 여관 · 실내",transform,Vector2.zero);
            _areas.Add(RegionGraybox.InnId,root.gameObject);
            const int w=320,h=180;
            var pixels=new Color32[w*h];
            var random=new System.Random(184);
            void P(int x,int y,Color32 c){ if(x>=0&&x<w&&y>=0&&y<h)pixels[y*w+x]=c; }
            void R(int x,int y,int width,int height,Color32 c)
            { for(int yy=y;yy<y+height;yy++)for(int xx=x;xx<x+width;xx++)P(xx,yy,c); }
            Color32 C(int red,int green,int blue)=>new Color32((byte)red,(byte)green,(byte)blue,255);
            R(0,0,w,h,C(21,20,22));
            // 발이 닿는 방은 널판이고 외부는 어둡게 비운다.
            for(int y=23;y<159;y++)for(int x=29;x<291;x++)
            {
                int n=random.Next(0,9);
                int shade=((y-23)/8)%2*5;
                P(x,y,(y-23)%8==0|| (x+((y-23)/8%3)*19)%53==0
                    ?C(58,43,35):C(91+shade+n,66+shade+n,46+shade+n));
            }
            R(24,153,272,16,C(43,38,38));
            for(int y=153;y<169;y+=5)for(int x=25;x<294;x+=18)
                R(x+(y%2)*6,y,15,3,C(74,65,62));
            R(24,20,5,149,C(45,35,31));R(291,20,5,149,C(45,35,31));
            R(24,19,121,5,C(43,34,31));R(175,19,121,5,C(43,34,31));
            // 벽난로, 책장, 창문, 바닥 러그.
            R(43,153,39,20,C(68,65,64));R(49,150,27,14,C(29,25,28));R(52,151,20,5,C(141,63,31));
            R(57,156,8,8,C(222,126,49));R(60,159,3,5,C(250,191,88));
            R(116,153,31,13,C(46,58,63));R(118,155,27,9,C(86,103,102));R(131,153,2,13,C(49,45,43));
            R(230,153,32,13,C(61,43,34));for(int x=233;x<259;x+=5)R(x,155,3,8,C(112,86,51));
            R(127,42,66,34,C(86,48,43));R(130,45,60,28,C(116,64,51));R(133,48,54,22,C(88,47,44));
            for(int x=137;x<186;x+=8)R(x,53,4,12,C(132,101,66));
            // 가구의 발 위치는 아래 AddInnSolid와 일치한다.
            void Table(int x,int y,int width,int height)
            {
                R(x,y,width,height,C(45,33,29));R(x+2,y+3,width-4,height-5,C(112,78,48));
                R(x+3,y+height-3,width-6,2,C(155,108,64));
                R(x+5,y-3,4,4,C(48,34,30));R(x+width-9,y-3,4,4,C(48,34,30));
                R(x+width/2-3,y+5,6,5,C(171,143,98));R(x+width/2-2,y+6,4,3,C(105,78,54));
            }
            Table(80,91,32,21);Table(145,109,32,21);Table(209,91,32,21);
            R(214,127,62,15,C(47,32,28));R(216,130,58,10,C(124,88,53));R(216,139,58,2,C(158,118,68));
            for(int x=222;x<272;x+=11){R(x,132,5,6,C(81,69,48));R(x+1,137,3,1,C(165,144,92));}
            R(41,115,30,29,C(59,40,33));R(44,119,24,22,C(117,84,67));R(45,132,22,8,C(185,173,143));R(44,119,24,12,C(88,99,81));
            R(84,128,12,16,C(77,53,36));R(85,140,10,2,C(145,103,60));
            // 침상의 접힌 모직 담요, 러그의 마름모 자수, 탁자 위 놋잔의 반사광.
            for(int y=120;y<130;y+=3) R(45,y,23,1,C(107,118,91));
            for(int x=139;x<184;x+=8)
                for(int j=-3;j<=3;j++) P(x+j,60+3-Mathf.Abs(j),C(189,145,87));
            for(int x=46;x<67;x+=4) P(x,137, C(218,208,171));
            foreach(var cup in new[]{new Vector2Int(95,97),new Vector2Int(160,115),new Vector2Int(224,97)})
            { R(cup.x,cup.y,5,5,C(84,71,54));R(cup.x,cup.y+4,5,1,C(200,172,112));R(cup.x+4,cup.y+1,2,2,C(149,118,81)); }
            _innArt=new Texture2D(w,h,TextureFormat.RGBA32,false){name="Blackriver Inn - room",filterMode=FilterMode.Point};
            _innArt.SetPixels32(pixels);_innArt.Apply(false,true);
            Draw(Child("널판과 가구 원화",root,Vector2.zero).gameObject,_innArt,new Rect(0,0,w,h),Vector2.one*.5f,-2);
            void Solid(string name,float x,float y,float width,float height)
            {
                var collider=Child(name,root,new Vector2(x,y)).gameObject.AddComponent<BoxCollider2D>();
                collider.size=new Vector2(width,height);
            }
            Solid("북쪽 벽",0,4.0f,17f,.7f);
            Solid("서쪽 벽",-8.3f,0,.65f,9f);Solid("동쪽 벽",8.3f,0,.65f,9f);
            Solid("남쪽 벽 왼쪽",-4.65f,-4.25f,7.1f,.5f);Solid("남쪽 벽 오른쪽",4.65f,-4.25f,7.1f,.5f);
            Solid("왼쪽 탁자",-4,0.7f,1.8f,1f);Solid("중앙 탁자",.05f,1.85f,1.8f,1f);Solid("오른쪽 탁자",4.05f,.7f,1.8f,1f);
            Solid("카운터",5.3f,2.8f,3.75f,.65f);Solid("침상",-6.5f,2.45f,1.75f,1.45f);
            Solid("장작 상자",-4.4f,2.85f,.7f,.8f);

            // 여관 주인의 독립 스프라이트. 카운터 앞에서 직접 상호작용할 수 있다.
            var person=new Color32[16*24];
            void PersonRect(int x,int y,int width,int height,Color32 c)
            { for(int yy=y;yy<y+height;yy++)for(int xx=x;xx<x+width;xx++)person[yy*16+xx]=c; }
            PersonRect(4,1,3,5,C(47,38,33));PersonRect(9,1,3,5,C(47,38,33));
            PersonRect(3,6,10,11,C(88,64,48));PersonRect(5,7,6,9,C(166,150,116));
            PersonRect(2,8,2,7,C(151,111,83));PersonRect(12,8,2,7,C(151,111,83));
            PersonRect(5,17,6,5,C(181,133,99));PersonRect(4,21,8,2,C(64,49,42));
            PersonRect(6,19,1,1,C(42,34,32));PersonRect(9,19,1,1,C(42,34,32));PersonRect(6,17,4,1,C(94,65,53));
            PersonRect(3,18,2,4,C(74,58,47));PersonRect(4,21,5,2,C(123,106,77));
            PersonRect(5,15,7,1,C(215,193,149));PersonRect(7,9,4,3,C(127,110,83));
            PersonRect(4,12,8,1,C(93,71,49));PersonRect(8,12,2,1,C(196,152,80));
            _innPerson=new Texture2D(16,24,TextureFormat.RGBA32,false){name="Innkeeper - Mira",filterMode=FilterMode.Point};
            _innPerson.SetPixels32(person);_innPerson.Apply(false,true);
            _innkeeper=Child("미라 · 여관 주인",root,new Vector2(5.9f,1.85f));
            Draw(_innkeeper.gameObject,_innPerson,new Rect(0,0,16,24),new Vector2(.5f,0),3);
            var door=RegionGraybox.InnDoor;
            _village.Add(AddEntrance(door.Id,door.Title,transform,_host.EntrancePosition(door.Id,door.X,door.Y)).gameObject);
            var exit=RegionGraybox.InnExit;
            AddEntrance(exit.Id,exit.Title,root,_host.EntrancePosition(exit.Id,exit.X,exit.Y));
            root.gameObject.SetActive(false);
        }

        private Texture2D _regionAtlas;
        private static readonly int[] TileKeys={0x675846,0x967957,0x807058,0x385a68,0x6e9291,0x635b52,0x343638,
            0xb08a60,0x776855,0x534638,0x9a8569,0x6c6657,0x493d34,0x9b8061};

        private void PaintBlock(Transform parent, string title, float x, float y,
            float width, float height, int rgb, int order)
        {
            // 배경 색상 ID는 지역 정의와 공유한다. 원화 픽셀 밀도를 유지하도록 반복해서 채운다.
            int index=System.Array.IndexOf(TileKeys,rgb);
            if (!_regionAtlas) _regionAtlas=Resources.Load<Texture2D>("VillageExpansion/RegionTiles");
            if (_regionAtlas && index>=0)
            {
                var patch=Child(title,parent,new Vector2(x,y));
                Draw(patch.gameObject,_regionAtlas,new Rect(index*32,0,32,32),Vector2.one*.5f,order);
                var render=patch.GetComponent<SpriteRenderer>();
                render.drawMode=SpriteDrawMode.Tiled;
                render.size=new Vector2(width,height);
                return;
            }
            if (!_grayboxTextures.TryGetValue(rgb, out var texture))
            {
                texture = new Texture2D(1, 1) { filterMode = FilterMode.Point };
                texture.SetPixel(0, 0, new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
                texture.Apply();
                _grayboxTextures.Add(rgb, texture);
            }
            var tile = Child(title, parent, new Vector2(x, y));
            Draw(tile.gameObject, texture, new Rect(0, 0, 1, 1), Vector2.one * .5f, order);
            tile.localScale = new Vector3(width * 16, height * 16, 1);
        }

        private static Transform Child(string title, Transform parent, Vector2 local)
        {
            var child = new GameObject(title).transform;
            child.SetParent(parent, false);
            child.localPosition = local;
            return child;
        }

        private Transform AddEntrance(string id, string title, Transform parent, Vector2 position)
        {
            var marker = Child(title, parent, position);
            Draw(marker.gameObject, _forestposts, new Rect(32, 0, 16, 24), new Vector2(.5f, 0), 3);
            _entrances.Add(id, marker);
            return marker;
        }

        internal Transform Entrance(string id) => id != null && _entrances.TryGetValue(id, out var marker)
            ? marker : null;

        private void Draw(GameObject target, Texture2D texture, Rect rect, Vector2 pivot, int order)
        {
            var sprite = Sprite.Create(texture, rect, pivot, 16, 0, SpriteMeshType.FullRect);
            _sprites.Add(sprite);
            var view = target.AddComponent<SpriteRenderer>();
            view.sprite = sprite;
            view.sortingOrder = order;
        }

        private bool Supports(string region) => _woods && (region == GameSession.StartRegionId ||
            region == GameSession.LegacyForestId || _areas.ContainsKey(region));

        private void Display(string region)
        {
            if (!Supports(region)) throw new System.InvalidOperationException("이 지역의 화면이 연결되지 않았습니다.");
            if (_visible == region) return;
            bool village = region == GameSession.StartRegionId;
            foreach (var obj in _village) if (obj) obj.SetActive(village);
            _woods.SetActive(region == GameSession.LegacyForestId);
            foreach (var area in _areas) area.Value.SetActive(area.Key == region);
            _yard.SetVillageMode(village);
            _visible = region;
            Physics2D.SyncTransforms();
        }

        private bool IsOpen(Vector2 position)
        {
            var feet = _player.GetComponent<CircleCollider2D>();
            float radius = feet.bounds.extents.x * .98f;
            Vector2 local = transform.InverseTransformPoint(position);
            // 외곽 벽 바깥은 겹치는 충돌체가 없어도 정상 위치가 아니다.
            if (_visible == GameSession.StartRegionId)
            {
                if (!VillageDistricts.CanStand(local.x, local.y, radius / transform.lossyScale.x)) return false;
            }
            else if (local.x < RegionGraybox.MinX || local.x > RegionGraybox.MaxX ||
                local.y < RegionGraybox.MinY || local.y > RegionGraybox.MaxY) return false;
            foreach (var hit in Physics2D.OverlapCircleAll(position, radius))
                if (!hit.isTrigger && hit.attachedRigidbody != _player) return false;
            return true;
        }

        /// <summary>숙박 후 실제 침상 옆의 통로에 배치한다. 지형이 바뀌어 막혔다면 현재 안전 위치를 유지한다.</summary>
        internal void WakeAtInn()
        {
            if (_visible != RegionGraybox.InnId) return;
            Vector2 position = transform.TransformPoint(new Vector2(-5.15f,1.85f));
            if (IsOpen(position)) Place(position);
        }

        private void Place(Vector2 position)
        {
            _player.linearVelocity = Vector2.zero;
            _player.position = position;
            Physics2D.SyncTransforms();
            _yard.SnapCamera();
        }

        // 도착 화면의 충돌체로 발 위치를 먼저 검사한다. 카메라는 성공 시에만 갱신한다.
        // 거절하면 오브젝트 표시만 원복하고, 플레이어와 시계에는 손대지 않는다.
        private bool CheckArrival(string region, Transform marker, out Vector2 position)
        {
            position = default;
            if (!marker || !Supports(region)) return false;
            string previous = _visible;
            Display(region);
            position = marker.position;
            if (IsOpen(position)) return true;
            Display(previous);
            return false;
        }

        internal bool MoveTo(bool forest)
        {
            if (!_woods || (forest ? _host.Session.CurrentRegionId != GameSession.StartRegionId ||
                _host.Session.World.GateBlocked : !_host.Session.InForest)) return false;
            string previous = _visible;
            var marker = forest ? _posts[2] : GetComponent<VillageSigns>().Post(3);
            if (!CheckArrival(forest ? GameSession.LegacyForestId : GameSession.StartRegionId, marker, out var position))
                return false;
            try
            {
                if (!_host.Session.Travel(forest, Minutes)) return false;
                Place(position);
                return true;
            }
            finally { if (_visible != _host.Session.CurrentRegionId) Display(previous); }
        }

        /// <summary>현재 지역의 실물 출입구와 도착 좌표를 확인해 같은 세션에서 이동한다.</summary>
        internal bool MoveThrough(string id)
        {
            var source = Entrance(id);
            if (!source || !source.gameObject.activeInHierarchy) return false;
            string previous = _visible;
            Vector2 position = default;
            try
            {
                // 임시 여울 다리는 열려 있다. 수위·화물 조건과 지도 단서는 후속 작업이 담당한다.
                var access = new RegionTravelAccess(fordPassable: _host.FordOpen);
                if (!_host.Session.Travel(id, access, arrival =>
                    CheckArrival(arrival.RegionId, Entrance(arrival.EntranceId), out position)))
                    return false;
                Place(position);
                return true;
            }
            finally
            {
                // 정상 승인 시 세션과 대상 화면은 같아야 한다. 예외 시 이전 표시를 돌려놓는다.
                if (_visible != _host.Session.CurrentRegionId) Display(previous);
            }
        }

        /// <summary>검증된 저장 위치로 이동한다. 막힌 좌표는 입구 또는 안전한 중심을 사용한다.</summary>
        internal bool RestorePosition(GameSession candidate, Vector2 local)
        {
            if (!Supports(candidate.CurrentRegionId))
                throw new System.NotSupportedException("이 지역의 화면 연결은 아직 지원되지 않습니다.");
            string previous = _visible;
            bool success = false;
            try
            {
                Display(candidate.CurrentRegionId);
                Vector2 position = transform.TransformPoint(local);
                bool blocked = !IsOpen(position);
                if (blocked)
                {
                    var entrance = Entrance(candidate.LastEntranceId);
                    position = entrance && IsOpen(entrance.position) ? (Vector2)entrance.position : (Vector2)transform.position;
                    if (!IsOpen(position)) throw new System.InvalidOperationException("안전한 복원 위치가 없습니다.");
                }
                Place(position);
                success = true;
                return blocked;
            }
            finally { if (!success) Display(previous); }
        }

        private void OnDestroy()
        {
            foreach (var sprite in _sprites) if (sprite) Destroy(sprite);
            if (_innArt) Destroy(_innArt);
            if (_innPerson) Destroy(_innPerson);
            foreach (var texture in _grayboxTextures.Values) if (texture) Destroy(texture);
        }
    }
}
