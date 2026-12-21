using System;
using System.Collections.Generic;
using Ashbound.Domain;
using Ashbound.Application;
using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>기존 상호작용이 조사할 수 있는 마을 주민 지점이다.</summary>
    internal sealed class TownVillagerMarker
    {
        internal string Id { get; }
        internal string Label { get; }
        internal Transform Transform { get; }

        internal TownVillagerMarker(string id, string label, Transform transform)
        { Id = id; Label = label; Transform = transform; }
    }

    /// <summary>일과로 목적지를 선택하고, 화면에서는 주민이 자기 속도로 직접 걸어가며 잠시 멈춘다.</summary>
    public sealed class TownVillagers : MonoBehaviour
    {
        private const int Cell = 32;
        private const int PixelsPerUnit = 16;
        // 일과 ID 순서와 스프라이트 열의 직업 순서는 독립적이다.
        private static readonly int[] ArtColumns = { 3, 1, 2, 0, 4, 5 };
        private readonly List<TownVillagerMarker> _markers = new List<TownVillagerMarker>();
        private readonly List<Sprite> _ownedSprites = new List<Sprite>();
        private readonly List<SpriteRenderer> _views = new List<SpriteRenderer>();
        private SessionHost _host;
        private Sprite[,] _atlas;
        private Texture2D _fallback;

        private sealed class Walker
        {
            internal TownVisit Visit;
            internal readonly Queue<Vector2> Path = new Queue<Vector2>();
            internal int Leg;
            internal float Pause, Stride;
            internal TownFacing Facing;
            internal bool Travelling, NeedsRoute;
        }
        private readonly List<Walker> _walkers = new List<Walker>();
        private VillagePedestrianMap _map;
        private VillageDialogue _dialogue;
        private Transform _player;
        private GameSession _lastSession;
        private int _lastMinute;

        internal IReadOnlyList<TownVillagerMarker> Markers => _markers;

        /// <summary>마을 표시 그룹에 붙인다. 월드 위치와 조명을 맞추려면 지역 준비 중에 한 번 호출한다.</summary>
        public static TownVillagers Mount(Transform villageOnlyParent, SessionHost host)
        {
            if (!villageOnlyParent || !host) throw new ArgumentNullException(!villageOnlyParent ? nameof(villageOnlyParent) : nameof(host));
            var prior = villageOnlyParent.GetComponentInChildren<TownVillagers>(true);
            if (prior) return prior;
            var root = new GameObject("변두리 주민");
            root.transform.SetParent(villageOnlyParent, false);
            var result = root.AddComponent<TownVillagers>();
            result.Initialize(host);
            return result;
        }

        private void Initialize(SessionHost host)
        {
            _host = host;
            _dialogue = host.GetComponent<VillageDialogue>();
            var motor = host.GetComponentInChildren<PlayerMotor>();
            _player = motor ? motor.transform : null;
            var texture = Resources.Load<Texture2D>("VillageExpansion/Townsfolk");
            _atlas = new Sprite[TownResidents.All.Count, 3];
            bool usable = texture && texture.width == TownResidents.All.Count * Cell && texture.height == 3 * Cell;
            Sprite fallback = null;
            if (!usable)
            {
                // 미술 로드 실패가 상호작용 및 일정 검증을 막지는 않게 한다.
                _fallback = new Texture2D(8, 16) { name = "Town resident placeholder", filterMode = FilterMode.Point };
                var pixels = new Color32[8 * 16];
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 8; x++)
                    {
                        bool body = y >= 2 && y < 10 && x >= 1 && x <= 6;
                        bool head = y >= 10 && y <= 14 && x >= 2 && x <= 5;
                        if (body || head) pixels[y * 8 + x] = head ? new Color32(192, 149, 112, 255) : new Color32(96, 89, 79, 255);
                    }
                _fallback.SetPixels32(pixels);
                _fallback.Apply();
                fallback = NewSprite(_fallback, new Rect(0, 0, 8, 16), new Vector2(.5f, .125f));
            }
            for (int i = 0; i < TownResidents.All.Count; i++)
            {
                var schedule = TownResidents.All[i];
                var feet = new GameObject(schedule.Name + " · " + schedule.Job);
                feet.transform.SetParent(transform, false);
                var body = new GameObject("주민 원화");
                body.transform.SetParent(feet.transform, false);
                var view = body.AddComponent<SpriteRenderer>();
                view.sortingOrder = 2;
                _markers.Add(new TownVillagerMarker(schedule.Id, schedule.Name + " (" + schedule.Job + ")", feet.transform));
                _views.Add(view);
                _walkers.Add(new Walker());
                for (int row = 0; row < 3; row++)
                    _atlas[i, row] = usable
                        ? NewSprite(texture, new Rect(ArtColumns[i] * Cell, (2 - row) * Cell, Cell, Cell), new Vector2(.5f, .125f))
                        : fallback;
            }
            PlaceForSession();
        }

        private Sprite NewSprite(Texture2D texture, Rect rect, Vector2 pivot)
        {
            var sprite = Sprite.Create(texture, rect, pivot, PixelsPerUnit, 0, SpriteMeshType.FullRect);
            _ownedSprites.Add(sprite);
            return sprite;
        }

        private void PlaceForSession()
        {
            if (!_host || _host.Session == null) return;
            _lastSession = _host.Session;
            _lastMinute = _lastSession.AbsoluteMinute;
            double minute = _lastSession.Clock.MinuteOfDay;
            for (int i = 0; i < _walkers.Count; i++)
            {
                var schedule = TownResidents.All[i];
                var sample = schedule.Sample(minute);
                var person = _walkers[i];
                person.Visit = schedule.Appointment(minute);
                person.Path.Clear();
                person.Leg = 0;
                person.Travelling = sample.Activity == TownActivity.Walking;
                person.NeedsRoute = person.Travelling;
                person.Pause = .35f + i * .12f;
                person.Facing = sample.Facing;
                _markers[i].Transform.localPosition = new Vector2(sample.Position.X, sample.Position.Y);
                Render(i, person, false);
            }
        }

        private void Update()
        {
            if (!_host || _host.Session == null || _host.Session.CurrentRegionId != GameSession.StartRegionId) return;
            if (_lastSession != _host.Session || _host.Session.AbsoluteMinute - _lastMinute > 30)
            { PlaceForSession(); return; }
            _lastMinute = _host.Session.AbsoluteMinute;
            if (_map == null) _map = new VillagePedestrianMap(_host.transform);
            if (_dialogue && _dialogue.Locked && !_dialogue.OpeningActive) return;
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            double minute = _host.Session.Clock.MinuteOfDay;
            Vector2 player = _player ? (Vector2)_host.transform.InverseTransformPoint(_player.position)
                : Vector2.one * 200;
            for (int i = 0; i < _walkers.Count; i++)
            {
                var person = _walkers[i];
                var schedule = TownResidents.All[i];
                var feet = _markers[i].Transform;
                Vector2 before = feet.localPosition;
                var appointment = schedule.Appointment(minute);
                if (appointment != person.Visit || person.NeedsRoute)
                {
                    person.Visit = appointment;
                    person.NeedsRoute = false;
                    person.Leg = 0;
                    person.Pause = .2f;
                    _map.Route(person.Path, before, Coordinate(appointment.Position));
                    person.Travelling = person.Path.Count != 0;
                }
                else if (person.Path.Count == 0 && appointment.Activity != TownActivity.Home &&
                    (person.Pause -= dt) <= 0)
                {
                    person.Leg = (person.Leg + 1) & 3;
                    _map.Route(person.Path, before, Coordinate(schedule.DutyWaypoint(appointment, person.Leg)));
                    // 심부름마다 보행과 작업 시간을 섞고, 막힌 목적지는 시간이 지난 뒤 다른 작업으로 넘어간다.
                    person.Pause = person.Leg == 0 ? 2.1f + .24f * i : .6f + .11f * i;
                }

                Vector2 next = before;
                if (person.Path.Count != 0)
                {
                    Vector2 goal = person.Path.Peek();
                    next = _map.Step(before, goal, (1.14f + i * .07f) * dt, player, i);
                    if ((goal - next).sqrMagnitude <= .0025f) person.Path.Dequeue();
                    if (person.Path.Count == 0) person.Travelling = false;
                }
                Vector2 movement = next - before;
                bool walking = movement.sqrMagnitude > .0000001f;
                if (walking)
                {
                    feet.localPosition = next;
                    person.Stride += movement.magnitude;
                    person.Facing = Mathf.Abs(movement.x) > Mathf.Abs(movement.y)
                        ? (movement.x < 0 ? TownFacing.West : TownFacing.East)
                        : (movement.y < 0 ? TownFacing.South : TownFacing.North);
                }
                Render(i, person, walking);
            }
        }

        private static Vector2 Coordinate(TownPoint p) => new Vector2(p.X, p.Y);

        private void Render(int i, Walker person, bool walking)
        {
            var view = _views[i];
            int row = person.Facing == TownFacing.South ? 0 : person.Facing == TownFacing.North ? 2 : 1;
            bool home = person.Visit.Activity == TownActivity.Home &&
                ((Vector2)_markers[i].Transform.localPosition - Coordinate(person.Visit.Position)).sqrMagnitude <= .01f;
            view.enabled = !home;
            view.sprite = _atlas[i, row];
            view.flipX = person.Facing == TownFacing.West;
            float step = walking && ((int)(person.Stride * 8) & 1) == 1 ? 1f / PixelsPerUnit : 0;
            view.transform.localPosition = new Vector3(0, step, 0);
        }

        internal Transform FindAwake(string id)
        {
            if (!isActiveAndEnabled) return null;
            for (int i = 0; i < _markers.Count; i++)
                if (string.Equals(id, _markers[i].Id, StringComparison.Ordinal) && _views[i].enabled)
                    return _markers[i].Transform;
            return null;
        }

        /// <summary>현재 보이는 주민의 시각대별 짧은 말만 돌려준다. 대화 선택이나 사건 상태는 변경하지 않는다.</summary>
        internal bool TryDescribe(string id, out string line)
        {
            line = null;
            if (!FindAwake(id) || !_host || _host.Session == null) return false;
            for (int i = 0; i < _markers.Count; i++)
            {
                if (!string.Equals(id, _markers[i].Id, StringComparison.Ordinal)) continue;
                line = TownResidents.All[i].Speech(_walkers[i].Visit, _walkers[i].Travelling);
                // 실제 다음 날 제빵사 가판대가 다시 채워진 뒤, 시장에 있는 주민만 자기 눈으로 본 일을 말한다.
                var world = _host.Session.World;
                Vector2 here = _host.transform.InverseTransformPoint(_markers[i].Transform.position);
                var market = _host.GetComponent<VillageSigns>()?.Post(0);
                if (world.Applied && market && Vector2.Distance(here, (Vector2)_host.transform.InverseTransformPoint(market.position)) < 4f)
                {
                    if (world.Stock > 0)
                        line = "“빵집에서 갓 구운 냄새가 나네. 오늘은 한 덩이 사 갈 수 있겠어.”";
                    else
                        line = "“오늘도 화덕이 식어 있군. 아이들한테 줄 게 마땅치 않겠어.”";
                }
                return true;
            }
            return false;
        }

        private void OnDestroy()
        {
            foreach (var sprite in _ownedSprites) if (sprite) Destroy(sprite);
            if (_fallback) Destroy(_fallback);
        }
    }
}
