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
                _until = Time.unscaledTime + Mathf.Max(4, _interaction.Seconds);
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

        private bool ClearPath(Vector2 target)
        {
            // 선분 시작점에 있는 자기 발과 접근용 트리거만 무시한다.
            var filter = new ContactFilter2D { useTriggers = false };
            int count = Physics2D.Linecast(_player.position, target, filter, _hits);
            for (int i = 0; i < count; i++)
                if (_hits[i].rigidbody != _player) return false;
            return count < _hits.Length;
        }

        private void OnGUI()
        {
            var selected = Post(_selected);
            bool showNotice = _notice != null && Time.unscaledTime < _until;
            if (!selected && !(_ambient && showNotice)) return;
            if (_style == null)
            {
                _font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 16);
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
            if (_font) Destroy(_font);
        }
    }
}
