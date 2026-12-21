using System.Collections.Generic;
using Ashbound.Domain;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Ashbound.Unity
{
    /// <summary>조사 결과를 두 질문으로 확장하고 대화가 끝나면 이전 입력 상태를 복구한다.</summary>
    [DefaultExecutionOrder(300)]
    [RequireComponent(typeof(VillageInteraction))]
    public sealed class VillageDialogue : MonoBehaviour
    {
        [SerializeField, Tooltip("입구별 질문과 답변")] private DialogueSettings _dialogue;
        private readonly List<InputAction> _playerBefore = new List<InputAction>();
        private readonly List<InputAction> _uiBefore = new List<InputAction>();
        private DialogueFlow _flow = new DialogueFlow();
        private VillageInteraction _interaction;
        private PlayerMotor _motor;
        private InputActionMap _player, _ui;
        private InputAction _navigate, _submit, _cancel, _click, _point, _attack, _inspect;
        private DialogueSettings.Entry _entry;
        private List<string> _pages;
        private int _page, _questions;
        private bool HasPage => _result == null && !_confirm && _flow.Selected < _questions && _pages != null && _page < _pages.Count;
        private bool HasNext => HasPage && _page + 1 < _pages.Count;
        private string _opening, _place, _result;
        private SessionHost _host;
        private VillageCommand _command;
        private bool Speaking => VillageLife.IsResident(_place) || _place == "npc.innkeeper";
        internal string CurrentSpeaker => Locked && Speaking ? _place : null;

        private VillageCommand ActionAt(string target) => target == "npc.innkeeper" && _host.Session.CurrentRegionId == RegionGraybox.InnId
            ? VillageCommand.Lodge : VillageStory.PlayAction(World, target);

        private int QuestionCount(string target)
        {
            if (target == "npc.innkeeper") return 2;
            if (target == "warehouse" && ActionAt(target) == VillageCommand.CollectSack) return 0;
            if (target == "npc.baker")
            {
                if (World.GrainErrand == GrainErrandStage.Carrying) return 0;
                return 2;
            }
            if (target == "npc.boatman") return 2;
            if (target == "npc.guard") return 2;
            return 2;
        }
        private bool _confirm, _lodged;
        private int _confirmIndex;
        private WorldState World => _host.Session.World;

        /// <summary>대화 종료 후 안정된 시점에 한 번 호출한다.</summary>
        public event System.Action Closed;
        private bool _motorWasEnabled, _neutral;
        private int _openedFrame;
        private bool _releasedOnce;
        private GUIStyle _style;
        private Font _font;

        /// <summary>대화 종료 후 키를 놓기 전까지도 게임 진행을 정지한다.</summary>
        public bool Locked => _flow.Locked || OpeningActive;

        /// <summary>첫 도착 연출의 입력 잠금. 기존 대화 잠금과 동일하게 세계 시계를 멈춘다.</summary>
        internal bool OpeningActive { get; private set; }

        /// <summary>표시 중인 단계를 확인한다. 저장 파일에는 기록하지 않는다.</summary>
        public DialogueFlow.Stage Stage => _flow.State;

        private void Start()
        {
            _host = GetComponent<SessionHost>();
            _interaction = GetComponent<VillageInteraction>();
            _motor = GetComponentInChildren<PlayerMotor>();
            _player = InputSystem.actions.FindActionMap("Player", true);
            _ui = InputSystem.actions.FindActionMap("UI", true);
            _navigate = _ui.FindAction("Navigate", true);
            _submit = _ui.FindAction("Submit", true);
            _cancel = _ui.FindAction("Cancel", true);
            _point = _ui.FindAction("Point", true);
            _click = _ui.FindAction("Click", true);
            _attack = _player.FindAction("Attack", true);
            _inspect = _player.FindAction("Interact", true);
            _interaction.Inspected += Open;
        }

        private void OnEnable()
        {
            if (_interaction) _interaction.Inspected += Open;
        }

        private static void Capture(InputActionMap map, List<InputAction> active)
        {
            active.Clear();
            foreach (var action in map.actions)
                if (action.enabled) active.Add(action);
        }

        // 같은 대화에서 구매·수면으로 조건이 바뀔 수 있으므로 질문을 선택할 때 평가한다.
        private void EvaluateReplies(int question)
        {
            try
            {
                if (_place == "npc.baker")
                {
                    _pages = new List<string> { VillageStory.BakerReply(World, question) };
                    return;
                }
                if (_place == "npc.boatman" || _place == "npc.guard")
                {
                    string reply;
                    if (_place == "npc.guard" && question == 1)
                        reply = "“열여섯에 성문을 지키기 시작했지. 불이 났던 해엔 피난민을 들여보낼 수 없다는 명령을 받았어. 다시 그런 명령을 받고 싶진 않군.”";
                    else if (_place == "npc.boatman" && question == 1)
                    {
                        World.LearnHarbor(HarborEvidence.Boatman);
                        reply = HarborStory.BoatmanText;
                        if (!World.KnowsHarbor(HarborEvidence.Letter))
                            reply += " “잔교 남쪽에 반송 우편물이 떨어졌더군.”";
                    }
                    else
                    {
                        World.LearnHarbor(HarborEvidence.Road);
                        reply = HarborStory.RoadText;
                        if (_place == "npc.boatman" && World.KnowsHarbor(HarborEvidence.Letter))
                            reply += " “돌목 앞으로 온 편지라고? 그곳에 아직 사람이 있는 모양이군. 소중히 챙겨 가게.”";
                        else if (_place == "npc.boatman")
                            reply += " “잔교 남쪽에 반송 우편물이 떨어졌더군. 혹시 고향 소식일지 모르니 살펴봐.”";
                    }
                    _pages = new List<string> { reply };
                    return;
                }
                if (_place == "warehouse")
                {
                    _pages = new List<string> { question == 0 ? "붉은 밀랍에 경비대 문장이 찍혀 있다." : "포대의 짚끈에는 선적분과 보관분을 구분하는 표시가 묶여 있다." };
                    return;
                }
                _pages = _entry.Pages(World, _place, question, _opening);
            }
            catch (System.ArgumentException error)
            {
                Debug.LogWarning($"[AB-015] {_place} · {error.Message} 기본 답변을 사용합니다.", this);
                _pages = new List<string>();
            }
        }

        internal bool BeginOpening()
        {
            if (Locked || !_motor || _player == null || _ui == null) return false;
            OpeningActive = true;
            Capture(_player, _playerBefore);
            Capture(_ui, _uiBefore);
            _motorWasEnabled = _motor.enabled;
            _motor.enabled = false;
            _player.Disable();
            _ui.Enable();
            return true;
        }

        /// <summary>연출 중 저장/수락은 하지 않는다. 가까이 도착한 제빵사에게만 기존 대화 흐름을 넘긴다.</summary>
        internal void EndOpening(bool speak)
        {
            if (!OpeningActive) return;
            OpeningActive = false;
            Restore();
            if (speak) Open("npc.baker");
        }

        private void Open(string id)
        {
            // 시장/부두 표지는 읽는 물건이다. 거래와 운송에 관한 대화는 실제 주민에게서만 연다.
            if (!_dialogue || !_motor || Locked || id == "market" || id == "dock") return;
            _entry = (VillageLife.IsResident(id) || id == "npc.innkeeper") ? _dialogue.FindResident(id) : _dialogue.Find(id);
            _command = ActionAt(id);
            _questions = QuestionCount(id);
            if (_entry == null || !_flow.Open(_command != VillageCommand.None, _questions)) return;
            _place = id;
            if (id == "npc.baker") World.OfferGrainQuest();
            _result = null;
            _confirm = false;
            _lodged = false;
            _opening = _interaction.LastNote;
            _pages = null;
            _page = 0;
            _openedFrame = Time.frameCount;
            _neutral = false;
            _releasedOnce = false;
            Capture(_player, _playerBefore);
            Capture(_ui, _uiBefore);
            // PlayerMotor.OnDisable에서 입력과 물리 속도를 즉시 0으로 만든다.
            _motorWasEnabled = _motor.enabled;
            _motor.enabled = false;
            _player.Disable();
            _ui.Enable();
        }

        // 맵 비활성화 후 IsPressed는 false가 되므로 실제 버튼 상태를 읽는다.
        private static bool Held(InputAction action)
        {
            foreach (var control in action.controls)
                if (control is ButtonControl button && button.isPressed) return true;
            return false;
        }

        private void Restore()
        {
            _ui.Disable();
            foreach (var action in _uiBefore) action.Enable();
            foreach (var action in _playerBefore) action.Enable();
            if (_motor) _motor.enabled = _motorWasEnabled;
            _entry = null;
        }

        private void OnDisable()
        {
            if (_interaction) _interaction.Inspected -= Open;
            if (!Locked) return;
            OpeningActive = false;
            _flow = new DialogueFlow();
            Restore();
        }

        private void Update()
        {
            if (!_flow.Locked || Time.frameCount == _openedFrame) return;
            if (Stage == DialogueFlow.Stage.Releasing)
            {
                bool held = Held(_inspect) || Held(_attack) || Held(_submit) || Held(_cancel) || Held(_click);
                // 짧게 탭한 입력도 같은 프레임의 공격 판정으로 넘어가지 않게 한다.
                if (_releasedOnce && _flow.TryRelease(held)) { Restore(); Closed?.Invoke(); }
                _releasedOnce = !held;
                return;
            }
            if (_cancel.WasPressedThisFrame())
            {
                if (_result != null) Choose(0);
                else { _confirm = false; _flow.Cancel(); }
                return;
            }

            // 누르고 있던 이동 키가 첫 질문을 건너뛰지 않도록 중립 상태를 한 번 거친다.
            float y = _navigate.ReadValue<Vector2>().y;
            if (Mathf.Abs(y) < .35f) _neutral = true;
            else if (_neutral && Mathf.Abs(y) > .6f)
            {
                if (_confirm) _confirmIndex = 1 - _confirmIndex;
                else _flow.Move(y > 0 ? -1 : 1);
                _neutral = false;
            }

            bool answer = Stage == DialogueFlow.Stage.Answer;
            if (_submit.WasPressedThisFrame())
                Choose(_confirm ? _confirmIndex : answer ? 0 : _flow.Selected);
            else if (_click.WasPressedThisFrame())
            {
                Vector2 point = _point.ReadValue<Vector2>();
                point.y = Screen.height - point.y;
                for (int i = 0; i < RowCount; i++)
                    if (ChoiceRect(i).Contains(point)) { Choose(i); break; }
            }
        }

        private int RowCount => _confirm ? 2 : Stage == DialogueFlow.Stage.Answer ? 1 : _flow.ExitIndex + 1;

        private void Choose(int index)
        {
            if (_confirm)
            {
                _confirm = false;
                if (index == 1) { _flow.Cancel(); return; }
                if (_command == VillageCommand.Pass && _place == "gate" && !World.GateBlocked)
                {
                    if (GetComponent<ForestTravel>().MoveTo(true))
                    {
                        // 성공 시 마을 질문으로 돌아가지 않고 입력을 놓은 뒤 자동 저장한다.
                        _flow.Cancel();
                        _flow.Cancel();
                    }
                    else _result = "지금은 숲길을 이용할 수 없다.";
                    return;
                }
                if (_command == VillageCommand.Lodge)
                {
                    if (_host.Session.LodgeAtInn())
                    {
                        GetComponent<ForestTravel>().WakeAtInn();
                        _result = "이불에서 장작 냄새가 난다. 푹 자고 일어나니 새벽이다. 체력이 회복되었다.";
                        _lodged = true;
                    }
                    else _result = "“미안해요. 숙박비는 여덟 닢이에요. 돈이 부족하면 방을 내드릴 수 없어요.”";
                }
                else _result = VillageStory.ExecutePlayAction(World, _place, _command);
                return;
            }

            if (Stage == DialogueFlow.Stage.Answer)
            {
                if (HasNext) { _page++; return; }
                _flow.Submit(0);
                if (_lodged) { _lodged = false; _flow.Cancel(); return; }
                // 거래로 재고가 소진되거나 선택이 잠기면 목록을 다시 만든다.
                if (_result != null)
                {
                    _result = null;
                    _command = ActionAt(_place);
                    _questions = QuestionCount(_place);
                    _flow = new DialogueFlow();
                    _flow.Open(_command != VillageCommand.None, _questions);
                }
                return;
            }

            _result = null;
            if (index == _questions && _command != VillageCommand.None)
            {
                if (VillageStory.IsErrandAction(_command))
                    _result = VillageStory.ExecutePlayAction(World, _place, _command);
                else
                {
                    _confirm = true;
                    _confirmIndex = 1;
                }
            }
            if (index < _questions && _result == null) EvaluateReplies(index);
            _page = 0;
            _flow.Submit(index);
        }

        private string Caption(int index)
        {
            if (_confirm) return index == 0 ? "실행한다" : "결정하지 않고 돌아간다";
            if (Stage == DialogueFlow.Stage.Answer) return HasNext ? "계속 읽기" : "계속";
            if (index < _questions)
            {
                if (_place == "npc.baker") return VillageStory.BakerQuestion(World, index);
                if (_place == "npc.boatman") return index == 0
                    ? (World.KnowsHarbor(HarborEvidence.Letter) ? "이 편지에 적힌 돌목으로 어떻게 가나요?" : "돌목으로 가는 길을 아시나요?")
                    : "요즘도 저녁 배가 들어오나요?";
                if (_place == "npc.guard") return index == 0 ? "돌목으로 가려면 어느 길로 가야 하나요?" : "오래 이곳에서 근무하셨나요?";
                return index == 0 ? _entry.first : _entry.second;
            }
            if (index == _questions && _command != VillageCommand.None)
                return VillageStory.IsErrandAction(_command) ? VillageStory.Caption(_command) :
                    _command == VillageCommand.Buy ? $"빵 한 개를 산다 ({World.Price}닢)" : _dialogue.Caption(_command);
            return Speaking ? "대화를 끝낸다" : "그만 살펴본다";
        }

        private string Body()
        {
            if (_confirm && _command == VillageCommand.Pass)
                return World.GateBlocked ? "경비가 통행을 막고 있다." :
                    $"숲까지 {GetComponent<ForestTravel>().Minutes}분 걸린다. 이동 중에도 시간이 흐른다.";
            if (_confirm && _command == VillageCommand.Lodge) return $"숙박비 {WorldState.LodgingPrice}닢 · 현재 {World.Coins}닢. 다음 새벽까지 쉬고 체력을 회복한다.";
            if (_confirm) return VillageStory.Consequence(World, _command);
            if (Stage != DialogueFlow.Stage.Answer && _place == "ranger")
            {
                int spared=0, killed=0;
                for(int i=0;i<3;i++)
                {
                    int outcome=_host.Session.Outcome(i);
                    if(outcome==1) spared++;
                    if(outcome==2) killed++;
                }
                if(spared+killed>0) return $"숲길 보고 · 풀어 준 사람 {spared}명, 사망 {killed}명.";
            }
            if (Stage != DialogueFlow.Stage.Answer)
                return _place == "npc.innkeeper" ? _entry.opening : Speaking ? VillageStory.ResidentOpening(World, _place) :
                    !string.IsNullOrWhiteSpace(_entry.opening) ? _entry.opening :
                    VillageStory.Describe(World, _place, _opening);
            if (_result != null) return _result;
            if (HasPage) return _pages[_page];
            if (_place == "gate" && _flow.Selected == 0 && string.IsNullOrWhiteSpace(_entry.opening))
                return VillageStory.Describe(World, _place, _opening);
            return _flow.Selected == 0 ? _entry.firstReply : _entry.secondReply;
        }

        private static Rect Panel
        {
            get
            {
                float width = Mathf.Min(680, Screen.width - 20);
                float height = Mathf.Min(420, Screen.height - 20);
                return new Rect((Screen.width - width) / 2, Screen.height - height - 10, width, height);
            }
        }

        private Rect ChoiceRect(int index)
        {
            Rect panel = Panel;
            float h = Mathf.Min(43f, panel.height * .13f);
            return new Rect(panel.x + 16, panel.yMax - 12 - (RowCount - index) * h, panel.width - 32, h - 4);
        }

        private static void Fill(Rect rect, Color tint)
        {
            GUI.color = tint;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void OnGUI()
        {
            if (!Locked || _entry == null || Event.current.type != EventType.Repaint) return;
            if (_style == null)
            {
                _font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 18);
                _style = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = false };
                if (_font) _style.font = _font;
            }
            Color old = GUI.color;
            var gold = new Color32(229,156,70,255);
            var ivory = new Color32(255,225,176,255);
            Rect p = Panel;
            bool answer = Stage == DialogueFlow.Stage.Answer;
            if (Stage == DialogueFlow.Stage.Releasing)
            {
                Rect strip = ChoiceRect(RowCount - 1);
                Fill(strip, new Color32(33,32,43,250));
                _style.normal.textColor = ivory;
                _style.alignment = TextAnchor.MiddleCenter;
                GUI.Label(strip, "누른 버튼을 놓으면 돌아갑니다", _style);
                GUI.color = old;
                return;
            }
            Fill(p, gold);
            Fill(new Rect(p.x+2, p.y+2, p.width-4, p.height-4), new Color32(33,32,43,252));
            _style.fontSize = Mathf.Min(_dialogue.FontSize, Mathf.Max(12, (int)(p.height / 13)));
            _style.alignment = TextAnchor.MiddleLeft;
            _style.normal.textColor = gold;
            GUI.Label(new Rect(p.x+18,p.y+5,p.width-36,30), _entry.title, _style);
            _style.normal.textColor = ivory;
            string text = Body();
            GUI.Label(new Rect(p.x+18,p.y+34,p.width-36,ChoiceRect(0).y-p.y-38), text, _style);
            for (int i = 0; i < RowCount; i++)
            {
                var r = ChoiceRect(i);
                bool selected = _confirm ? i == _confirmIndex : answer || i == _flow.Selected;
                Fill(r, selected ? new Color32(35,81,88,255) : new Color32(54,49,56,255));
                if (selected) Fill(new Rect(r.x,r.y,4,r.height), gold);
                string caption = Caption(i);
                GUI.Label(new Rect(r.x+12,r.y,r.width-20,r.height), caption, _style);
            }
            GUI.color = old;
        }

        private void OnDestroy()
        {
            if (_font) Destroy(_font);
        }
    }
}
