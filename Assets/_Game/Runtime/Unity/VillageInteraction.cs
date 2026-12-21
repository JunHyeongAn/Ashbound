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
        private GUIStyle _guideStyle, _markerStyle;
        private AudioSource _river, _effects, _footsteps;
        private AudioClip _riverClip, _bellClip, _inspectClip;
        private AudioClip[] _stepClips;
        private readonly System.Random _stepRandom = new System.Random();
        private int _previousStep = -1;
        private float _nextStepTime;
        private Vector2 _lastFoot;
        private float _stride;
        private bool _followGuide;
        private bool _nearRiver;
        private GrainRoute _lastRoute;
        private GrainQuestIntent _lastIntent;
        private bool _lastApplied;
        private Ashbound.Application.GameSession _guideSession;
        private const string LetterClue = "불에 그슬린 봉투 · 사흘 전 발신. 수취인 윤슬은 십이 년 전 대화재의 사망자 명부에 올라 있다. 주소 한 줄과 말린 배꽃 한 송이가 남아 있다.";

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
                if (id == "town_wharf" && _host && _host.Session != null)
                {
                    // CH01의 첫 발견만 기록한다. 읽기만 해도 의뢰 수락이나 운송은 발생하지 않는다.
                    _host.Session.World.Events.Discover(WorldEventLedger.SaltWagon, WorldEventLedger.Letter);
                    _notice = LetterClue;
                }
                _ambient = true;
                _until = Time.unscaledTime + Mathf.Max(id == "town_wharf" ? 10 : 4, _interaction.Seconds);
                return;
            }
            int index = Array.IndexOf(Ids, id);
            var post = Post(id);
            if (!post) return;
            if (VillageLife.IsResident(id))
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
                if (_river) _river.volume = 0;
                if (_footsteps && _footsteps.isPlaying) _footsteps.Stop();
                _stride = 0;
                _nearRiver = false;
                return;
            }
            var world = _host.Session.World;
            if (_guideSession != _host.Session)
            {
                _guideSession = _host.Session;
                _lastRoute = world.Route;
                _lastApplied = world.Applied;
                _lastIntent = world.GrainQuest;
                _followGuide = world.Route == GrainRoute.Open && world.GrainQuest == GrainQuestIntent.Accepted;
                _nearRiver = false;
                _stride = 0;
                if (_player) _lastFoot = _player.position;
            }
            if (_lastIntent != world.GrainQuest)
            {
                _lastIntent = world.GrainQuest;
                _followGuide = world.GrainQuest == GrainQuestIntent.Accepted;
            }
            if (!GuideBlocked && Keyboard.current?.jKey.wasPressedThisFrame == true)
            {
                _followGuide = !_followGuide;
            }
            if (!GuideBlocked && (_lastRoute != world.Route || _lastApplied != world.Applied))
            {
                if (_effects && _bellClip) _effects.PlayOneShot(_bellClip, .35f);
                _lastRoute = world.Route;
                _lastApplied = world.Applied;
            }
            UpdateFootsteps();
            var dock = Post("dock");
            if (!_river || !dock || !_player) return;
            float distance = Vector2.Distance(_player.position, dock.position) / Mathf.Max(.01f, transform.lossyScale.x);
            _river.volume = Mathf.MoveTowards(_river.volume, .22f * Mathf.Clamp01(1f - distance / 13f), Time.unscaledDeltaTime * .3f);
            if (!_nearRiver && distance < 6f && !GuideBlocked)
            {
                _nearRiver = true;
                if (_effects && _bellClip) _effects.PlayOneShot(_bellClip, .22f);
            }
            if (distance > 9f) _nearRiver = false;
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
                !_footsteps || _footsteps.isPlaying || _stepClips == null || _stepClips.Length == 0) return;
            _stride = 0;
            _nextStepTime = Time.unscaledTime + .27f;
            int index = _stepRandom.Next(_stepClips.Length);
            if (index == _previousStep && _stepClips.Length > 1) index = (index + 1) % _stepClips.Length;
            _previousStep = index;
            _footsteps.pitch = .93f + (float)_stepRandom.NextDouble() * .10f;
            _footsteps.volume = .12f + (float)_stepRandom.NextDouble() * .04f;
            _footsteps.clip = _stepClips[index];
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
            _stepClips = Resources.LoadAll<AudioClip>("Footsteps");
            System.Array.Sort(_stepClips, (a, b) => string.CompareOrdinal(a.name, b.name));
            var footstepChannel = new GameObject("여행자 발소리");
            footstepChannel.transform.SetParent(transform, false);
            _footsteps = footstepChannel.AddComponent<AudioSource>();
            _footsteps.playOnAwake = false;
            _footsteps.loop = false;
            _footsteps.spatialBlend = 0;
            _footsteps.volume = .14f;
            var lowPass = footstepChannel.AddComponent<AudioLowPassFilter>();
            lowPass.cutoffFrequency = 2200f;
            lowPass.lowpassResonanceQ = 1f;
            if (_stepClips.Length == 0) Debug.LogWarning("[Audio] Footsteps 리소스가 없습니다.", this);
        }

        private string GuideText(WorldState w, out string target)
        {
            if (w.Route == GrainRoute.Open)
            {
                switch (w.GrainQuest)
                {
                    case GrainQuestIntent.Accepted:
                        target = Post("npc.boatman") ? "npc.boatman" : "warehouse";
                        return $"[진행 중] 마지막 곡물 · {w.Rules.Deadline / 60:00}:00 마감\n동쪽 부두의 뱃사공과 대화해 공식 운송을 승인하거나, 창고의 봉인을 끊어 주민에게 곡물을 나눠 준다. 둘 중 하나만 결정하면 완료.";
                    case GrainQuestIntent.Declined:
                        target = ForestTravel.ToCrossroads;
                        return "의뢰를 맡지 않았다. 자유롭게 마을을 둘러보거나 남쪽 갈림길로 떠날 수 있다. 마음이 바뀌면 마감 전에 제빵사에게 다시 말하자.";
                    case GrainQuestIntent.Offered:
                        target = Post("npc.baker") ? "npc.baker" : "market";
                        return "[제안] 마지막 곡물\n제빵사는 곡물이 모자라 도움을 구하고 있다. 대화에서 도울지 결정하자. 빵을 살 필요는 없다.";
                    default:
                        target = Post("npc.baker") ? "npc.baker" : "market";
                        return "시장의 제빵사에게 말을 걸어 보자. 도움을 구하고 있는 듯하다.";
                }
            }
            target = ForestTravel.ToCrossroads;
            string prefix = w.GrainQuest == GrainQuestIntent.Accepted && w.Route != GrainRoute.Missed
                ? "[완료] 마지막 곡물\n" : "마지막 곡물 · 사건 종료\n";
            if (w.Route == GrainRoute.Share)
                return prefix + "주민 몫을 지켰다. 제빵사가 고마워할 것이다. 북문은 제재 대상이니 남쪽 갈림길의 이정표로 여행을 계속하자.";
            if (w.Route == GrainRoute.Ship)
                return prefix + "정식 운송을 승인했다. 북문 또는 남쪽 갈림길로 지금 떠날 수 있다. 시장의 변화는 원할 때 확인하자.";
            return prefix + "마감 전에 결정하지 않아 곡물을 구하지 못했다. 남쪽 갈림길로 여행을 계속할 수 있다.";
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
            if (!InVillage || GuideBlocked || Event.current.type != EventType.Repaint) return;
            if (_guideStyle == null)
            {
                _guideStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true, padding = new RectOffset(9, 9, 5, 5) };
                _markerStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                if (_font) { _guideStyle.font = _font; _markerStyle.font = _font; }
            }
            var w = _host.Session.World;
            string body = GuideText(w, out string target);
            var salt = w.Events.Find(WorldEventLedger.SaltWagon);
            bool letterKnown = salt != null && salt.FirstSource == WorldEventLedger.Letter;
            bool introduction = w.Route == GrainRoute.Open && w.GrainQuest == GrainQuestIntent.Unknown;
            string clue = introduction
                ? "WASD 이동 · E 길게 대화"
                : letterKnown
                    ? "발견한 단서: 그을린 편지 · 윤슬 / 말린 배꽃."
                    : w.Route != GrainRoute.Open
                        ? "남쪽 갈림길은 북문과 별개다. 이정표에서 E를 길게 눌러 이동."
                        : "대화 E 길게 · 의뢰 수락은 선택 사항";
            float width = Mathf.Min(410, Screen.width * .48f);
            float bodyHeight = introduction ? 116 : 105;
            var panel = new Rect(Screen.width - width - 10, 10, width, bodyHeight + 116);
            Color old = GUI.color;
            GUI.color = new Color32(27, 25, 31, 230);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = old;
            _guideStyle.normal.textColor = new Color32(245, 207, 142, 255);
            GUI.Label(new Rect(panel.x, panel.y, width, 30), introduction ? "ASHBOUND · 검은 강 나루에 도착하다" : "여행자의 기록", _guideStyle);
            _guideStyle.normal.textColor = new Color32(232, 223, 205, 255);
            GUI.Label(new Rect(panel.x, panel.y + 28, width, bodyHeight), body, _guideStyle);
            _guideStyle.normal.textColor = new Color32(192, 186, 168, 255);
            GUI.Label(new Rect(panel.x, panel.y + 28 + bodyHeight, width, 58), clue, _guideStyle);
            GUI.Label(new Rect(panel.x, panel.y + 86 + bodyHeight, width, 30),
                _followGuide ? "J  길 안내 끄기" : "J  길 안내 켜기 · E 길게 조사", _guideStyle);
            if (introduction || (w.Route == GrainRoute.Open && w.GrainQuest == GrainQuestIntent.Offered))
            {
                // 첫 방문 안내는 사건 수락이 아니다. 부탁할 실제 주민 하나만 알려 준다.
                DrawMarker(target, "!", true);
            }
            else if (w.Route == GrainRoute.Open && w.GrainQuest == GrainQuestIntent.Accepted && _followGuide)
            {
                DrawMarker(target, "◆", true);
                if (target != "warehouse") DrawMarker("warehouse", "◆", false);
            }
            else if (_followGuide) DrawMarker(target, "◆", true);
            if (!introduction && salt != null && salt.PlayerStatus == PlayerEventStatus.Undiscovered)
                DrawMarker("town_wharf", "?", false);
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
            bool npc = _selected != null && (VillageLife.IsResident(_selected) ||
                (_travel && _travel.Villagers && _travel.Villagers.FindAwake(_selected)));
            string title = VillageLife.IsResident(_selected) ? VillageLife.ResidentName(_selected) : selected ? selected.name : "";
            string label = showNotice
                ? _notice : $"[ {key} 길게 ]   {title} {(npc ? "말 걸기" : "살펴보기")}";
            float w = Mathf.Min(470, Screen.width - 16);
            GUI.Box(new Rect((Screen.width-w)/2, Screen.height-82, w, 64), label, _style);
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
