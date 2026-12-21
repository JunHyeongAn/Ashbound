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
        [SerializeField] private Texture2D _attackSheet;
        private TravelerView _view;
        private readonly AttackSwing _swing = new AttackSwing();
        private ForestTravel _travel;
        private VillageDialogue _dialogue;
        internal EquipmentSettings Gear => _gear;
        private VillageInventory _inventory;
        private Transform _player, _target;
        private InputAction _attack;
        private Vector2 _aim = Vector2.up;
        private PlayerMotor _motor;
        private float _dodgeLeft;
        private void ResetMove()
        {
            _dodgeLeft = 0;
            _motor.PracticeSpeed = 1;
            _motor.DodgeDirection = Vector2.zero;
        }
        private PracticeDuel _duel;
        [SerializeField] private EquipmentSettings _gear;
        private int _weaponAtStart;
        [SerializeField] private EnemySettings _enemies;
        [SerializeField] private Texture2D _opponents;
        private ForestEncounter _encounter;
        private int _damage;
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
            _inventory = GetComponent<VillageInventory>();
            _host = GetComponent<SessionHost>();
            _player = GetComponentInChildren<PlayerMotor>().transform;
            _motor = _player.GetComponent<PlayerMotor>();
            _view = _player.GetComponent<TravelerView>();
            _view.LoadAttack(_attackSheet);
            _camera = Camera.main;
            _attack = InputSystem.actions.FindAction("Player/Attack", true);
            _attack.Enable();
            var woods = transform.Find("숲길");
            if (!woods || !_settings) { enabled = false; return; }
            _encounter = new ForestEncounter(woods,_opponents,_enemies);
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
            if (_inventory && _inventory.BlocksGameplay) return;
            if (_session != _host.Session) { _session = _host.Session; _encounter.Bind(_session); ResetMove(); _swing.Cancel(); _count = 0; _duel = null; }
            if (!_travel.Outside) _duel = null;
            if (!_dialogue.Locked && _duel == null)
                _session.Combat.Advance(Time.deltaTime, _settings.fieldRegen, !_swing.Busy);
            if (!_travel.Outside || _dialogue.Locked) { ResetMove(); _swing.Cancel(); _view.Pose(-1,_aim); return; }
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            if (keyboard?.tKey.wasPressedThisFrame == true || pad?.startButton.wasPressedThisFrame == true)
            {
                _swing.Cancel();
                if (_duel != null && _duel.Playing) _duel = null;
                else
                {
                    _duel = new PracticeDuel();
                    _duel.Start(_settings.health,_settings.targetHealth,_settings.period,_settings.parry,_settings.cost,_settings.regen);
                }
            }
            if (_duel == null) _encounter.Step(_player.localPosition, keyboard?.fKey.wasPressedThisFrame == true ||
                pad?.rightStickButton.wasPressedThisFrame == true, Time.deltaTime);
            bool guarding = Mouse.current?.rightButton.isPressed == true || pad?.leftShoulder.isPressed == true;
            bool moving = _motor.Intent.sqrMagnitude > .01f;
            bool dodge = keyboard?.spaceKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true;
            bool run = keyboard?.leftShiftKey.isPressed == true || pad?.leftStickButton.isPressed == true;
            if (_duel == null || !_duel.Playing) ResetMove();
            if (_dodgeLeft <= 0 && dodge && !_swing.Busy && _duel?.Spend(_settings.dodgeCost) == true)
            {
                _dodgeLeft = _settings.dodgeSeconds;
                _motor.DodgeDirection = moving ? _motor.Intent.normalized : _aim;
            }
            bool evading = _dodgeLeft > 0;
            bool sprint = !evading && !guarding && !_swing.Busy && moving && run &&
                _duel?.Spend(_settings.sprintDrain * Time.deltaTime) == true;
            _motor.PracticeSpeed = evading ? _settings.dodgeSpeed : sprint ? _settings.sprintSpeed : 1;
            if (!evading) _motor.DodgeDirection = Vector2.zero;
            float safe = Mathf.Min(Time.deltaTime,_dodgeLeft);
            if (safe > 0) _duel?.Step(safe,false,false,false);
            _dodgeLeft -= safe;
            _duel?.Step(Time.deltaTime-safe,guarding && !_swing.Busy,
                Vector2.Distance(_target.localPosition,_player.localPosition) <= _settings.counterRange,!sprint);
            if (!_swing.Busy && !evading && keyboard != null)
            {
                var equipment = _session.Equipment;
                if (keyboard.digit0Key.wasPressedThisFrame) equipment.Equip(0);
                if (keyboard.digit1Key.wasPressedThisFrame) equipment.Equip(1);
                if (keyboard.digit2Key.wasPressedThisFrame) equipment.Equip(2);
                if (keyboard.digit3Key.wasPressedThisFrame) equipment.Equip(3);
            }
            if (!_swing.Busy && !evading)
            {
                Vector2 stick = Gamepad.current?.rightStick.ReadValue() ?? Vector2.zero;
                if (stick.sqrMagnitude > .1f) _aim = stick.normalized;
                else if (Mouse.current != null && _camera)
                {
                    Vector2 point = _camera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                    Vector2 delta = point - (Vector2)_player.position;
                    if (delta.sqrMagnitude > .0001f) _aim = delta.normalized;
                }
                var job = _settings.playerClass;
                bool special = keyboard?.qKey.wasPressedThisFrame == true || pad?.rightShoulder.wasPressedThisFrame == true;
                var skill = special && job ? job.skill : null;
                var weapon = _gear.At(_session.Equipment.Slot);
                float speed = skill ? skill.timeMultiplier : 1;
                if ((skill || _attack.WasPressedThisFrame()) &&
                    _swing.Begin(_settings.windup*speed,_settings.active*speed,_settings.recovery*speed))
                {
                    // 유효한 모션이 시작되고 나서 비용을 검사한다. 실패한 시작은 타격을 생성하지 않는다.
                    float costMultiplier = (skill ? skill.costMultiplier : 1) * (weapon?.cost ?? 1);
                    float fieldCost = (skill ? _settings.fieldSkillCost : _settings.fieldAttackCost) * (weapon?.cost ?? 1);
                    if (_session.Training.Has(0)) { costMultiplier *= .9f; fieldCost *= .9f; }
                    float totalSeconds = (_settings.windup + _settings.active + _settings.recovery) * speed;
                    bool paid = _duel == null
                        ? _session.Combat.TrySpend(fieldCost, Mathf.Min(CombatResources.MaximumTimerSeconds, totalSeconds + _settings.fieldRestDelay))
                        : _duel.Attack(costMultiplier);
                    if (!paid) { _swing.Cancel(); _view.Pose(-1, _aim); return; }
                    _locked = _aim;
                    _weaponAtStart = _session.Equipment.Slot;
                    _damage = (skill ? skill.damage : 1) + (weapon?.bonus ?? 0) + (_session.Training.Has(1) ? 1 : 0);
                    _reach = (_settings.reach + (_session.Training.Has(2) ? .35f : 0)) * (skill ? skill.reachMultiplier : 1) * (weapon?.reach ?? 1);
                    _minDot = Mathf.Cos(_settings.angle * .5f * Mathf.Deg2Rad);
                }
            }
            bool active = _swing.Step(Time.deltaTime);
            _view.Pose(_swing.Frame,_locked);
            if (!active) return;
            if (_duel == null)
            {
                int hits = _encounter.Strike(_swing,_player.localPosition,_locked,_reach,_minDot,_damage);
                for(int i=0;i<hits;i++) _session.Equipment.Wear(_weaponAtStart);
            }
            Vector2 offset = _target.localPosition - _player.localPosition;
            if (_swing.Hit(_target.GetInstanceID(),offset.magnitude,offset == Vector2.zero ? 1 : Vector2.Dot(_locked,offset.normalized),_reach,_minDot))
            {
                _count++;
                _session.Equipment.Wear(_weaponAtStart);
                _duel?.Strike(_damage);
            }
        }

        private void OnGUI()
        {
            if (!_travel || !_travel.Outside || _dialogue.Locked || !_camera) return;
            if (_duel == null) _encounter?.Draw(_camera);
            Vector2 dir = _swing.Busy ? _locked : _aim;
            Vector3 tip = _camera.WorldToScreenPoint(_player.position + (Vector3)dir * transform.lossyScale.x * (_swing.Busy ? _reach : (_settings.reach + (_host.Session.Training.Has(2) ? .35f : 0)) * (_gear.At(_host.Session.Equipment.Slot)?.reach ?? 1)));
            GUI.Label(new Rect(tip.x-5,Screen.height-tip.y-10,24,24), _swing.Winding ? "!" : "+");
            string status = _duel == null ? $"HP {_host.Session.Combat.Health}    STA {(int)_host.Session.Combat.Stamina}    HITS {_count}    T / START : DUEL" :
                $"HP {_duel.Health}    STA {(int)_duel.Energy}    TARGET {_duel.Target}    " +
                (_duel.Playing && _duel.Countdown <= .55f ? "COUNTER!" : _duel.Notice);
            int slot = _host.Session.Equipment.Slot;
            var item = _gear.At(slot);
            string gear = item == null ? "UNARMED" : $"{item.label}  {_host.Session.Equipment.Condition(slot)}/100  DMG +{item.bonus}   RNG ×{item.reach:0.##}   STA ×{item.cost:0.##}";
            float width = Mathf.Min(410,Screen.width-24);
            GUI.Box(new Rect(12,136,width,24),status);
            GUI.Box(new Rect(12,161,width,24),"0–3    " + gear);
        }

        private void OnDestroy() { _encounter?.Release(); if (_sprite) Destroy(_sprite); if (_texture) Destroy(_texture); }
    }
}
