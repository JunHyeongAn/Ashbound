using System;
using System.IO;
using Ashbound.Application;
using UnityEngine;
using UnityEngine.InputSystem;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Ashbound.Tests.PlayMode")]

namespace Ashbound.Unity
{
    /// <summary>시계가 전진하기 전에 요청을 처리한다. 대화 및 입력 해제 대기 중 수동 요청은 무시한다.</summary>
    [DefaultExecutionOrder(350)]
    public sealed class VillageSave : MonoBehaviour
    {
        [SerializeField, Tooltip("단축키와 자동 저장")] private SaveSettings _saveSettings;
        private SessionHost _host;
        private VillageDialogue _dialogue;
        private Rigidbody2D _body;
        private FileSaveStore _manual, _auto;
        private string _message;
        private float _until;
        private Font _font;
        private GUIStyle _style;

        private static FileSaveStore Slot(string directory, string name) =>
            new FileSaveStore(Path.Combine(directory, name), d => JsonUtility.ToJson(d, true),
                json => JsonUtility.FromJson<SaveData>(json));

        private void Start()
        {
            _host = GetComponent<SessionHost>();
            _dialogue = GetComponent<VillageDialogue>();
            var motor = GetComponentInChildren<PlayerMotor>();
            if (!_saveSettings || !motor || !_dialogue)
            {
                Debug.LogError("[AB-022] 저장 설정, 플레이어 또는 대화 연결을 확인하세요.", this);
                enabled = false;
                return;
            }
            _body = motor.GetComponent<Rigidbody2D>();
            string dir = Path.Combine(UnityEngine.Application.persistentDataPath,"Ashbound");
            BindSlots(dir);
            _dialogue.Closed += AutoSave;
        }

        /// <summary>테스트에서는 사용자 데이터와 완전히 분리된 임시 폴더를 지정한다.</summary>
        internal void BindSlots(string directory)
        {
            _manual = Slot(directory, "slot-01.json");
            _auto = Slot(directory, "auto.json");
        }

        internal SaveSettings Settings => _saveSettings;

        private void OnEnable()
        {
            if (_dialogue && _body) _dialogue.Closed += AutoSave;
        }

        private void OnDisable()
        {
            if (_dialogue) _dialogue.Closed -= AutoSave;
        }

        private void AutoSave()
        {
            if (_saveSettings.Auto) Store(_auto, "자동");
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || _dialogue.Locked || !_saveSettings.Valid) return;
            if (keyboard[_saveSettings.Save].wasPressedThisFrame) Store(_manual, "수동");
            else if (keyboard[_saveSettings.Manual].wasPressedThisFrame) Load(_manual, "수동");
            else if (keyboard[_saveSettings.Latest].wasPressedThisFrame) Load(_auto, "자동");
        }

        private void Report(string text)
        {
            _message = text;
            _until = Time.unscaledTime + 4;
        }

        private void Store(FileSaveStore slot, string label)
        {
            try
            {
                Vector2 pos = transform.InverseTransformPoint(_body.position);
                slot.Write(SaveData.Capture(_host.Session, pos.x, pos.y));
                Report(label + " 저장 완료");
            }
            catch (Exception error) { Report(label + " 저장 실패 · " + error.Message); }
        }

        private void Load(FileSaveStore slot, string label)
        {
            try
            {
                var data = slot.Read(out bool backup);
                var candidate = data.Restore();
                // AB-048 전에는 신규 맵을 표시할 수 없다. 잘못된 마을 위치로 복원하지 않는다.
                if (candidate.CurrentRegionId != GameSession.StartRegionId && !candidate.InForest)
                    throw new NotSupportedException("이 지역의 화면 연결은 아직 지원되지 않습니다.");
                // 먼저 대상 지역 충돌체를 켜야 마을 건물이 숲의 저장 위치를 밀어내지 않는다.
                GetComponent<ForestTravel>().Display(candidate.InForest);
                Vector2 pos = transform.TransformPoint(new Vector3(data.tileX,data.tileY,0));
                // 건물 재배치나 캐릭터 배율 변경으로 위치가 막혔으면 검증된 마을 중심으로 돌아온다.
                float radius = _body.GetComponent<CircleCollider2D>().radius * transform.lossyScale.x;
                bool blocked = false;
                foreach (var hit in Physics2D.OverlapCircleAll(pos,radius*.98f))
                    if (!hit.isTrigger && hit.attachedRigidbody != _body) blocked = true;
                _body.linearVelocity = Vector2.zero;
                _body.position = blocked ? (Vector2)transform.position : pos;
                _host.Replace(candidate);
                Report(label + (backup ? " 백업 복원" : " 불러오기 완료") + (blocked ? " · 중심으로 이동" : ""));
            }
            catch (FileNotFoundException) { Report(label + " 저장 기록이 없습니다."); }
            catch (DirectoryNotFoundException) { Report(label + " 저장 기록이 없습니다."); }
            catch (Exception error)
            {
                GetComponent<ForestTravel>()?.Display(_host.Session.InForest);
                Report(label + " 불러오기 실패 · " + error.Message);
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !_saveSettings) return;
            bool notice = Time.unscaledTime < _until && _message != null;
            if (!notice && !_saveSettings.Hud) return;
            if (_style == null)
            {
                _font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 14);
                _style = new GUIStyle(GUI.skin.box) { fontSize = 14, wordWrap = true, alignment = TextAnchor.MiddleCenter };
                if (_font) _style.font = _font;
            }
            var w = _host.Session.World;
            float width = Mathf.Min(360, Screen.width - Mathf.Min(192,Screen.width*.32f) - 28);
            string text = !_saveSettings.Valid ? "저장 설정에서 서로 다른 기능 키 3개를 선택하세요." :
                notice ? _message : $"{w.Coins}닢 · 빵 {w.Bread}개   |   {_saveSettings.Save} 저장   {_saveSettings.Manual} 열기   {_saveSettings.Latest} 자동본";
            GUI.Box(new Rect(Screen.width-width-12, 12,width,notice ? 52 : 28),text,_style);
        }

        private void OnDestroy()
        {
            if (_font) Destroy(_font);
        }
    }
}
