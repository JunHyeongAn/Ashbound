using System;
using Ashbound.Domain;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashbound.Unity
{
    /// <summary>마을 표지를 조사한다. Input System의 Hold 판정과 UI를 대상 선정 규칙에서 분리한다.</summary>
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(VillageSigns))]
    public sealed class VillageInteraction : MonoBehaviour
    {
        [SerializeField, Tooltip("조사 거리와 지점별 문구")] private InteractionSettings _interaction;
        private static readonly string[] Ids = { "market", "warehouse", "dock", "gate", "home", "ranger", "herbalist", "return" };
        private ForestTravel _travel;
        private VillageLife _life;
        private SessionHost _host;
        private Transform Post(string id)
        {
            if (id == null) return null;
            int i = Array.IndexOf(Ids, id);
            if (i >= 0 && i < 5) return _signs.Post(i);
            if (!_travel) return null;
            if (id == "npc.innkeeper") return _travel.Innkeeper;
            if (i >= 5) return _travel.Post(i - 5);
            if (_life && VillageLife.IsResident(id)) return _life.Actor(id);
            var link = _travel.Entrance(id);
            if (link) return link;
            var scenery = _travel.TownScenery ? _travel.TownScenery.Find(id) : null;
            if (scenery) return scenery;
            return _travel.Villagers ? _travel.Villagers.FindAwake(id) : null;
        }
        private readonly InteractionFocus _focus = new InteractionFocus();
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[8];
        private VillageSigns _signs;
        private Rigidbody2D _player;
        private InputAction _action;
        private string _notice;
        private bool _ambient;
        private float _until;
        private string _selected;
        private GUIStyle _style;
        private Font _font;
        private VillageDialogue _dialogueView;
        private VillageInventory _inventory;
        private GUIStyle _guideStyle, _guideHeading, _guideSmall, _markerStyle;
        private AudioSource _river, _effects, _footsteps;
        private AudioClip _riverClip, _bellClip, _inspectClip;
        private AudioClip[][] _surfaceSteps;
        private AudioLowPassFilter _stepFilter;
        private VillageSurface _lastSurface;
        private readonly System.Random _stepRandom = new System.Random();
        private int _previousStep = -1;
        private float _nextStepTime;
        private Vector2 _lastFoot;
        private float _stride;
        private bool _followGuide;
        private bool _heardHarborBell;
        private GrainQuestIntent _lastIntent;
        private Ashbound.Application.GameSession _guideSession;
        internal bool TracksGrain => _followGuide;
        internal void ToggleGrainTracking() => _followGuide = !_followGuide;

        /// <summary>유효한 Hold 완료 시 한 번 발생한다. 구독자는 비활성화 시 해제한다.</summary>
        public event Action<string> Inspected;

        /// <summary>현재 조사할 수 있는 지점 ID다. 대상이 없으면 null이다.</summary>
        public string CurrentId => _selected;

        /// <summary>Inspected 콜백 동안 대화 첫 문장으로 가져올 수 있는 조사 결과다.</summary>
        public string LastNote => _notice;

        private void Start()
        {
            _travel = GetComponent<ForestTravel>();
            _life = GetComponent<VillageLife>();
            _host = GetComponent<SessionHost>();
            _signs = GetComponent<VillageSigns>();
            var motor = GetComponentInChildren<PlayerMotor>();
            if (!_interaction || !motor || !_signs.enabled)
            {
                Debug.LogError("[AB-007] 플레이어·표지·조사 설정 연결을 확인하세요.", this);
                enabled = false;
                return;
            }
            _player = motor.GetComponent<Rigidbody2D>();
            _action = InputSystem.actions.FindAction("Player/Interact", true);
            Subscribe();
            _dialogueView = GetComponent<VillageDialogue>();
            _inventory = GetComponent<VillageInventory>();
            InitializeSound();
        }

        private void OnEnable()
        {
            if (_action != null) Subscribe();
        }

        private void Subscribe()
        {
            _action.started += Begin;
            _action.performed += Finish;
            _action.canceled += Cancel;
            _action.Enable();
        }

        private void OnDisable()
        {
            if (_action == null) return;
            _action.started -= Begin;
            _action.performed -= Finish;
            _action.canceled -= Cancel;
            _focus.Cancel();
            _selected = null;
            _notice = null;
        }

        private void Begin(InputAction.CallbackContext context)
        {
            Scan();
            _focus.Press();
            _ambient = false;
            _notice = null;
        }

        private void Cancel(InputAction.CallbackContext context) => _focus.Cancel();

        private void Finish(InputAction.CallbackContext context)
        {
            // 입력 콜백이 Update보다 먼저 실행될 수 있어 완료 시 물리 상태를 다시 확인한다.
            Scan();
            string id = _focus.Complete();
            if (id == null) return;
            if (_effects && _inspectClip) _effects.PlayOneShot(_inspectClip, .45f);
            if (id == "return")
            {
                _travel.MoveTo(false);
                _selected = null;
                return;
            }
            if (_travel && _travel.Entrance(id))
            {
                if (_travel.MoveThrough(id)) _selected = null;
                else
                {
                    _notice = "지금은 이 출입구를 이용할 수 없다.";
                    _until = Time.unscaledTime + _interaction.Seconds;
                }
                return;
            }
            if (_travel && ((_travel.TownScenery && _travel.TownScenery.TryDescribe(id, out _notice)) ||
                (_travel.Villagers && _travel.Villagers.TryDescribe(id, out _notice))))
            {
                _ambient = true;
                _until = Time.unscaledTime + Mathf.Max(id == "town_letter" ? 18 : id == "town_wharf" || id == "town_memorial" ? 10 : 5, _interaction.Seconds);
                return;
            }
            int index = Array.IndexOf(Ids, id);
            var post = Post(id);
            if (!post) return;
            if (id == "npc.innkeeper")
                _notice = "“어서 와요. 재 묻은 등불 여관이에요. 따뜻한 침상은 여덟 닢이랍니다.”";
            else if (VillageLife.IsResident(id))
                _notice = VillageStory.ResidentOpening(_host.Session.World, id);
            else
                _notice = index >= 0 && index < 5 ? _interaction.Note(index) : post.name;
            _until = Time.unscaledTime + _interaction.Seconds;
            Inspected?.Invoke(id);
        }

        private void Update()
        {
            UpdateVillageGuide();
            if (_action.enabled) Scan();
            else
            {
                _focus.Cancel();
                _selected = null;
                _notice = null;
            }
        }

        private void Scan()
        {
            float range = _interaction.Range;
            _focus.BeginScan(range);
            for (int i = 0; i < Ids.Length; i++)
                if (i >= 5 || !string.IsNullOrWhiteSpace(_interaction.Note(i)))
                    Consider(Ids[i], range);
            if (_life)
                for (int i = 0; i < 3; i++) Consider(VillageLife.ResidentId(i), range);
            if (_travel)
            {
                foreach (string id in _travel.TravelEntrances) Consider(id, range);
                Consider("npc.innkeeper",range);
                if (_travel.TownScenery)
                    foreach (string id in _travel.TownScenery.Markers) Consider(id, range);
                if (_travel.Villagers)
                    foreach (var npc in _travel.Villagers.Markers) Consider(npc.Id, range);
            }
            _focus.EndScan();
            if (_selected != _focus.Current && !_ambient) _notice = null;
            _selected = _focus.Current;
        }

        private void Consider(string id, float range)
        {
            Transform post = Post(id);
            if (!post || !post.gameObject.activeInHierarchy) return;
            Vector2 target = post.position;
            Vector2 delta = (target - _player.position) / transform.lossyScale.x;
            if (delta.sqrMagnitude <= range * range)
                _focus.Consider(id, delta.sqrMagnitude, ClearPath(target));
        }

        /// <summary>연출에서도 일반 대화 거리와 벽 검사 규칙을 그대로 적용한다.</summary>
        internal bool CanSpeakTo(string id)
        {
            var post = Post(id);
            if (!post || !_player || !post.gameObject.activeInHierarchy) return false;
            float range = _interaction.Range * transform.lossyScale.x;
            return ((Vector2)post.position - _player.position).sqrMagnitude <= range * range && ClearPath(post.position);
        }

        private bool ClearPath(Vector2 target)
        {
            // 선분 시작점에 있는 자기 발과 접근용 트리거만 무시한다.
            var filter = new ContactFilter2D { useTriggers = false };
            int count = Physics2D.Linecast(_player.position, target, filter, _hits);
            for (int i = 0; i < count; i++)
                if (_hits[i].rigidbody != _player) return false;
            return count < _hits.Length;
        }

        // 기존 F01의 실제 상태를 읽는 안내다. 미수락 CH01 사건을 강제로 추적하지 않는다.
        private bool InVillage => _host && _host.Session != null &&
            _host.Session.CurrentRegionId == Ashbound.Application.GameSession.StartRegionId;
        private bool GuideBlocked => (_dialogueView && _dialogueView.Locked) ||
            (_inventory && _inventory.BlocksGameplay);

        private void UpdateVillageGuide()
        {
            if (!InVillage)
            {
                if (_host && _host.Session != null && _host.Session.CurrentRegionId == RegionGraybox.InnId)
                { if (_river) _river.volume = 0; UpdateFootsteps(); return; }
                if (_river) _river.volume = 0;
                if (_footsteps && _footsteps.isPlaying) _footsteps.Stop();
                _stride = 0;
                return;
            }
            var world = _host.Session.World;
            if (_guideSession != _host.Session)
            {
                _guideSession = _host.Session;
                _lastIntent = world.GrainQuest;
                _followGuide = world.GrainErrandActive;
                _heardHarborBell = false;
                _stride = 0;
                if (_player) _lastFoot = _player.position;
            }
            if (_lastIntent != world.GrainQuest)
            {
                _lastIntent = world.GrainQuest;
                _followGuide = world.GrainQuest == GrainQuestIntent.Accepted;
            }
            // 결과 알림에 종을 쓰지 않는다. 종은 나루 세계 사건에서만 울린다.
            UpdateFootsteps();
            var dock = Post("dock");
            if (!_river || !dock || !_player) return;
            float distance = Vector2.Distance(_player.position, dock.position) / Mathf.Max(.01f, transform.lossyScale.x);
            _river.volume = Mathf.MoveTowards(_river.volume, .22f * Mathf.Clamp01(1f - distance / 13f), Time.unscaledDeltaTime * .3f);
            if (!_heardHarborBell && !GuideBlocked && HarborStory.BoatPresent(world.Clock.AbsoluteMinute) && distance < 11f)
            {
                _heardHarborBell = true;
                if (_effects && _bellClip) _effects.PlayOneShot(_bellClip, .25f);
            }
        }

        private void UpdateFootsteps()
        {
            if (!_player) return;
            Vector2 now = _player.position;
            float distance = Vector2.Distance(now, _lastFoot) / Mathf.Max(.01f, transform.lossyScale.x);
            _lastFoot = now;
            // 재로드·수면·지역 이동 시 좌표 점프는 발소리로 처리하지 않는다.
            if (GuideBlocked || distance > 1f)
            {
                _stride = 0;
                if (_footsteps && _footsteps.isPlaying) _footsteps.Stop();
                return;
            }
            if (distance <= .001f) return;
            _stride += distance;
            const float stepDistance = .95f;
            _stride = Mathf.Min(_stride, stepDistance);
            if (_stride < stepDistance || Time.unscaledTime < _nextStepTime ||
                !_footsteps || _footsteps.isPlaying || _surfaceSteps == null) return;
            Vector2 local = transform.InverseTransformPoint(now);
            var surface = _host.Session.CurrentRegionId == RegionGraybox.InnId ? VillageSurface.Wood : VillageDistricts.SurfaceAt(local.x,local.y);
            var clips = _surfaceSteps[(int)surface];
            if (clips == null || clips.Length == 0) { _stride = 0; return; }
            if (_lastSurface != surface) { _previousStep = -1; _lastSurface = surface; }
            _stride = 0;
            _nextStepTime = Time.unscaledTime + .27f;
            int index = _stepRandom.Next(clips.Length);
            if (index == _previousStep && clips.Length > 1) index = (index + 1) % clips.Length;
            _previousStep = index;
            _footsteps.pitch = .96f + (float)_stepRandom.NextDouble() * .10f;
            float volume = surface == VillageSurface.Grass ? .15f : surface == VillageSurface.Dirt ? .12f : .13f;
            _footsteps.volume = volume * (.9f + (float)_stepRandom.NextDouble() * .2f);
            if (_stepFilter) _stepFilter.cutoffFrequency = surface == VillageSurface.Grass ? 5200f :
                surface == VillageSurface.Dirt ? 2900f : surface == VillageSurface.Wood ? 2800f : 2200f;
            _footsteps.clip = clips[index];
            _footsteps.Play();
        }

        // 임시 합성 음향: 외부 저작물 없이 반복 재생되는 강물과 짧은 금속 종, 조사 피드백.
        private static AudioClip MakeSound(string name, int kind, float seconds)
        {
            const int rate = 22050;
            int size = Mathf.RoundToInt(rate * seconds);
            var samples = new float[size];
            var random = new System.Random(617 + kind);
            float smooth = 0;
            for (int i = 0; i < size; i++)
            {
                float t = i / (float)rate;
                float noise = (float)(random.NextDouble() * 2 - 1);
                smooth = .94f * smooth + .06f * noise;
                if (kind == 0)
                {
                    float wave = .55f + .25f * Mathf.Sin(2 * Mathf.PI * t / 2.1f);
                    float edge = Mathf.Clamp01(Mathf.Min(t, seconds - t) * 8f);
                    samples[i] = (smooth * .7f + noise * .025f) * wave * edge;
                }
                else if (kind == 1)
                    samples[i] = (.36f * Mathf.Sin(2 * Mathf.PI * 196f * t) +
                        .14f * Mathf.Sin(2 * Mathf.PI * 493f * t)) * Mathf.Exp(-3.6f * t) * Mathf.Clamp01(t * 100);
                else
                    samples[i] = .22f * Mathf.Sin(2 * Mathf.PI * (430f * t - 350f * t * t)) *
                        Mathf.Exp(-18f * t) * Mathf.Clamp01(t * 120);
            }
            var clip = AudioClip.Create(name, size, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void InitializeSound()
        {
            _riverClip = MakeSound("나루 강물 임시 환경음", 0, 6f);
            _bellClip = MakeSound("나루 종 임시 효과음", 1, 1.8f);
            _inspectClip = MakeSound("조사 임시 효과음", 2, .22f);

            _river = gameObject.AddComponent<AudioSource>();
            _river.playOnAwake = false;
            _river.spatialBlend = 0;
            _river.clip = _riverClip;
            _river.loop = true;
            _river.volume = 0;
            _river.Play();
            _effects = gameObject.AddComponent<AudioSource>();
            _effects.playOnAwake = false;
            _effects.spatialBlend = 0;

            // 원본 발소리 에셋만 사용한다. 에셋 누락 시 거친 합성음을 재생하지 않는다.
            var allSteps = Resources.LoadAll<AudioClip>("Footsteps");
            System.Array.Sort(allSteps, (a,b) => string.CompareOrdinal(a.name,b.name));
            _surfaceSteps = new AudioClip[4][];
            _surfaceSteps[(int)VillageSurface.Grass] = System.Array.FindAll(allSteps, a => a.name.StartsWith("footstep_grass_", StringComparison.Ordinal));
            _surfaceSteps[(int)VillageSurface.Dirt] = System.Array.FindAll(allSteps, a => a.name.StartsWith("footstep_dirt_", StringComparison.Ordinal));
            _surfaceSteps[(int)VillageSurface.Stone] = System.Array.FindAll(allSteps, a => a.name.StartsWith("footstep", StringComparison.Ordinal) && !a.name.Contains("_"));
            _surfaceSteps[(int)VillageSurface.Wood] = System.Array.FindAll(allSteps, a => a.name.StartsWith("footstep_wood_", StringComparison.Ordinal));
            var footstepChannel = new GameObject("여행자 발소리");
            footstepChannel.transform.SetParent(transform, false);
            _footsteps = footstepChannel.AddComponent<AudioSource>();
            _footsteps.playOnAwake = false;
            _footsteps.loop = false;
            _footsteps.spatialBlend = 0;
            _footsteps.volume = .14f;
            _stepFilter = footstepChannel.AddComponent<AudioLowPassFilter>();
            _stepFilter.cutoffFrequency = 2200f;
            _stepFilter.lowpassResonanceQ = 1f;
            for (int i=0; i<_surfaceSteps.Length; i++)
                if (_surfaceSteps[i].Length == 0) Debug.LogWarning("[Audio] 지면 발소리 누락: " + (VillageSurface)i, this);
        }

        private string GrainGuideText(WorldState w, out string target)
        {
            target = null;
            if (w.GrainErrandActive)
            {
                switch (w.GrainErrand)
                {
                    case GrainErrandStage.None:
                        target = Post("npc.boatman") ? "npc.boatman" : "dock";
                        return "동쪽 부두의 뱃사공에게 나루 보관분 장부를 받기";
                    case GrainErrandStage.Manifest:
                        target = Post("npc.guard") ? "npc.guard" : "gate";
                        return "북문 경비에게 장부를 보여 주기";
                    case GrainErrandStage.Permit:
                        target = "warehouse";
                        return "창고 앞에 내놓은 밀가루 포대 가져오기";
                    case GrainErrandStage.Carrying:
                        target = Post("npc.baker") ? "npc.baker" : null;
                        return target == null ? "제빵사가 돌아오면 밀가루 포대 전해 주기" : "제빵사에게 밀가루 포대 전해 주기";
                }
            }
            return "";
        }

        private string HomewardGuideText(WorldState w, out string target)
        {
            target = null;
            string region = _host.Session.CurrentRegionId;
            if (InVillage)
            {
                bool boat = Post("npc.boatman") && Post("npc.boatman").gameObject.activeInHierarchy;
                bool guard = Post("npc.guard") && Post("npc.guard").gameObject.activeInHierarchy;
                switch (HarborStory.HomewardAt(w,boat,guard))
                {
                    case HomewardStep.AskBoatman:
                        target = "npc.boatman";
                        return w.KnowsHarbor(HarborEvidence.Letter) ? "뱃사공에게 편지를 보여 주고 돌목으로 가는 길 묻기" : "부두의 뱃사공에게 돌목으로 가는 길 묻기";
                    case HomewardStep.AskGuard:
                        target = "npc.guard";
                        return "경비에게 돌목으로 가는 길 묻기";
                    default:
                        target = ForestTravel.ToCrossroads;
                        return "남쪽 출구를 통해 갈림길로 이동하기";
                }
            }
            if (region == RegionGraybox.InnId) { target = "village_inn_b"; return "여관 밖으로 나가 돌목으로 가는 길 이어가기"; }
            if (region == ForestTravel.Crossroads) { target = "crossroads_mountain_a"; return "갈림길 왼쪽의 산길로 이동하기"; }
            if (region == "mountain_path") { target = "mountain_inn_a"; return "산길을 따라 고개 숙소로 이동하기"; }
            if (region == "pass_inn") return "고개 숙소 도착 · 돌목 방면 다음 구간 제작 중";
            if (region == Ashbound.Application.GameSession.LegacyForestId) { target = "return"; return "나루로 돌아가 남쪽 갈림길로 이동하기"; }
            if (region == "river_ford") { target = "crossroads_ford_b"; return "갈림길로 돌아가 산길 찾기"; }
            return "갈림길을 찾아 산길 방면으로 여행하기";
        }

        private void DrawMarker(string id, string glyph, bool tracked)
        {
            var post = Post(id);
            var camera = Camera.main;
            if (!post || !post.gameObject.activeInHierarchy || !camera || !_player) return;
            float scale = Mathf.Max(.01f, transform.lossyScale.x);
            if (!tracked && Vector2.Distance(_player.position, post.position) > 8f * scale) return;
            var p = camera.WorldToScreenPoint(post.position + Vector3.up * (1.65f * scale));
            if (p.z < 0) return;
            float x = p.x, y = Screen.height - p.y;
            bool offscreen = x < 26 || x > Screen.width - 26 || y < 26 || y > Screen.height - 95;
            if (offscreen && !tracked) return;
            if (offscreen)
            {
                // 가장자리 표식은 알려진 목표의 상대 방향만 가리킨다.
                glyph = x < 26 ? "‹" : x > Screen.width - 26 ? "›" : y < 26 ? "↑" : "↓";
                x = Mathf.Clamp(x, 26, Screen.width - 26);
                y = Mathf.Clamp(y, 26, Screen.height - 95);
            }
            var rect = new Rect(x - 13, y - 13, 26, 26);
            Color old = GUI.color;
            GUI.color = new Color32(26, 23, 27, 230);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
            _markerStyle.normal.textColor = tracked ? new Color32(255, 219, 135, 255) : new Color32(226, 163, 72, 255);
            GUI.Label(rect, glyph, _markerStyle);
        }

        private void DrawVillageGuide()
        {
            if (!_host || _host.Session == null || GuideBlocked || Event.current.type != EventType.Repaint) return;
            if (_guideStyle == null)
            {
                _guideStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true, padding = new RectOffset(10,10,3,3) };
                _guideHeading = new GUIStyle(_guideStyle) { fontSize = 18, fontStyle = FontStyle.Bold };
                _guideSmall = new GUIStyle(_guideStyle) { fontSize = 14 };
                _markerStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                if (_font) { _guideStyle.font = _font; _guideHeading.font = _font; _guideSmall.font = _font; _markerStyle.font = _font; }
                _guideHeading.normal.textColor = new Color32(245,207,142,255);
                _guideStyle.normal.textColor = new Color32(241,233,217,255);
                _guideSmall.normal.textColor = new Color32(185,178,164,255);
            }
            var w = _host.Session.World;
            string main = HomewardGuideText(w,out string target);
            string side = InVillage && w.GrainErrandActive && _followGuide ? GrainGuideText(w,out _) : "";
            string sideTarget = null;
            if (!string.IsNullOrEmpty(side)) GrainGuideText(w,out sideTarget);
            float width = Mathf.Min(386,Screen.width*.48f);
            float fontScale = Mathf.Clamp(Screen.height/720f,.8f,1.3f);
            _guideStyle.fontSize = Mathf.RoundToInt(18*fontScale);
            _guideHeading.fontSize = Mathf.RoundToInt(17*fontScale);
            _guideSmall.fontSize = Mathf.RoundToInt(14*fontScale);
            string detail = w.KnowsHarbor(HarborEvidence.Letter) ? "단서: 돌목의 윤슬에게 온 편지" : "고향에서 가족의 흔적을 찾는다";
            float titleH = _guideHeading.CalcHeight(new GUIContent("주 여정 · 재 아래의 주소"),width);
            float mainH = _guideStyle.CalcHeight(new GUIContent(main),width);
            float detailH = _guideSmall.CalcHeight(new GUIContent(detail),width);
            float sideH = string.IsNullOrEmpty(side) ? 0 : titleH + _guideStyle.CalcHeight(new GUIContent(side),width)+8;
            var panel = new Rect(Screen.width-width-12,12,width,titleH+mainH+detailH+sideH+12);
            Color old = GUI.color;
            GUI.color = new Color32(25,24,29,228);
            GUI.DrawTexture(panel,Texture2D.whiteTexture);
            GUI.color = new Color32(175,137,76,255);
            GUI.DrawTexture(new Rect(panel.x,panel.y,3,panel.height),Texture2D.whiteTexture);
            GUI.color = old;
            float y = panel.y+4;
            GUI.Label(new Rect(panel.x,y,width,titleH),"주 여정 · 재 아래의 주소",_guideHeading); y+=titleH;
            GUI.Label(new Rect(panel.x,y,width,mainH),main,_guideStyle); y+=mainH;
            GUI.Label(new Rect(panel.x,y,width,detailH),detail,_guideSmall); y+=detailH;
            if (sideH>0)
            {
                y+=4;
                GUI.Label(new Rect(panel.x,y,width,titleH),"부가 의뢰 · 마지막 곡물",_guideHeading); y+=titleH;
                GUI.Label(new Rect(panel.x,y,width,sideH-titleH-8),side,_guideStyle);
            }
            if (target != null) DrawMarker(target,"◆",true);
            if (sideTarget != null && sideTarget != target) DrawMarker(sideTarget,"◇",true);
        }

        private void OnGUI()
        {
            if (_dialogueView && _dialogueView.OpeningActive) return;
            if (_font == null)
                _font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 16);
            DrawVillageGuide();
            var selected = Post(_selected);
            bool showNotice = _notice != null && Time.unscaledTime < _until;
            if (!selected && !(_ambient && showNotice)) return;
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = 16 };
                if (_font) _style.font = _font;
            }
            string key = _action.activeControl?.device is Gamepad ? "Y / △" : "E";
            bool npc = _selected != null && (_selected == "npc.innkeeper" || VillageLife.IsResident(_selected) ||
                (_travel && _travel.Villagers && _travel.Villagers.FindAwake(_selected)));
            string title = VillageLife.IsResident(_selected) ? VillageLife.ResidentName(_selected) : selected ? selected.name : "";
            string label = showNotice
                ? _notice : $"[ {key} 길게 ]   {title} {(npc ? "말 걸기" : "살펴보기")}";
            float w = Mathf.Min(showNotice ? 660 : 470, Screen.width - 16);
            float height = Mathf.Max(64,_style.CalcHeight(new GUIContent(label),w-16)+18);
            height = Mathf.Min(height,Screen.height*.45f);
            GUI.Box(new Rect((Screen.width-w)/2, Screen.height-height-18, w, height), label, _style);
        }

        private void OnDestroy()
        {
            if (_river) Destroy(_river);
            if (_effects) Destroy(_effects);
            if (_riverClip) Destroy(_riverClip);
            if (_bellClip) Destroy(_bellClip);
            if (_inspectClip) Destroy(_inspectClip);
            if (_footsteps) Destroy(_footsteps.gameObject);
            if (_font) Destroy(_font);
        }
    }
}
