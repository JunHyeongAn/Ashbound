using System.Collections.Generic;
using Ashbound.Domain;
using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>마을의 시간, 색과 실루엣을 같은 프레임의 시각에서 계산한다.</summary>
    [DefaultExecutionOrder(500)]
    [RequireComponent(typeof(SessionHost))]
    public sealed class VillageDaylight : MonoBehaviour
    {
        [SerializeField, Tooltip("세계 시간과 조명 설정")] private DaylightSettings _daylight;
        [SerializeField, Tooltip("지면 투영용 셰이더")] private Shader _shadowShader;

        private VillageDialogue _dialogue;
        private SessionHost _host;
        private WorldClock _clock => _host.Session.Clock;
        private VillageSigns _buildings;
        private Transform _player;
        private Material _material;
        private SpriteRenderer[] _views;
        private readonly List<ProjectedShadow> _shadows = new List<ProjectedShadow>();
        private int _preview = -1;
        private int _lastMinute = -1;
        private string _label;

        /// <summary>음수면 실시간, 그 외에는 미리 볼 하루 안의 분이다. 세션을 변경하지 않는다.</summary>
        public int PreviewMinute
        {
            get => _preview;
            set => _preview = Mathf.Clamp(value, -1, 1439);
        }

        private void Start()
        {
            _dialogue = GetComponent<VillageDialogue>();
            _host = GetComponent<SessionHost>();
            if (!_daylight || !_shadowShader)
            {
                Debug.LogError("[AB-010] 시간 설정과 그림자 셰이더 연결을 확인하세요.", this);
                enabled = false;
                return;
            }

            // 실행 순서 500에서 마을 생성과 보행 시트 연결이 끝난 뒤 한 번만 수집한다.
            _buildings = GetComponent<VillageSigns>();
            var motor = GetComponentInChildren<PlayerMotor>();
            if (motor) _player = motor.transform;
            _views = GetComponentsInChildren<SpriteRenderer>(true);
            _material = new Material(_shadowShader);
            foreach (var view in _views)
                if (view.sortingOrder > 0)
                    _shadows.Add(new ProjectedShadow(view, _material));
            // 475번 전투 입력 초기화까지 끝난 뒤 기존 입력 상태를 보존하고 도착 연출을 시작한다.
            VillageOpening.Mount(_dialogue);
        }

        private void Update()
        {
            if (_dialogue && _dialogue.Locked) return;
            if (_preview < 0 && _daylight.Rate > 0 && Time.deltaTime > 0)
                _clock.Advance(Time.deltaTime * (double)_daylight.Rate);
        }

        private void LateUpdate()
        {
            double minute = _preview >= 0 ? _preview : _clock.MinuteOfDay;
            var sun = new SunPath(minute, _daylight.Sunrise, _daylight.Sunset);
            bool indoors = _host.Session.CurrentRegionId == RegionGraybox.InnId;
            Color tint = indoors ? new Color32(255,224,183,255) : _daylight.Tint(sun);
            foreach (var view in _views)
                if (view) view.color = tint;
            if (_buildings) _buildings.ApplyOcclusion(_player);
            _material.SetFloat("_Opacity", (float)sun.Direct * _daylight.Opacity);
            var offset = new Vector2((float)sun.X, (float)sun.Y) * _daylight.Length;
            foreach (var shadow in _shadows)
                shadow.Project(offset, !indoors && sun.Direct > 0 && _daylight.Opacity > 0);

            int stamp = _preview >= 0 ? -2 - _preview : _clock.AbsoluteMinute;
            if (stamp == _lastMinute) return;
            _lastMinute = stamp;
            string day = _preview >= 0 ? "PREVIEW" : $"DAY {_clock.Day}";
            _label = $"{day}    {(int)minute / 60:00}:{(int)minute % 60:00}";
        }

        private SkyDialView _dial;
        private void OnGUI()
        {
            if (_dialogue && _dialogue.OpeningActive) return;
            if (_daylight && _daylight.ShowClock && VillageInventory.ClockVisible && _label != null)
            {
                if (Event.current.type != EventType.Repaint) return;
                _dial ??= new SkyDialView();
                float width = Mathf.Min(_daylight.DialWidth,Screen.width*.32f);
                _dial.Draw(new Rect(8,4,width,width*51/97), (int)(_preview >= 0 ? _preview : _clock.MinuteOfDay),
                    _daylight.Sunrise, _daylight.Sunset);
                GUI.Box(new Rect(8,4+width*51/97,width,21),_label);
            }
        }

        private void OnDestroy()
        {
            _dial?.Release();
            foreach (var shadow in _shadows) shadow.Release();
            if (_material) Destroy(_material);
        }
    }
}
