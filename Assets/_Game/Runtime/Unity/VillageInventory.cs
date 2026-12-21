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
        private Texture2D _coin, _loaf;
        private GUIStyle _title, _label, _muted, _amount;

        public bool IsOpen { get; private set; }
        internal bool BlocksGameplay => IsOpen || _closedFrame == Time.frameCount;
        internal (int coins, int bread) Contents => (_host.Session.World.Coins, _host.Session.World.Bread);

        private void Start()
        {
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
            if (!IsOpen)
            {
                if (toggle && !_dialogue.Locked && _motor) Open();
                return;
            }

            if (toggle || keyboard?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true)
            {
                _closing = true;
                return; // 닫는 입력을 다음 프레임의 공격/구르기와 분리한다.
            }
            if (_closing && !Held("Interact") && !Held("Attack") &&
                keyboard?.spaceKey.isPressed != true && pad?.buttonEast.isPressed != true)
                Close();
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

        private static Texture2D Icon(string[] rows, Color32[] palette)
        {
            const int size = 16;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color32[size * size];
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
                if (rows[y][x] != '.') pixels[(size - 1 - y) * size + x] = palette[rows[y][x] - '1'];
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private void Prepare()
        {
            if (_title != null) return;
            _font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 26);
            _title = Label(26, Gold, FontStyle.Bold, TextAnchor.MiddleLeft);
            _label = Label(18, Linen, FontStyle.Bold, TextAnchor.MiddleLeft);
            _muted = Label(14, Faded, FontStyle.Normal, TextAnchor.MiddleLeft);
            _amount = Label(20, Gold, FontStyle.Bold, TextAnchor.MiddleRight);
            _coin = Icon(new[] {
                "................",".....111111.....","...1122332211...","..12333443321...","..123344433321..",
                ".1234434433321..",".1234343433321..",".1234343433321..",".1234434433321..",".1233344333221..",
                "..12333333221...","..12233332221...","...112222211....",".....11111......"
            }, new Color32[] { new Color32(57,36,27,255), new Color32(159,101,46,255),
                new Color32(217,161,78,255), new Color32(250,217,135,255) });
            _loaf = Icon(new[] {
                "................","................",".......1111.....","....11133311....","...1334343311...",
                "..134343443321..",".1343434433321..",".1343344333321..",".1333443333221..",".1333333322211..",
                "..12222222211...","...11111111....."
            }, new Color32[] { new Color32(59,33,28,255), new Color32(148,77,44,255),
                new Color32(201,128,64,255), new Color32(242,179,102,255) });
        }

        private void Row(Rect rect, Texture2D icon, string label, string description, string count, bool present)
        {
            Paint(rect, new Color32(33, 27, 28, 255));
            Paint(new Rect(rect.x + 1, rect.y + 1, 56, rect.height - 2), new Color32(44, 36, 35, 255));
            var previous = GUI.color;
            if (!present) GUI.color = new Color(.6f, .6f, .6f);
            GUI.DrawTexture(new Rect(rect.x + 5, rect.y + 5, 48, 48), icon);
            GUI.color = previous;
            GUI.Label(new Rect(rect.x + 68, rect.y + 5, 174, 25), label, _label);
            GUI.Label(new Rect(rect.x + 68, rect.y + 30, 220, 20), description, _muted);
            GUI.Label(new Rect(rect.xMax - 112, rect.y + 3, 98, rect.height - 6), count, _amount);
        }

        private void OnGUI()
        {
            if (!IsOpen || Event.current.type != EventType.Repaint) return;
            Prepare();
            var previousMatrix = GUI.matrix;
            int previousDepth = GUI.depth;
            GUI.depth = -50;
            Paint(new Rect(0, 0, Screen.width, Screen.height), new Color32(14, 10, 15, 155));
            float scale = Mathf.Min(1.35f, Mathf.Min(Screen.width / 456f, Screen.height / 306f));
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 424 * scale) * .5f,
                (Screen.height - 274 * scale) * .5f), Quaternion.identity, new Vector3(scale, scale, 1));
            Paint(new Rect(6, 7, 424, 274), new Color32(12, 9, 12, 185));
            Paint(new Rect(0, 0, 424, 274), new Color32(128, 93, 60, 255));
            Paint(new Rect(2, 2, 420, 270), new Color32(27, 22, 25, 255));
            Paint(new Rect(8, 8, 408, 258), new Color32(50, 39, 39, 255));
            Paint(new Rect(9, 9, 406, 256), new Color32(29, 24, 28, 255));
            GUI.Label(new Rect(24, 14, 260, 40), "여행자의 가방", _title);
            Paint(new Rect(24, 61, 376, 1), new Color32(103, 76, 55, 255));
            var (coins, bread) = Contents;
            Row(new Rect(24, 75, 376, 58), _coin, "소지금", "검은 강 마을에서 쓰는 동전", $"{coins}닢", coins > 0);
            Row(new Rect(24, 144, 376, 58), _loaf, "빵", "마을 제빵사가 구운 식량", $"{bread}개", bread > 0);
            Paint(new Rect(24, 219, 376, 1), new Color32(103, 76, 55, 255));
            GUI.Label(new Rect(24, 230, 376, 24), _closing ? "누르고 있는 버튼을 놓으면 닫힙니다." :
                Gamepad.current != null ? "I / Esc   ·   View / B  닫기" : "I / Esc  닫기", _muted);
            GUI.matrix = previousMatrix;
            GUI.depth = previousDepth;
        }

        private void OnDestroy()
        {
            if (_font) Destroy(_font);
            if (_coin) Destroy(_coin);
            if (_loaf) Destroy(_loaf);
        }
    }
}
