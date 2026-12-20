using Ashbound.Domain;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashbound.Unity
{
    /// <summary>숲 공터의 훈련 표적. 명중 횟수는 연습용이며 저장하지 않는다.</summary>
    [DefaultExecutionOrder(475)]
    public sealed class ForestPractice : MonoBehaviour
    {
        [SerializeField] private AttackSettings _settings;
        private readonly AttackSwing _swing = new AttackSwing();
        private ForestTravel _travel;
        private VillageDialogue _dialogue;
        private Transform _player, _target;
        private InputAction _attack;
        private Vector2 _aim = Vector2.up;
        private int _count;
        internal int Hits => _count;
        private Vector2 _locked;
        private float _reach, _minDot;
        private Camera _camera;
        private Ashbound.Application.GameSession _session;
        private SessionHost _host;
        private Texture2D _texture;
        private Sprite _sprite;

        private void Start()
        {
            _travel = GetComponent<ForestTravel>();
            _dialogue = GetComponent<VillageDialogue>();
            _host = GetComponent<SessionHost>();
            _player = GetComponentInChildren<PlayerMotor>().transform;
            _camera = Camera.main;
            _attack = InputSystem.actions.FindAction("Player/Attack", true);
            _attack.Enable();
            var woods = transform.Find("숲길");
            if (!woods || !_settings) { enabled = false; return; }
            _target = new GameObject("연습 표적").transform;
            _target.SetParent(woods, false);
            // 고정 팔레트의 나무 받침과 짚 과녁을 16 PPU 픽셀로 그린다.
            _texture = new Texture2D(16, 22) { filterMode = FilterMode.Point };
            for (int y = 0; y < 22; y++)
            for (int x = 0; x < 16; x++)
            {
                int r = (x-7)*(x-7) + (y-14)*(y-14);
                Color32 ink = r < 6 ? new Color32(169,73,48,255) : r < 27 ? new Color32(225,184,112,255) :
                    r < 55 ? new Color32(152,109,66,255) : x >= 6 && x <= 8 && y < 14 ?
                    new Color32(102,71,55,255) : new Color32(0,0,0,0);
                _texture.SetPixel(x,y,ink);
            }
            _texture.Apply();
            _sprite = Sprite.Create(_texture,new Rect(0,0,16,22),new Vector2(.5f,0),16);
            var renderer = _target.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = _sprite;
            renderer.sortingOrder = 2;
        }

        private void Update()
        {
            if (_session != _host.Session) { _session = _host.Session; _swing.Cancel(); _count = 0; }
            if (!_travel.Outside || _dialogue.Locked) { _swing.Cancel(); return; }
            if (!_swing.Busy)
            {
                Vector2 stick = Gamepad.current?.rightStick.ReadValue() ?? Vector2.zero;
                if (stick.sqrMagnitude > .1f) _aim = stick.normalized;
                else if (Mouse.current != null && _camera)
                {
                    Vector2 point = _camera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                    Vector2 delta = point - (Vector2)_player.position;
                    if (delta.sqrMagnitude > .0001f) _aim = delta.normalized;
                }
                if (_attack.WasPressedThisFrame() && _swing.Begin(_settings.windup,_settings.active,_settings.recovery))
                {
                    _locked = _aim;
                    _reach = _settings.reach;
                    _minDot = Mathf.Cos(_settings.angle * .5f * Mathf.Deg2Rad);
                }
            }
            if (!_swing.Step(Time.deltaTime)) return;
            Vector2 offset = _target.localPosition - _player.localPosition;
            if (_swing.Hit(_target.GetInstanceID(),offset.magnitude,offset == Vector2.zero ? 1 : Vector2.Dot(_locked,offset.normalized),_reach,_minDot))
                _count++;
        }

        private void OnGUI()
        {
            if (!_travel || !_travel.Outside || _dialogue.Locked || !_camera) return;
            Vector2 dir = _swing.Busy ? _locked : _aim;
            Vector3 tip = _camera.WorldToScreenPoint(_player.position + (Vector3)dir * transform.lossyScale.x * (_swing.Busy ? _reach : _settings.reach));
            GUI.Label(new Rect(tip.x-5,Screen.height-tip.y-10,24,24), _swing.Winding ? "!" : "+");
            GUI.Box(new Rect(12,54,140,26),"HITS   " + _count);
        }

        private void OnDestroy() { if (_sprite) Destroy(_sprite); if (_texture) Destroy(_texture); }
    }
}
