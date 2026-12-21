using Ashbound.Application;
using Ashbound.Domain;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashbound.Unity
{
    /// <summary>새 회차의 도착 연출. 삽화, 실제 마을의 사건 현장, 주민 접근을 한 입력 잠금 안에서 연결한다.</summary>
    [DefaultExecutionOrder(650)]
    [DisallowMultipleComponent]
    internal sealed class VillageOpening : MonoBehaviour
    {
        // 기존 PlayMode 회귀는 조작권 획득 이후를 검증한다. 전용 테스트만 연출을 활성화한다.
        internal static bool SuppressForTests { get; set; }
        private static readonly string[] Titles = { "십이 년 전", "불길이 남긴 것", "올봄, 어긋난 물때",
            "검은 강 나루 · 시장", "검은 강 나루 · 곡물 창고", "검은 강 나루 · 도착" };
        private static readonly string[] Lines = {
            "십이 년 전, 대화재가 마을과 도시를 삼켰다. 많은 이름이 잿더미 속으로 사라졌다.",
            "살아남은 사람들에게도 평화는 오지 않았다. 곡물은 부족했고, 성문과 나루는 닫히기 시작했다.",
            "올봄, 장맛물이 묻혔던 옛길을 드러냈다. 죽은 자들이 다시 걷기 시작했고, 사라진 마을로 이어지는 길도 나타났다는 소문이 돌았다.",
            "제빵사: “이게 오늘 남은 전부예요. 줄을 못 서는 집에는 제가 찾아갈게요.”",
            "붉은 봉인 너머에 곡물이 있다. 경비대는 운송 장부와 수량이 맞지 않는다며 반출을 막고 있다.",
            "대화재 때 돌목을 떠난 당신은 가족의 흔적을 찾으러 돌아가는 길이다. 검은 강 나루에서 고향으로 가는 길을 알아보려 한다."
        };
        private static readonly float[] Duration = { 7, 7, 8, 5, 5, 12 };
        private VillageDialogue _dialogue;
        private SessionHost _host;
        private VillageLife _life;
        private VillageSigns _signs;
        private VillageInteraction _interaction;
        private MovementYard _yard;
        private PlayerMotor _motor;
        private Camera _camera;
        private Texture2D[] _art;
        private AudioSource _music, _fx;
        private AudioClip _musicClip, _bellClip, _fireClip, _windClip;
        private Font _font;
        private GUIStyle _title, _subtitle, _hint, _button;
        private int _phase;
        private float _elapsed;
        private bool _active, _ending, _speak, _released, _approachStarted, _approachPossible, _advanceRequested;
        private Vector2 _shotFrom;
        private float _shotSize;
        private GameSession _session;
        internal bool Active => _active;
        internal int Phase => _phase;

        /// <summary>새 게임에서만 한 번 시작한다. 저장 복원은 같은 씬에서 세션만 교체하므로 다시 재생하지 않는다.</summary>
        internal static void Mount(VillageDialogue dialogue)
        {
            if (SuppressForTests || !dialogue || dialogue.GetComponent<VillageOpening>()) return;
            var host = dialogue.GetComponent<SessionHost>();
            if (!host || host.Session == null || host.Session.CurrentRegionId != GameSession.StartRegionId ||
                host.Session.AbsoluteMinute != WorldTime.StartMinute ||
                host.Session.World.GrainQuest != GrainQuestIntent.Unknown) return;
            if (!dialogue.BeginOpening()) return;
            var opening = dialogue.gameObject.AddComponent<VillageOpening>();
            opening.Initialize(dialogue, host);
        }

        private void Initialize(VillageDialogue dialogue, SessionHost host)
        {
            _dialogue = dialogue; _host = host; _session = host.Session;
            _life = GetComponent<VillageLife>(); _signs = GetComponent<VillageSigns>();
            _interaction = GetComponent<VillageInteraction>(); _yard = GetComponent<MovementYard>();
            _motor = GetComponentInChildren<PlayerMotor>();
            _camera = Camera.main;
            _active = true;
            try
            {
                _art = OpeningArtwork.Create();
                PrepareAudio();
                Cue();
            }
            catch (System.Exception error)
            {
                Debug.LogWarning("[AB-064] 도착 연출을 건너뜁니다. " + error.Message, this);
                RequestEnd(false);
            }
        }

        private static bool PressedSkip() => Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
            Gamepad.current?.buttonEast.wasPressedThisFrame == true;
        private static bool PressedNext() => Keyboard.current?.enterKey.wasPressedThisFrame == true ||
            Keyboard.current?.spaceKey.wasPressedThisFrame == true || Gamepad.current?.buttonSouth.wasPressedThisFrame == true;
        private static bool Held() => Keyboard.current?.escapeKey.isPressed == true ||
            Keyboard.current?.enterKey.isPressed == true || Keyboard.current?.spaceKey.isPressed == true ||
            Keyboard.current?.eKey.isPressed == true || Mouse.current?.leftButton.isPressed == true ||
            Gamepad.current?.buttonEast.isPressed == true || Gamepad.current?.buttonSouth.isPressed == true ||
            Gamepad.current?.buttonWest.isPressed == true || Gamepad.current?.buttonNorth.isPressed == true;

        private void Update()
        {
            if (!_active) return;
            if (!_dialogue || !_dialogue.OpeningActive || !_host || _host.Session != _session)
            { Finish(false); return; }
            if (_ending)
            {
                if (_released && !Held()) Finish(_speak);
                _released = !Held();
                return;
            }
            if (PressedSkip()) { RequestEnd(false); return; }
            _elapsed += Time.unscaledDeltaTime;
            if (_phase < 5 && (PressedNext() || _advanceRequested || _elapsed >= Duration[_phase]))
            {
                _advanceRequested = false;
                Next();
            }
            else if (_phase == 5 && _elapsed >= Duration[5]) RequestEnd(false);
        }

        private void Next()
        {
            if (_phase >= 5) return;
            _phase++;
            _elapsed = 0;
            if (_camera)
            {
                _shotFrom = _camera.transform.position;
                _shotSize = _camera.orthographicSize;
            }
            Cue();
        }

        private void LateUpdate()
        {
            if (!_active || _ending || _phase < 3 || !_camera || !_motor) return;
            // MovementYard의 일반 추적 뒤에 적용해 카메라가 서로 경쟁하지 않게 한다.
            Vector2 focus = _motor.transform.position;
            if (_phase == 3 && _signs && _signs.Post(0)) focus = _signs.Post(0).position;
            if (_phase == 4 && _signs && _signs.Post(1)) focus = _signs.Post(1).position;
            if (_phase == 5)
            {
                if (!_approachStarted)
                {
                    _approachStarted = true;
                    _approachPossible = _life && _life.BeginOpeningApproach();
                }
                if (_approachPossible && _life.AdvanceOpeningApproach(Time.unscaledDeltaTime))
                {
                    if (_interaction && _interaction.CanSpeakTo("npc.baker")) RequestEnd(true);
                    else RequestEnd(false);
                }
                else if (!_approachPossible && _elapsed > 1.2f) RequestEnd(false);
                var baker = _life ? _life.Actor("npc.baker") : null;
                if (baker && Vector2.Distance(baker.position, focus) < 5 * transform.lossyScale.x)
                    focus = (focus + (Vector2)baker.position) * .5f;
            }
            float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(_elapsed / 1.6f));
            float normal = _camera.orthographicSize;
            float zoom = _phase == 5 ? normal : normal * .86f;
            float size = Mathf.Lerp(_shotSize, zoom, t);
            _camera.orthographicSize = size;
            Vector2 center = Vector2.Lerp(_shotFrom, focus, t);
            Vector2 local = transform.InverseTransformPoint(center);
            float halfX = size * _camera.aspect / transform.lossyScale.x;
            float halfY = size / transform.lossyScale.y;
            center = transform.TransformPoint(new Vector2(
                VillageDistricts.ViewCenter(local.x, VillageDistricts.HalfWidth, halfX),
                VillageDistricts.ViewCenter(local.y, VillageDistricts.HalfHeight, halfY)));
            _camera.transform.position = new Vector3(center.x,center.y,_camera.transform.position.z);
        }

        private void RequestEnd(bool speak)
        {
            if (_ending) return;
            _ending = true; _speak = speak; _released = false;
        }

        private void Finish(bool speak)
        {
            if (!_active) return;
            _active = false;
            if (_life) _life.EndOpeningApproach();
            if (_yard) _yard.SnapCamera();
            if (_music) _music.Stop();
            if (_fx) _fx.Stop();
            if (_dialogue) _dialogue.EndOpening(speak && _interaction && _interaction.CanSpeakTo("npc.baker"));
            enabled = false;
        }

        // 원본 저작물 없이 만든 임시 연출 음향. 음악은 느린 저음, 효과는 불/바람/종.
        private static AudioClip Sound(string name, int kind, float seconds)
        {
            const int rate=22050;
            int count=Mathf.RoundToInt(rate*seconds);
            var data=new float[count];
            var random=new System.Random(298+kind);
            float smooth=0;
            for(int i=0;i<count;i++)
            {
                float t=i/(float)rate;
                float n=(float)(random.NextDouble()*2-1);
                smooth=.96f*smooth+.04f*n;
                float edge=Mathf.Clamp01(Mathf.Min(t,seconds-t)*4f);
                if(kind==0)
                {
                    float pulse=.65f+.2f*Mathf.Sin(2*Mathf.PI*t/4f);
                    data[i]=edge*pulse*(.15f*Mathf.Sin(2*Mathf.PI*55*t)+.08f*Mathf.Sin(2*Mathf.PI*82.5f*t)+
                        .045f*Mathf.Sin(2*Mathf.PI*110*t+.6f*Mathf.Sin(t))+.025f*Mathf.Sin(2*Mathf.PI*146.8f*t));
                }
                else if(kind==1)
                    data[i]=Mathf.Clamp01(t*90)*Mathf.Exp(-1.6f*t)*(.32f*Mathf.Sin(2*Mathf.PI*165*t)+
                        .17f*Mathf.Sin(2*Mathf.PI*421*t)+.05f*Mathf.Sin(2*Mathf.PI*704*t));
                else if(kind==2) data[i]=edge*(smooth*.6f+(Mathf.Abs(n)>.97f?n*.24f:0));
                else data[i]=edge*(smooth*.9f+n*.018f)*(.65f+.3f*Mathf.Sin(t*1.7f));
            }
            var clip=AudioClip.Create(name,count,1,rate,false);clip.SetData(data,0);return clip;
        }

        private void PrepareAudio()
        {
            _musicClip=Sound("Opening - low strings sketch",0,16);
            _bellClip=Sound("Opening - bell",1,3);
            _fireClip=Sound("Opening - embers",2,7);
            _windClip=Sound("Opening - wind",3,8);
            _music=gameObject.AddComponent<AudioSource>();
            _music.playOnAwake=false;_music.loop=true;_music.spatialBlend=0;_music.volume=.46f;
            _music.clip=_musicClip;_music.Play();
            _fx=gameObject.AddComponent<AudioSource>();_fx.playOnAwake=false;_fx.spatialBlend=0;
        }

        private void Cue()
        {
            if (!_fx) return;
            _fx.Stop();
            var clip=_phase==0?_fireClip:_phase==1?_windClip:_phase==2||_phase==3?_bellClip:null;
            if (clip) _fx.PlayOneShot(clip,.45f);
        }

        private void Styles()
        {
            if (_title!=null) return;
            _font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR"},24);
            _title=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,wordWrap=true};
            _subtitle=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,wordWrap=true};
            _hint=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter};
            _button=new GUIStyle(GUI.skin.button){fontStyle=FontStyle.Normal};
            foreach(var style in new[]{_title,_subtitle,_hint,_button}) if(_font)style.font=_font;
            _title.normal.textColor=new Color32(226,189,132,255);
            _subtitle.normal.textColor=new Color32(241,228,208,255);
            _hint.normal.textColor=new Color32(171,165,153,255);
        }

        private static void Fill(Rect r,Color color)
        {
            Color old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;
        }

        private void OnGUI()
        {
            if (!_active) return;
            Styles();
            int depth=GUI.depth;GUI.depth=-1000;
            float w=Screen.width,h=Screen.height;
            float scale=Mathf.Clamp(h/720f,.68f,1.65f);
            _title.fontSize=Mathf.RoundToInt(27*scale);
            _subtitle.fontSize=Mathf.RoundToInt(23*scale);
            _hint.fontSize=_button.fontSize=Mathf.RoundToInt(15*scale);
            if(_phase<3)
            {
                Fill(new Rect(0,0,w,h),Color.black);
                if(_art!=null && _phase<_art.Length && _art[_phase])
                {
                    float artHeight=h*.76f;
                    GUI.BeginGroup(new Rect(0,0,w,artHeight));
                    float zoom=1+Mathf.Clamp01(_elapsed/Duration[_phase])*.065f;
                    GUI.DrawTexture(new Rect(-w*(zoom-1)*.5f,-artHeight*(zoom-1)*.5f,w*zoom,artHeight*zoom),_art[_phase],ScaleMode.ScaleAndCrop);
                    float fade=1-Mathf.Clamp01(_elapsed/.8f);
                    Fill(new Rect(0,0,w,artHeight),new Color(0,0,0,fade));
                    GUI.EndGroup();
                }
            }
            else Fill(new Rect(0,0,w,h*.09f),new Color(0,0,0,.94f));
            float panelH=Mathf.Min(h*.3f,180*scale);
            Rect panel=new Rect(0,h-panelH,w,panelH);
            Fill(panel,new Color(.025f,.026f,.035f,.96f));
            Fill(new Rect(w*.22f,panel.y,w*.56f,1),new Color(.48f,.37f,.24f,1));
            GUI.Label(new Rect(w*.08f,panel.y+6*scale,w*.84f,36*scale),Titles[_phase],_title);
            GUI.Label(new Rect(w*.09f,panel.y+43*scale,w*.82f,Mathf.Max(38,panelH-86*scale)),Lines[_phase],_subtitle);
            GUI.Label(new Rect(w*.31f,h-36*scale,w*.38f,27*scale),_phase<3?"ASHBOUND  ·  "+(_phase+1)+" / 3":"검은 강 나루",_hint);
            if(!_ending)
            {
                if(GUI.Button(new Rect(12*scale,h-36*scale,112*scale,26*scale),"건너뛰기  Esc",_button))RequestEnd(false);
                if(_phase<5 && GUI.Button(new Rect(w-124*scale,h-36*scale,112*scale,26*scale),"계속  Enter",_button))_advanceRequested=true;
            }
            GUI.depth=depth;
        }

        private void OnDisable() { if(_active)Finish(false); }
        private void OnDestroy()
        {
            if(_art!=null)foreach(var t in _art)if(t)Destroy(t);
            if(_music)Destroy(_music);if(_fx)Destroy(_fx);
            foreach(var clip in new[]{_musicClip,_bellClip,_fireClip,_windClip})if(clip)Destroy(clip);
            if(_font)Destroy(_font);
        }
    }
}
