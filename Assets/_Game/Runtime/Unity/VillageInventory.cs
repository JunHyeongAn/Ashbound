using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Ashbound.Unity
{
    /// <summary>회차의 가방을 읽어 표시한다. 거래·저장 데이터는 소유하지 않는다.</summary>
    [DefaultExecutionOrder(175)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SessionHost), typeof(VillageDialogue))]
    public sealed class VillageInventory : MonoBehaviour
    {
        private SessionHost _host;
        private VillageDialogue _dialogue;
        private PlayerMotor _motor;
        private InputActionMap _player;
        private readonly List<InputAction> _before = new List<InputAction>();
        private bool _closing, _motorBefore;
        private float _previousTimeScale, _practiceSpeed;
        private Vector2 _dodgeDirection;
        private int _closedFrame = -1;
        private Font _font;
        private Texture2D _icons, _case;
        private ForestPractice _practice;
        private FieldInterfaceSettings _layout;
        private int _tab, _item, _node, _option, _journalItem;
        private float _volume, _scale;
        internal static bool ClockVisible { get; private set; } = true;
        private static readonly string[] Tabs = { "소지품", "스킬 트리", "설정", "여행 기록" };
        private static readonly string[] Nodes = { "호흡 조절", "집중 타격", "간격 읽기" };
        private static readonly string[] Effects = { "공격 시 스태미나 소모 10% 감소", "적중 시 피해 +1", "기본 공격 사거리 +0.35칸" };
        private static readonly Color32 Slate = new Color32(32,40,41,255);
        private static readonly Color32 Active = new Color32(55,78,71,255);
        private static readonly Color32 Edge = new Color32(103,91,70,255);
        private GUIStyle _title, _label, _muted, _amount;

        public bool IsOpen { get; private set; }
        internal bool BlocksGameplay => IsOpen || _closedFrame == Time.frameCount;
        internal (int coins, int bread) Contents => (_host.Session.World.Coins, _host.Session.World.Bread);

        private void Start()
        {
            _layout = Resources.Load<FieldInterfaceSettings>("TravelMenu/FieldInterfaceSettings");
            _practice = GetComponent<ForestPractice>();
            _case = Resources.Load<Texture2D>("TravelMenu/FieldCase");
            _icons = Resources.Load<Texture2D>("TravelMenu/Icons");
            _volume = PlayerPrefs.GetFloat("Ashbound.Volume",1);
            _scale = PlayerPrefs.GetFloat("Ashbound.MenuScale",1);
            ClockVisible = PlayerPrefs.GetInt("Ashbound.Clock",1)!=0;
            AudioListener.volume = _volume;
            _host = GetComponent<SessionHost>();
            _dialogue = GetComponent<VillageDialogue>();
            _motor = GetComponentInChildren<PlayerMotor>();
            _player = InputSystem.actions.FindActionMap("Player", true);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            bool toggle = keyboard?.iKey.wasPressedThisFrame == true || pad?.selectButton.wasPressedThisFrame == true;
            bool journal = keyboard?.jKey.wasPressedThisFrame == true;
            if (!IsOpen)
            {
                bool skills = keyboard?.kKey.wasPressedThisFrame == true;
                bool settings = keyboard?.escapeKey.wasPressedThisFrame == true;
                if ((toggle || skills || settings || journal) && !_dialogue.Locked && _motor)
                { _tab = journal ? 3 : skills ? 1 : settings ? 2 : 0; Open(); }
                return;
            }

            if (toggle || (journal && _tab == 3) || keyboard?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true)
            {
                _closing = true;
                return; // 닫는 입력을 다음 프레임의 공격/구르기와 분리한다.
            }
            if (_closing && !Held("Interact") && !Held("Attack") &&
                keyboard?.spaceKey.isPressed != true && pad?.buttonEast.isPressed != true &&
                pad?.buttonSouth.isPressed != true && Mouse.current?.leftButton.isPressed != true)
                Close();
            if (_closing || !IsOpen) return;
            int tabStep = (keyboard?.tabKey.wasPressedThisFrame==true || pad?.rightShoulder.wasPressedThisFrame==true) ? 1 :
                pad?.leftShoulder.wasPressedThisFrame==true ? -1 : 0;
            if (journal) _tab = 3;
            _tab = (_tab+tabStep+Tabs.Length)%Tabs.Length;
            int step = (keyboard?.downArrowKey.wasPressedThisFrame==true || pad?.dpad.down.wasPressedThisFrame==true) ? 1 :
                (keyboard?.upArrowKey.wasPressedThisFrame==true || pad?.dpad.up.wasPressedThisFrame==true) ? -1 : 0;
            if (_tab==0)
            {
                int count = Contents.bread>0 ? 4 : 3;
                int horizontal = keyboard?.rightArrowKey.wasPressedThisFrame==true || pad?.dpad.right.wasPressedThisFrame==true ? 1 :
                    keyboard?.leftArrowKey.wasPressedThisFrame==true || pad?.dpad.left.wasPressedThisFrame==true ? -1 : 0;
                _item=(_item+step+horizontal+count)%count;
            }
            if (_tab==1) _node=(_node+step+3)%3;
            if (_tab==2) _option=(_option+step+3)%3;
            if (_tab==3) { int count=JournalEntries().Count; _journalItem=count==0?0:(_journalItem+step+count)%count; }
            if (keyboard?.enterKey.wasPressedThisFrame==true || pad?.buttonSouth.wasPressedThisFrame==true) Activate();
            if (_tab==2)
            {
                if (keyboard?.leftArrowKey.wasPressedThisFrame==true || pad?.dpad.left.wasPressedThisFrame==true) Change(-1);
                if (keyboard?.rightArrowKey.wasPressedThisFrame==true || pad?.dpad.right.wasPressedThisFrame==true) Change(1);
            }
        }

        private bool Held(string action)
        {
            foreach (var control in _player.FindAction(action, true).controls)
                if (control is ButtonControl button && button.isPressed) return true;
            return false;
        }

        private void Open()
        {
            _before.Clear();
            foreach (var action in _player.actions)
                if (action.enabled) _before.Add(action);
            _previousTimeScale = Time.timeScale;
            IsOpen = true;
            _motorBefore = _motor.enabled;
            _practiceSpeed = _motor.PracticeSpeed;
            _dodgeDirection = _motor.DodgeDirection;
            _motor.enabled = false;
            _player.Disable();
            Time.timeScale = 0;
        }

        private void Close()
        {
            if (!IsOpen) return;
            IsOpen = _closing = false;
            PlayerPrefs.Save();
            _closedFrame = Time.frameCount;
            Time.timeScale = _previousTimeScale;
            if (_motor)
            {
                _motor.enabled = _motorBefore;
                _motor.PracticeSpeed = _practiceSpeed;
                _motor.DodgeDirection = _dodgeDirection;
            }
            foreach (var action in _before) action.Enable();
            _before.Clear();
        }

        private void OnDisable() => Close();

        private static readonly Color32 Gold = new Color32(209, 174, 115, 255);
        private static readonly Color32 Linen = new Color32(234, 219, 196, 255);
        private static readonly Color32 Faded = new Color32(183, 165, 143, 255);

        private static void Paint(Rect area, Color color) =>
            GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, 0);

        private GUIStyle Label(int size, Color tone, FontStyle weight, TextAnchor anchor)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = weight, alignment = anchor };
            style.normal.textColor = tone;
            if (_font) style.font = _font;
            return style;
        }

        private void Prepare()
        {
            if (_title != null) return;
            _font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 26);
            _title = Label(26, Gold, FontStyle.Bold, TextAnchor.MiddleLeft);
            _label = Label(18, Linen, FontStyle.Bold, TextAnchor.MiddleLeft);
            _muted = Label(14, Faded, FontStyle.Normal, TextAnchor.MiddleLeft);
            _amount = Label(20, Gold, FontStyle.Bold, TextAnchor.MiddleRight);
        }

        private EquipmentSettings Gear => GetComponent<ForestPractice>().Gear;
        private string ItemName(int index) => index==3 ? "빵" : Gear.At(index+1).label;
        private void Activate()
        {
            var session = _host.Session;
            if (_tab==0 && _item<3)
                session.Equipment.Equip(session.Equipment.Slot==_item+1 ? 0 : _item+1);
            if (_tab==1) session.Training.Learn(_node,session.ResolvedCount);
            if (_tab==2) Change(1);
            if (_tab==3 && _journalItem==1 && session.World.GrainErrandActive) GetComponent<VillageInteraction>().ToggleGrainTracking();
        }

        private void Change(int dir)
        {
            if (_option==0)
            {
                _volume=Mathf.Clamp01(Mathf.Round((_volume+dir*.1f)*10)/10);
                AudioListener.volume=_volume;
                PlayerPrefs.SetFloat("Ashbound.Volume",_volume);
            }
            if (_option==1)
            {
                _scale=Mathf.Clamp(Mathf.Round((_scale+dir*.1f)*10)/10,.8f,1.4f);
                PlayerPrefs.SetFloat("Ashbound.MenuScale",_scale);
            }
            if (_option==2)
            {
                ClockVisible=!ClockVisible;
                PlayerPrefs.SetInt("Ashbound.Clock",ClockVisible?1:0);
            }
        }

        private void Glyph(Rect r,int i)
        {
            if (_icons) GUI.DrawTextureWithTexCoords(r,_icons,new Rect(i/7f,0,1/7f,1),true);
        }
        private void Text(Rect r,string content,GUIStyle style) => GUI.Label(r,content,style);
        private bool Card(Rect r,bool selected,string title,string detail,int icon=-1)
        {
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            Paint(r,selected ? Gold : Edge);
            Paint(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),selected ? Active : Slate);
            float x=r.x+12;
            if(icon>=0) { Glyph(new Rect(x,r.center.y-19,38,38),icon); x+=48; }
            Text(new Rect(x,r.y+4,r.xMax-x-4,26),title,_label);
            Text(new Rect(x,r.y+29,r.xMax-x-4,22),detail,_muted);
            return hit;
        }
        private bool Button(Rect r,string label,bool enabled=true)
        {
            bool hit=enabled && GUI.Button(r,GUIContent.none,GUIStyle.none);
            Paint(r,enabled ? Active : Slate);
            Paint(new Rect(r.x,r.yMax-2,r.width,2),enabled ? Gold : Edge);
            Text(new Rect(r.x+12,r.y,r.width-14,r.height),label,enabled ? _label : _muted);
            return hit;
        }

        private void Inventory()
        {
            var eq=_host.Session.Equipment;
            Text(new Rect(24,108,250,28),"착용 장비",_muted);
            var slot=new Rect(24,141,60,59);
            Paint(slot,Edge);
            Paint(new Rect(26,143,56,55),Slate);
            if(eq.Slot>0)
            {
                Glyph(new Rect(30,145,48,48),eq.Slot-1);
                if(GUI.Button(slot,GUIContent.none,GUIStyle.none)) _item=eq.Slot-1;
            }
            Text(new Rect(96,147,180,40),eq.Slot==0?"맨손":ItemName(eq.Slot-1),_label);
            Text(new Rect(24,208,250,26),"여행 가방",_muted);
            // 보유 중인 실물만 표시한다. 장착 슬롯과 본문은 같은 장비 데이터를 읽는다.
            for(int i=0;i<8;i++)
            {
                var cell=new Rect(24+(i%4)*62,238+(i/4)*52,60,50);
                bool present=i<3 || (i==3 && Contents.bread>0);
                Paint(cell,i==_item && present ? Gold : Edge);
                Paint(new Rect(cell.x+2,cell.y+2,56,46),i==_item && present ? Active : Slate);
                if(!present) continue;
                Glyph(new Rect(cell.x+8,cell.y+2,44,44),i);
                if(i==3) Text(new Rect(cell.x+27,cell.y+23,30,24),Contents.bread.ToString(),_amount);
                if(GUI.Button(cell,GUIContent.none,GUIStyle.none)) _item=i;
            }
            Glyph(new Rect(300,124,80,80),_item);
            Text(new Rect(390,126,220,38),ItemName(_item),_title);
            Text(new Rect(390,164,215,26),_item==3 ? "식량" : "근접 무기",_muted);
            if (_item==3) { Text(new Rect(310,222,294,70),$"시장 구입품   ·   {Contents.bread}개 보유",_label); return; }
            var gear=Gear.At(_item+1);
            Text(new Rect(310,211,300,26),$"추가 피해   +{gear.bonus}     사거리   ×{gear.reach:0.##}",_label);
            Paint(new Rect(310,276,278,4),Edge);
            Paint(new Rect(310,276,278*eq.Condition(_item+1)/100f,4),Gold);
            Text(new Rect(310,242,300,26),$"소모 배율   ×{gear.cost:0.##}     내구도   {eq.Condition(_item+1)}",_muted);
            if(Button(new Rect(310,297,278,42),eq.Slot==_item+1?"장착 해제":eq.Condition(_item+1)==0?"파손됨":"장착하기",eq.Condition(_item+1)>0)) Activate();
        }

        private void Skills()
        {
            var s=_host.Session;
            int points=s.Training.Points(s.ResolvedCount);
            Paint(new Rect(158,181,2,24),Edge);
            Paint(new Rect(94,204,130,2),Edge);
            Paint(new Rect(94,204,2,20),Edge);
            Paint(new Rect(223,204,2,20),Edge);
            for(int i=0;i<3;i++)
            {
                var r=i==0 ? new Rect(76,123,166,58) : new Rect(24+(i-1)*145,222,140,58);
                string state=s.Training.Has(i)?"습득":i>0&&!s.Training.Has(0)?"선행 필요":"1 포인트";
                if(Card(r,_node==i,Nodes[i],state,i+4)) _node=i;
            }
            Text(new Rect(327,128,260,38),Nodes[_node],_title);
            Text(new Rect(327,179,270,58),Effects[_node],_label);
            Text(new Rect(327,241,275,38),$"남은 포인트   {points}",_muted);
            bool owned=s.Training.Has(_node);
            bool ready=_node==0 || s.Training.Has(0);
            if(Button(new Rect(327,297,261,42),owned?"습득 완료":!ready?"호흡 조절 필요":points==0?"포인트 부족":"1 포인트 투자",!owned&&ready&&points>0)) Activate();
            Text(new Rect(24,300,295,44),"첫 숲 적 처분 시 +1 포인트",_muted);
        }
        private void Settings()
        {
            string[] names={"전체 음량","메뉴 크기","하늘 시계"};
            string[] values={$"{_volume:P0}",$"{_scale:P0}",ClockVisible?"표시":"숨김"};
            for(int i=0;i<3;i++)
            {
                int y=120+i*70;
                if(Card(new Rect(24,y,408,58),_option==i,names[i],values[i])) _option=i;
                if(Button(new Rect(451,y+7,60,44),"−")) { _option=i; Change(-1); }
                if(Button(new Rect(524,y+7,64,44),"+")) { _option=i; Change(1); }
            }
        }

        private List<(string title,string body)> JournalEntries()
        {
            var w = _host.Session.World;
            var entries = new List<(string,string)>();
            string next = w.KnowsHarbor(Ashbound.Domain.HarborEvidence.Road)
                ? "남쪽 갈림길을 거쳐 산길과 고개 숙소로 향한다."
                : "나루에서 뱃사공이나 경비에게 돌목으로 가는 길을 묻는다. 길이 막혀 있지는 않다.";
            entries.Add(("재 아래의 주소",Ashbound.Domain.HarborStory.HomewardPurpose+"\n"+next));
            if (w.GrainQuest == Ashbound.Domain.GrainQuestIntent.Accepted)
            {
                string body = w.GrainErrand switch
                {
                    Ashbound.Domain.GrainErrandStage.Manifest => "나루 보관분 장부를 받았다. 북문 경비에게 보여 주면 된다.",
                    Ashbound.Domain.GrainErrandStage.Permit => "경비가 반출을 허가했다. 창고 앞의 밀가루 포대를 빵집에 가져가자.",
                    Ashbound.Domain.GrainErrandStage.Carrying => "허가받은 밀가루 포대를 들고 있다. 제빵사가 기다리고 있다.",
                    Ashbound.Domain.GrainErrandStage.Delivered => "밀가루를 제빵사에게 가져다주었다.",
                    _ => "제빵사가 부탁했다. 동쪽 부두의 뱃사공에게 장부를 받자."
                };
                if (!w.GrainErrandActive && w.GrainErrand != Ashbound.Domain.GrainErrandStage.Delivered)
                    body = "오늘 장부의 마감이 지났다. 더 이상 맡은 심부름을 이어갈 수 없다.";
                entries.Add(("마지막 곡물",body));
            }
            if (w.KnowsHarbor(Ashbound.Domain.HarborEvidence.Letter)) entries.Add(("그을린 편지",Ashbound.Domain.HarborStory.LetterText));
            if (w.KnowsHarbor(Ashbound.Domain.HarborEvidence.Memorial)) entries.Add(("추모각의 이름",Ashbound.Domain.HarborStory.MemorialText));
            if (w.KnowsHarbor(Ashbound.Domain.HarborEvidence.Boatman)) entries.Add(("뱃사공의 이야기",Ashbound.Domain.HarborStory.BoatmanText));
            if (w.KnowsHarbor(Ashbound.Domain.HarborEvidence.Mooring)) entries.Add(("나루의 금기","마지막 배가 떠난 뒤 종이 울리면, 대답하지 말 것. 계류줄 아래 새겨진 문장이다."));
            if (w.KnowsHarbor(Ashbound.Domain.HarborEvidence.EmptyBoat)) entries.Add(("주인 없는 배","해 진 뒤 나루에 들어온 배를 직접 보았다. 노도, 돛도, 선원도 보이지 않았다."));
            if (w.KnowsHarbor(Ashbound.Domain.HarborEvidence.Road)) entries.Add(("마을 밖의 길",Ashbound.Domain.HarborStory.RoadText));
            return entries;
        }

        private void Journal()
        {
            var entries = JournalEntries();
            if (entries.Count==0)
            {
                Text(new Rect(32,125,550,50),"아직 기록한 이야기가 없다.",_muted);
                return;
            }
            _journalItem=Mathf.Clamp(_journalItem,0,entries.Count-1);
            float row=Mathf.Min(46,226f/entries.Count);
            for(int i=0;i<entries.Count;i++)
            {
                var r=new Rect(24,113+i*row,230,row-3);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)) _journalItem=i;
                Paint(r,i==_journalItem?Active:Slate);
                Text(new Rect(r.x+8,r.y,r.width-16,r.height),entries[i].title,_muted);
            }
            Text(new Rect(274,113,318,35),entries[_journalItem].title,_label);
            var wrapped=new GUIStyle(_muted){wordWrap=true,alignment=TextAnchor.UpperLeft,fontSize=16};
            GUI.Label(new Rect(274,157,318,150),entries[_journalItem].body,wrapped);
            var interaction=GetComponent<VillageInteraction>();
            if(_journalItem==1 && _host.Session.World.GrainErrandActive &&
                Button(new Rect(274,308,318,32),interaction.TracksGrain?"길 안내 끄기":"길 안내 켜기"))
                interaction.ToggleGrainTracking();
        }

        private void DrawVitals()
        {
            if (_dialogue.Locked || Event.current.type!=EventType.Repaint) return;
            var combat=_host.Session.Combat;
            var duel=_practice ? _practice.Duel : null;
            float hp=duel?.Health ?? combat.Health;
            float stamina=duel?.Energy ?? combat.Stamina;
            var matrix=GUI.matrix;
            float scale=Mathf.Min(_scale*_layout.vitalsScale,Screen.width/720f,Screen.height/380f);
            GUI.matrix=Matrix4x4.TRS(new Vector3(10,Screen.height-68*scale),Quaternion.identity,new Vector3(scale,scale,1));
            if (_case) GUI.DrawTexture(new Rect(0,0,236,62),_case);
            int slot=_host.Session.Equipment.Slot;
            if(slot>0) Glyph(new Rect(6,7,45,45),slot-1);
            else Text(new Rect(8,8,42,43),"맨손",_muted);
            Meter(7,"체력",hp,duel!=null ? duel.MaximumHealth : combat.MaximumHealth,_layout.health);
            Meter(30,"기력",stamina,100,_layout.stamina);
            GUI.matrix=matrix;
        }

        private void Meter(float y,string title,float value,float maximum,Color tint)
        {
            Paint(new Rect(54,y,173,20),Slate);
            Paint(new Rect(54,y,173*Mathf.Clamp01(value/maximum),20),tint);
            Text(new Rect(61,y,161,20),$"{title}   {(int)value} / {(int)maximum}",_muted);
        }

        private void OnGUI()
        {
            if (!_host) return;
            Prepare();
            if (!IsOpen) { DrawVitals(); return; }
            var matrix=GUI.matrix;
            int depth=GUI.depth;
            GUI.depth=-50;
            Paint(new Rect(0,0,Screen.width,Screen.height),new Color(.035f,.055f,.063f,_layout.dim));
            float scale=Mathf.Min(_layout.bagScale*_scale,Screen.width/644f,Screen.height/414f);
            GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width-628*scale,(Screen.height-390*scale)/2),
                Quaternion.identity,new Vector3(scale,scale,1));
            Paint(new Rect(0,0,620,390),Edge);
            if (_case) GUI.DrawTexture(new Rect(0,0,620,390),_case);
            Text(new Rect(24,6,290,50),Tabs[_tab],_title);
            Text(new Rect(322,12,210,33),$"{Contents.coins} 닢",_amount);
            var errand = _host.Session.World.GrainErrand;
            if (_tab == 0 && errand >= Ashbound.Domain.GrainErrandStage.Manifest && errand < Ashbound.Domain.GrainErrandStage.Delivered)
                Text(new Rect(300,42,235,19),errand == Ashbound.Domain.GrainErrandStage.Manifest ? "장부 사본" : errand == Ashbound.Domain.GrainErrandStage.Permit ? "곡물 반출 허가" : "밀가루 포대 × 1",_muted);
            if(Button(new Rect(548,13,52,30),"닫기")) _closing=true;
            for(int i=0;i<Tabs.Length;i++)
            {
                Rect r=new Rect(24+i*143,62,137,35);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)) _tab=i;
                Paint(r,_tab==i ? Active : Slate);
                Text(new Rect(r.x+12,r.y,r.width-14,r.height),Tabs[i],_tab==i ? _label : _muted);
                Paint(new Rect(r.x,r.yMax-2,r.width,2),_tab==i ? Gold : Edge);
            }
            if(_tab==0) Inventory(); else if(_tab==1) Skills(); else if(_tab==2) Settings(); else Journal();
            Paint(new Rect(24,353,572,1),Edge);
            Text(new Rect(24,356,580,29),_closing?"버튼을 놓으면 닫힙니다":"Tab / LB·RB   탭 이동     ↑↓   선택     Enter / A   실행     Esc / B   닫기",_muted);
            GUI.matrix=matrix;
            GUI.depth=depth;
        }

        private void OnDestroy() { if (_font) Destroy(_font); }
    }
}
