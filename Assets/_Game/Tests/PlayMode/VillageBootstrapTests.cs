using System.Collections;
using Ashbound.Unity;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Ashbound.Tests.PlayMode
{
    /// <summary>실제 빌드 목록을 통해 마을에 재진입할 때 세션 수명을 확인한다.</summary>
    [Category("AB-003")]
    public sealed class VillageBootstrapTests
    {
        private const string Path = "Assets/_Game/Scenes/Village.unity";

        [SetUp]
        public void BypassOpeningForExistingRegression() => VillageOpening.SuppressForTests = true;

        [UnityTest, Category("AB-031")]
        public IEnumerator ForestPractice_HeldButtonHitsOnce()
        {
            yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(Path));
            yield return null;
            var practice = Object.FindFirstObjectByType<ForestPractice>();
            var body = practice.GetComponentInChildren<PlayerMotor>().GetComponent<Rigidbody2D>();
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                Assert.IsTrue(practice.GetComponent<ForestTravel>().MoveTo(true));
                body.position = practice.transform.TransformPoint(Vector3.down);
                InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = Vector2.up }
                    .WithButton(GamepadButton.West));
                yield return new WaitForSeconds(.8f);
                Assert.AreEqual(1, practice.Hits);
            }
            finally { InputSystem.RemoveDevice(pad); }
        }

        /// <summary>이전 호스트가 정리되고 새 씬에 새 세션 하나만 존재해야 한다.</summary>
        [UnityTest]
        public IEnumerator Village_LoadedTwice_HasOneFreshSession()
        {
            int index = SceneUtility.GetBuildIndexByScenePath(Path);
            Assert.That(index, Is.GreaterThanOrEqualTo(0));
            SessionHost previous = null;
            Ashbound.Application.GameSession previousSession = null;

            for (int entry = 0; entry < 2; entry++)
            {
                yield return SceneManager.LoadSceneAsync(index, LoadSceneMode.Single);
                yield return null; // 모든 Awake 뒤에 실행되는 Bootstrap.Start까지 기다린다.

                var scene = SceneManager.GetActiveScene();
                Assert.That(scene.path, Is.EqualTo(Path));
                var hosts = Object.FindObjectsByType<SessionHost>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None);
                var roots = Object.FindObjectsByType<VillageBootstrap>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None);
                Assert.That(hosts.Length, Is.EqualTo(1));
                Assert.That(roots.Length, Is.EqualTo(1));
                Assert.That(hosts[0].gameObject.scene, Is.EqualTo(scene));
                Assert.That(roots[0].gameObject, Is.SameAs(hosts[0].gameObject));
                Assert.That(roots[0].Session, Is.Not.Null);
                Assert.That(roots[0].Session, Is.SameAs(hosts[0].Session));
                Assert.That(roots[0].Session, Is.Not.SameAs(previousSession));
                if (entry > 0)
                    Assert.That(previous == null, Is.True, "이전 씬의 호스트가 남았습니다.");

                // AB-004. 단독 재진입 시 이전 씬의 플레이어도 함께 정리돼야 한다.
                var players = Object.FindObjectsByType<PlayerMotor>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None);
                Assert.That(players.Length, Is.EqualTo(1));
                Assert.That(players[0].GetComponent<SpriteRenderer>().sprite, Is.Not.Null);
                // 크기를 줄여도 스프라이트 한 칸과 발 충돌체의 비율은 일정하다.
                float unit = roots[0].transform.lossyScale.x;
                Assert.That(unit, Is.InRange(.5f, 1f));
                var yard = roots[0].GetComponent<MovementYard>();
                float size = yard.PlayerScale;
                Assert.That(size, Is.InRange(.5f, 1f));
                Assert.That(players[0].GetComponent<CircleCollider2D>().bounds.extents.x,
                    Is.EqualTo(.32f * unit * size).Within(.001f));
                Assert.That(players[0].GetComponent<SpriteRenderer>().bounds.size.y,
                    Is.EqualTo(2f * unit * size).Within(.001f));
                // 이슈 #5. 화면 비율 전환 후에도 16:9 기준 배율에서 보정해야 한다.
                var camera = Camera.main;
                Assert.That(camera, Is.Not.Null);
                float baseline = roots[0].GetComponent<MovementYard>().ReferenceSize;
                foreach (float aspect in new[] { 16f / 9f, 4f / 3f, 16f / 9f })
                {
                    camera.aspect = aspect;
                    yield return null;
                    Assert.That(camera.orthographicSize, Is.EqualTo(aspect > 1.5f ? baseline : baseline * 4f / 3f).Within(.001f));
                }
                camera.ResetAspect();

                // 각 목적지의 발 위치에 실제 플레이어 충돌 반경만큼 공간이 있어야 한다.
                foreach (string label in new[] { "시장", "창고", "부두", "성문", "귀가" })
                {
                    var sign = roots[0].transform.Find(label);
                    Assert.That(sign, Is.Not.Null, label);
                    Assert.That(sign.GetComponent<SpriteRenderer>().sprite, Is.Not.Null);
                    var facade = sign.Find(label + " 외관");
                    Assert.That(facade, Is.Not.Null, label);
                    Assert.That(facade.GetComponent<SpriteRenderer>().sprite, Is.Not.Null);
                    var wall = facade.GetComponent<BoxCollider2D>();
                    if (label == "부두")
                        Assert.That(wall, Is.Null);
                    else if (label == "성문")
                    {
                        Assert.That(sign.localPosition.y, Is.GreaterThan(11));
                        Assert.That(wall.enabled, Is.False);
                        var root = roots[0].transform;
                        Assert.That(root.Find("North Curtain West").GetComponent<BoxCollider2D>().enabled, Is.True);
                        Assert.That(root.Find("North Curtain East").GetComponent<BoxCollider2D>().enabled, Is.True);
                    }
                    else
                    {
                        Assert.That(wall, Is.Not.Null);
                        Assert.That(wall.OverlapPoint(wall.bounds.center), Is.True);
                        Assert.That(wall.OverlapPoint(sign.position), Is.False);
                    }
                    foreach (var hit in Physics2D.OverlapCircleAll(sign.position, .32f * unit * size))
                        Assert.That(hit.gameObject, Is.SameAs(players[0].gameObject), label);
                }
                previous = hosts[0];
                previousSession = hosts[0].Session;
            }
        }

        /// <summary>같은 세션에서 지도와 표지가 교체되고 양쪽에 그림자가 연결되어야 한다.</summary>
        [UnityTest, Category("AB-030")]
        public IEnumerator Forest_RoundTripKeepsSessionAndReplacesPosts()
        {
            yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(Path));
            yield return null;
            var host = Object.FindFirstObjectByType<SessionHost>();
            host.GetComponent<VillageSave>().enabled = false;
            var session = host.Session;
            var travel = host.GetComponent<ForestTravel>();
            var gate = host.GetComponent<VillageSigns>().Post(3);
            var body = host.GetComponentInChildren<PlayerMotor>().GetComponent<Rigidbody2D>();
            int start = session.AbsoluteMinute;
            Assert.IsTrue(travel.MoveTo(true));
            Assert.AreEqual(start + travel.Minutes, session.AbsoluteMinute);
            Assert.IsFalse(gate.gameObject.activeInHierarchy);
            Assert.IsTrue(travel.Post(0).gameObject.activeInHierarchy);
            Assert.IsNotNull(travel.Post(1).Find("Sun shadow"));
            Assert.AreEqual((Vector2)travel.Post(2).position, body.position);
            yield return null;
            Assert.AreEqual("return", host.GetComponent<VillageInteraction>().CurrentId);
            Assert.IsTrue(travel.MoveTo(false));
            yield return null;
            Assert.AreSame(session, host.Session);
            Assert.IsFalse(travel.Outside);
            Assert.IsTrue(gate.gameObject.activeInHierarchy);
            Assert.AreEqual("gate", host.GetComponent<VillageInteraction>().CurrentId);
        }

        /// <summary>막힌 도착은 원복하고, 왕복 시 하나의 플레이어와 카메라를 유지한다.</summary>
        [UnityTest, Category("AB-048")]
        public IEnumerator Crossroads_DestinationCollisionAndRepeatedTravel()
        {
            yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(Path));
            yield return null;
            var host = Object.FindFirstObjectByType<SessionHost>();
            host.GetComponent<VillageSave>().enabled = false;
            host.GetComponent<VillageDaylight>().PreviewMinute = 480;
            var travel = host.GetComponent<ForestTravel>();
            var body = host.GetComponentInChildren<PlayerMotor>().GetComponent<Rigidbody2D>();
            var session = host.Session;
            var originalPosition = body.position;
            var camera = Camera.main;
            Assert.That(camera, Is.Not.Null);
            var originalCamera = camera.transform.position;
            int start = session.AbsoluteMinute;
            var from = travel.Entrance(ForestTravel.ToCrossroads);
            var to = travel.Entrance(ForestTravel.ToVillage);
            Assert.That(from.gameObject.activeInHierarchy, Is.True);
            Assert.That(to.gameObject.activeInHierarchy, Is.False);

            var obstacle = new GameObject("Blocked destination");
            obstacle.transform.SetParent(to, false);
            obstacle.AddComponent<BoxCollider2D>();
            Assert.That(travel.MoveThrough(ForestTravel.ToCrossroads), Is.False);
            Assert.That(session.AbsoluteMinute, Is.EqualTo(start));
            Assert.That(session.CurrentRegionId, Is.EqualTo(Ashbound.Application.GameSession.StartRegionId));
            Assert.That(body.position, Is.EqualTo(originalPosition));
            Assert.That(from.gameObject.activeInHierarchy, Is.True);
            Assert.That(to.gameObject.activeInHierarchy, Is.False);
            Assert.That(camera.transform.position, Is.EqualTo(originalCamera));
            obstacle.SetActive(false);
            Object.Destroy(obstacle);

            for (int i = 0; i < 10; i++)
            {
                Assert.That(travel.MoveThrough(ForestTravel.ToCrossroads), Is.True);
                Assert.That(body.position, Is.EqualTo((Vector2)to.position));
                Assert.That(session.CurrentRegionId, Is.EqualTo(ForestTravel.Crossroads));
                var view = camera.WorldToViewportPoint(body.position);
                Assert.That(view.x, Is.InRange(0f, 1f));
                Assert.That(view.y, Is.InRange(0f, 1f));
                Assert.That(travel.MoveThrough(ForestTravel.ToVillage), Is.True);
                Assert.That(body.position, Is.EqualTo((Vector2)from.position));
            }

            Assert.That(session.AbsoluteMinute, Is.EqualTo(start + 200));
            Assert.That(host.Session, Is.SameAs(session));
            Assert.That(Camera.main, Is.SameAs(camera));
            Assert.That(camera.WorldToViewportPoint(body.position).y, Is.InRange(0f, 1f));
            Assert.That(Object.FindObjectsByType<PlayerMotor>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
        }

        /// <summary>실제 저장 단축키로 갈림길 좌표와 시간을 복원한다.</summary>
        [UnityTest, Category("AB-048")]
        public IEnumerator Crossroads_SaveAndLoadRestoresMapWithoutSecondCharge()
        {
            yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(Path));
            yield return null;
            var host = Object.FindFirstObjectByType<SessionHost>();
            var travel = host.GetComponent<ForestTravel>();
            var saves = host.GetComponent<VillageSave>();
            host.GetComponent<VillageDaylight>().PreviewMinute = 480;
            string folder = System.IO.Path.Combine(UnityEngine.Application.temporaryCachePath,
                "AshboundRegionTest-" + System.Guid.NewGuid().ToString("N"));
            saves.BindSlots(folder);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                Assert.That(travel.MoveThrough(ForestTravel.ToCrossroads), Is.True);
                int savedMinute = host.Session.AbsoluteMinute;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(saves.Settings.Save));
                yield return null;
                yield return null;
                Assert.That(System.IO.File.Exists(System.IO.Path.Combine(folder, "slot-01.json")), Is.True);
                Assert.That(travel.MoveThrough(ForestTravel.ToVillage), Is.True);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(saves.Settings.Manual));
                yield return null;
                yield return null;
                Assert.That(host.Session.CurrentRegionId, Is.EqualTo(ForestTravel.Crossroads));
                Assert.That(host.Session.LastEntranceId, Is.EqualTo(ForestTravel.ToVillage));
                Assert.That(host.Session.AbsoluteMinute, Is.EqualTo(savedMinute));
                var destination = travel.Entrance(ForestTravel.ToVillage);
                Assert.That(destination.gameObject.activeInHierarchy, Is.True);
                Assert.That((Vector2)host.GetComponentInChildren<PlayerMotor>().transform.position,
                    Is.EqualTo((Vector2)destination.position));
            }
            finally
            {
                saves.enabled = false;
                InputSystem.RemoveDevice(keyboard);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest, Category("V01")]
        public IEnumerator Inn_EntranceLodgingAndExitUseTheSameSession()
        {
            yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(Path));
            yield return null;
            var host=Object.FindFirstObjectByType<SessionHost>();
            host.GetComponent<VillageSave>().enabled=false;
            host.GetComponent<VillageDaylight>().PreviewMinute=480;
            var travel=host.GetComponent<ForestTravel>();
            var session=host.Session;
            var body=host.GetComponentInChildren<PlayerMotor>().GetComponent<Rigidbody2D>();
            Assert.That(travel.MoveThrough(Domain.RegionGraybox.InnDoor.Id),Is.True);
            Assert.That(session.CurrentRegionId,Is.EqualTo(Domain.RegionGraybox.InnId));
            Assert.That(travel.Innkeeper,Is.Not.Null);
            Assert.That(travel.Entrance(Domain.RegionGraybox.InnExit.Id).gameObject.activeInHierarchy,Is.True);
            Assert.That(travel.Entrance(ForestTravel.ToCrossroads).gameObject.activeInHierarchy,Is.False);
            Assert.That(session.Combat.Restore(40,50,0,0),Is.True);
            Assert.That(session.LodgeAtInn(),Is.True);
            travel.WakeAtInn();
            Assert.That(Vector2.Distance(body.position,host.transform.TransformPoint(new Vector2(-5.15f,1.85f))),Is.LessThan(.05f));
            Assert.That(travel.MoveThrough(Domain.RegionGraybox.InnExit.Id),Is.True);
            Assert.That(host.Session,Is.SameAs(session));
            Assert.That(session.CurrentRegionId,Is.EqualTo(Application.GameSession.StartRegionId));
            Assert.That(travel.Innkeeper,Is.Null);
        }

        /// <summary>기존 마을에서 새 육로 두 방향을 모두 돌아도 같은 세션이 유지된다.</summary>
        [UnityTest, Category("AB-049")]
        public IEnumerator Graybox_LandCircuitKeepsSessionAndClosesReservedAqueduct()
        {
            yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(Path));
            yield return null;
            var host = Object.FindFirstObjectByType<SessionHost>();
            host.GetComponent<VillageSave>().enabled = false;
            host.GetComponent<VillageDaylight>().PreviewMinute = 480;
            var travel = host.GetComponent<ForestTravel>();
            var session = host.Session;
            int start = session.AbsoluteMinute;
            var route = new[] { "dock_crossroads_a", "crossroads_ford_a", "ford_market_a", "inn_market_b",
                "mountain_inn_b", "crossroads_mountain_b", "dock_crossroads_b" };
            var expected = new[] { "crossroads", "river_ford", "lower_market", "pass_inn",
                "mountain_path", "crossroads", "dock_village" };
            for (int i = 0; i < route.Length; i++)
            {
                Assert.That(travel.MoveThrough(route[i]), Is.True, route[i]);
                Assert.That(session.CurrentRegionId, Is.EqualTo(expected[i]));
            }
            Assert.That(session.AbsoluteMinute, Is.EqualTo(start + 120));
            Assert.That(host.Session, Is.SameAs(session));
            Assert.That(travel.Entrance("ford_aqueduct_a"), Is.Null);
            Assert.That(travel.Entrance("aqueduct_shortcut_b"), Is.Null);
        }

        /// <summary>실제 E 입력으로 출입구를 사용하며 같은 홀드로 다시 이동하지 않는다.</summary>
        [UnityTest, Category("AB-051")]
        public IEnumerator RegionEntrance_KeyboardHoldMovesOnceUntilReleased()
        {
            yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(Path));
            yield return null;
            var host = Object.FindFirstObjectByType<SessionHost>();
            host.GetComponent<VillageSave>().enabled = false;
            host.GetComponent<VillageDaylight>().PreviewMinute = 480;
            var travel = host.GetComponent<ForestTravel>();
            var interaction = host.GetComponent<VillageInteraction>();
            var body = host.GetComponentInChildren<PlayerMotor>().GetComponent<Rigidbody2D>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var session = host.Session;
            int start = session.AbsoluteMinute;
            try
            {
                body.position = travel.Entrance(ForestTravel.ToCrossroads).position;
                Physics2D.SyncTransforms();
                yield return null;
                Assert.That(interaction.CurrentId, Is.EqualTo(ForestTravel.ToCrossroads));
                float hold = InputSystem.settings.defaultHoldTime + .25f;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return new WaitForSecondsRealtime(hold);
                Assert.That(session.CurrentRegionId, Is.EqualTo(ForestTravel.Crossroads));
                yield return new WaitForSecondsRealtime(hold);
                Assert.That(session.AbsoluteMinute, Is.EqualTo(start + 10));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                Assert.That(interaction.CurrentId, Is.EqualTo(ForestTravel.ToVillage));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return new WaitForSecondsRealtime(hold);
                Assert.That(session.CurrentRegionId, Is.EqualTo(Ashbound.Application.GameSession.StartRegionId));
                Assert.That(session.AbsoluteMinute, Is.EqualTo(start + 20));
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }

        /// <summary>한 화면 밖 민가를 발견할 수 있고, 지역을 떠날 때 주민과 넓은 경계는 남는다.</summary>
        [UnityTest, Category("AB-006")]
        public IEnumerator WiderVillage_FollowsPlayerHidesTownInForestAndKeepsNpcSchedules()
        {
            yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(Path));
            yield return null;
            var host = Object.FindFirstObjectByType<SessionHost>();
            host.GetComponent<VillageSave>().enabled = false;
            var travel = host.GetComponent<ForestTravel>();
            var yard = host.GetComponent<MovementYard>();
            var body = host.GetComponentInChildren<PlayerMotor>().GetComponent<Rigidbody2D>();
            var camera = Camera.main;
            var session = host.Session;
            camera.aspect = 16f / 9f;
            yield return null;
            float size = camera.orthographicSize;
            var west = host.transform.TransformPoint(new Vector3(-20, -6.5f));
            Assert.That(camera.WorldToViewportPoint(west).x, Is.LessThan(0));
            Assert.That(travel.Villagers.Markers.Count, Is.EqualTo(6));
            Assert.That(travel.Villagers.Markers[0].Transform.gameObject.activeInHierarchy, Is.True);

            body.position = west;
            Physics2D.SyncTransforms();
            yard.SnapCamera();
            Assert.That(camera.orthographicSize, Is.EqualTo(size));
            Assert.That(camera.WorldToViewportPoint(body.position).x, Is.InRange(0f, 1f));
            Assert.That(host.transform.Find("West").gameObject.activeSelf, Is.False);
            Assert.That(host.transform.Find("Town West").gameObject.activeSelf, Is.True);

            var resident = travel.Villagers.Markers[0];
            Assert.That(travel.Villagers.TryDescribe(resident.Id, out string earlier), Is.True);
            Assert.That(travel.MoveTo(true), Is.True);
            Assert.That(camera.transform.position.x, Is.EqualTo(host.transform.position.x).Within(.01f));
            Assert.That(resident.Transform.gameObject.activeInHierarchy, Is.False);
            Assert.That(host.transform.Find("Town West").gameObject.activeSelf, Is.False);
            Assert.That(host.transform.Find("West").gameObject.activeSelf, Is.True);
            session.Clock.Advance(10 * 60);
            Assert.That(travel.MoveTo(false), Is.True);
            Assert.That(resident.Transform.gameObject.activeInHierarchy, Is.True);
            Assert.That(travel.Villagers.TryDescribe(resident.Id, out string later), Is.True);
            Assert.That(later, Is.Not.EqualTo(earlier));
            Assert.That(host.Session, Is.SameAs(session));
        }

        /// <summary>걷는 주민과 떨어져 있어도 접근한 곳에서 E로 생활 이야기를 들을 수 있다.</summary>
        [UnityTest, Category("AB-014")]
        public IEnumerator WiderVillage_AmbientResidentIsAnActualInteractionTarget()
        {
            yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(Path));
            yield return null;
            var host = Object.FindFirstObjectByType<SessionHost>();
            host.GetComponent<VillageSave>().enabled = false;
            var traveler = host.GetComponent<ForestTravel>();
            var interaction = host.GetComponent<VillageInteraction>();
            var resident = traveler.Villagers.Markers[0];
            var body = host.GetComponentInChildren<PlayerMotor>().GetComponent<Rigidbody2D>();
            body.position = resident.Transform.position;
            Physics2D.SyncTransforms();
            yield return null;
            Assert.That(interaction.CurrentId, Is.EqualTo(resident.Id));
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                Assert.That(traveler.Villagers.TryDescribe(resident.Id, out var line), Is.True);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return new WaitForSecondsRealtime(InputSystem.settings.defaultHoldTime + .25f);
                Assert.That(interaction.LastNote, Is.EqualTo(line));
                Assert.That(host.GetComponent<VillageDialogue>().Locked, Is.False);
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }

        /// <summary>기존 주민의 근무지 보행과 F01 성문 폐쇄가 실제 씬에 연결되는지 확인한다.</summary>
        [UnityTest, Category("AB-014")]
        public IEnumerator FoundingResidentsWalkAndGateClosesAtTheNorthBoundary()
        {
            yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(Path));
            yield return null;
            var host = Object.FindFirstObjectByType<SessionHost>();
            host.GetComponent<VillageSave>().enabled = false;
            host.GetComponent<VillageDaylight>().PreviewMinute = 480;
            var signs = host.GetComponent<VillageSigns>();
            var gate = signs.Post(3).Find("성문 외관");
            var door = gate.GetComponent<BoxCollider2D>();
            Assert.That(host.transform.InverseTransformPoint(gate.position).y,
                Is.EqualTo(Ashbound.Domain.VillageDistricts.NorthWallY).Within(.01f));
            Assert.That(door.enabled, Is.False);
            Assert.That(signs.Post(2).localPosition.x, Is.GreaterThan(15));
            var actors = Object.FindObjectsByType<ResidentView>(FindObjectsSortMode.None);
            Assert.That(actors.Length, Is.EqualTo(3));
            var before = new Vector3[3];
            for (int i = 0; i < actors.Length; i++) before[i] = actors[i].transform.localPosition;
            int minute = host.Session.AbsoluteMinute;
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(host.Session.AbsoluteMinute, Is.EqualTo(minute));
            for (int i = 0; i < actors.Length; i++)
                Assert.That(Vector3.Distance(before[i], actors[i].transform.localPosition), Is.GreaterThan(.05f), actors[i].name);
            Assert.That(host.Session.World.Choose("warehouse", Ashbound.Domain.GrainRoute.Share), Is.True);
            host.Session.World.Sleep();
            yield return null;
            Assert.That(door.enabled, Is.True);
            Assert.That(host.GetComponent<ForestTravel>().MoveTo(true), Is.False);
        }

        /// <summary>세계 분을 바꾸지 않은 채 여러 프레임을 렌더해 새 주민의 실제 좌표가 이동하는지 확인한다.</summary>
        [UnityTest, Category("AB-014")]
        public IEnumerator TownCourierWalksInRealTimeWithoutANewClockSample()
        {
            yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(Path));
            yield return null;
            var host = Object.FindFirstObjectByType<SessionHost>();
            host.GetComponent<VillageSave>().enabled = false;
            host.GetComponent<VillageDaylight>().PreviewMinute = 480;
            var residents = host.GetComponent<ForestTravel>().Villagers;
            TownVillagerMarker courier = null;
            foreach (var resident in residents.Markers)
                if (resident.Id == "npc.yeoul") courier = resident;
            Assert.That(courier, Is.Not.Null);
            Vector2 start = courier.Transform.localPosition;
            int minute = host.Session.AbsoluteMinute;
            yield return new WaitForSecondsRealtime(1.3f);
            Vector2 after = courier.Transform.localPosition;
            Assert.That(host.Session.AbsoluteMinute, Is.EqualTo(minute));
            Assert.That(Vector2.Distance(start, after), Is.GreaterThan(.1f));
            Assert.That(Vector2.Distance(start, after), Is.LessThan(2.4f));
        }

        /// <summary>두 번째 질문의 분기가 첫 질문의 대사를 바꾸지 않는지 확인한다.</summary>
        [UnityTest, Category("AB-015")]
        public IEnumerator ScriptCopy_IndependentSecondAnswer()
        {
            var script = ScriptableObject.CreateInstance<DialogueSettings>();
            var copy = Object.Instantiate(script);
            try
            {
                var original = script.Source("ranger");
                var edited = copy.Source("ranger");
                edited.secondReplies = new[] { new Ashbound.Domain.ReplyNode {
                    id = "bread", text = "빵을 나눈다", condition = Ashbound.Domain.ReplyCondition.HasBread
                }};
                var w = new Ashbound.Application.GameSession().World;
                Assert.AreEqual(edited.secondReply, edited.Pages(w,"ranger",1,"")[0]);
                Assert.IsTrue(w.BuyBread());
                Assert.AreEqual("빵을 나눈다", edited.Pages(w,"ranger",1,"")[0]);
                Assert.AreEqual(original.secondReply, original.Pages(w,"ranger",1,"")[0]);
                Assert.AreEqual(original.firstReply, edited.Pages(w,"ranger",0,"")[0]);
            }
            finally { Object.Destroy(copy); Object.Destroy(script); }
            yield return null;
        }

        [UnityTest, Category("AB-014")]
        public IEnumerator EveningGuardWalksToLodgingBeforeBecomingUnavailable()
        {
            yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(Path));
            yield return null;
            var host = Object.FindFirstObjectByType<SessionHost>();
            host.GetComponent<VillageSave>().enabled = false;
            host.GetComponent<VillageDaylight>().PreviewMinute = 20 * 60;
            var life = host.GetComponent<VillageLife>();
            var world = host.Session.World;
            int evening = world.Rules.HomeHour * 60;
            world.Clock.Advance(evening - host.Session.AbsoluteMinute - 1);
            yield return null;
            var guard = life.Actor("npc.guard");
            Assert.That(guard, Is.Not.Null);
            Vector2 before = guard.localPosition;

            world.Clock.Advance(1);
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(life.Actor("npc.guard"), Is.SameAs(guard), "귀가 중에는 아직 말을 걸 수 있다.");
            Assert.That(Vector2.Distance(before, guard.localPosition), Is.GreaterThan(.05f));

            float deadline = Time.unscaledTime + 12;
            while (life.Actor("npc.guard") && Time.unscaledTime < deadline) yield return null;
            Assert.That(life.Actor("npc.guard"), Is.Null, "숙소에 도착한 뒤에만 잠든다.");
            Assert.That(Vector2.Distance(guard.localPosition, new Vector2(-12.1f, -12.3f)), Is.LessThan(.11f));
        }

        /// <summary>씬 재진입과 방관 후 다음 날의 예외 일정을 실제 표지 위치와 대조한다.</summary>
        [UnityTest, Category("AB-014")]
        public IEnumerator Residents_ReturnOnceAndBakerLeavesForDock()
        {
            for (int visit = 0; visit < 2; visit++)
            {
                yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(Path));
                yield return null;
                var host = Object.FindFirstObjectByType<SessionHost>();
                host.GetComponent<VillageSave>().enabled = false;
                var signs = host.GetComponent<VillageSigns>();
                var actors = Object.FindObjectsByType<ResidentView>(FindObjectsSortMode.None);
                Assert.AreEqual(3, actors.Length);
                int CountNear(int post)
                {
                    int count = 0;
                    foreach (var actor in actors)
                        if (Vector3.Distance(actor.transform.localPosition, signs.Post(post).localPosition) < 1.3f)
                            count++;
                    return count;
                }
                Assert.AreEqual(1, CountNear(0));
                Assert.AreEqual(1, CountNear(2));
                Assert.AreEqual(1, CountNear(3));
                host.Session.World.Sleep();
                yield return null;
                yield return null;
                Assert.AreEqual(1, CountNear(2));
                Assert.That(host.GetComponent<VillageLife>().Actor("npc.guard"), Is.Null);
                Assert.That(host.GetComponent<VillageLife>().Actor("npc.boatman"), Is.Null);
                Assert.That(CountNear(4), Is.Zero, "각자 자기 집에서 자고 플레이어 집에는 모이지 않는다.");
                host.Session.Clock.Advance(120);
                yield return null;
                yield return null;
                Assert.AreEqual(2, CountNear(2));
                Assert.AreEqual(1, CountNear(3));
            }
        }

        /// <summary>가상 키보드로 별도 폴더에 저장하고 새 세션과 마을 표시까지 확인한다.</summary>
        [UnityTest, Category("AB-023")]
        public IEnumerator Share_SaveAndReload_RestoresMarketAndGate()
        {
            yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(Path));
            yield return null;
            var host = Object.FindFirstObjectByType<SessionHost>();
            var saves = host.GetComponent<VillageSave>();
            var folder = System.IO.Path.Combine(UnityEngine.Application.temporaryCachePath,
                "AshboundTest-" + System.Guid.NewGuid().ToString("N"));
            saves.BindSlots(folder);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                var original = host.Session;
                Assert.IsTrue(original.World.Choose("warehouse", Ashbound.Domain.GrainRoute.Share));
                original.World.Sleep();
                Assert.IsTrue(original.World.BuyBread());
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(saves.Settings.Save));
                yield return null;
                yield return null;
                Assert.IsTrue(System.IO.File.Exists(System.IO.Path.Combine(folder, "slot-01.json")));
                Assert.IsTrue(original.World.BuyBread());
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(saves.Settings.Manual));
                yield return null;
                yield return null;
                Assert.AreNotSame(original, host.Session);
                Assert.AreEqual(8, host.Session.World.Coins);
                Assert.AreEqual(1, host.Session.World.Bread);
                Assert.IsTrue(host.transform.Find("통행 금지").GetComponent<SpriteRenderer>().enabled);
                int loaves = 0;
                foreach (var view in host.GetComponentsInChildren<SpriteRenderer>())
                    if (view.name == "빵" && view.enabled) loaves++;
                Assert.AreEqual(3, loaves);
            }
            finally
            {
                saves.enabled = false;
                InputSystem.RemoveDevice(keyboard);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        /// <summary>시간 미리보기는 회차 시각을 고정하고 야간 직사 그림자를 숨긴다.</summary>
        [UnityTest, Category("AB-010")]
        public IEnumerator Daylight_Preview_StopsClockAndHidesNightShadows()
        {
            yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(Path), LoadSceneMode.Single);
            yield return null;
            var cycle = Object.FindFirstObjectByType<VillageDaylight>();
            Assert.That(cycle, Is.Not.Null);
            var clock = cycle.GetComponent<SessionHost>().Session.Clock;
            double before = clock.MinuteOfDay;
            cycle.PreviewMinute = 0;
            yield return null;
            yield return null;
            Assert.That(clock.MinuteOfDay, Is.EqualTo(before));
            var player = cycle.transform.Find("Player");
            var shadow = player.Find("Sun shadow").GetComponent<MeshRenderer>();
            Assert.That(shadow.enabled, Is.False);
            Assert.That(cycle.GetComponentsInChildren<MeshFilter>().Length, Is.GreaterThanOrEqualTo(11));
            cycle.PreviewMinute = 720;
            yield return null;
            yield return null;
            Assert.That(clock.MinuteOfDay, Is.EqualTo(before));
            Assert.That(shadow.sharedMaterial.shader.isSupported, Is.True);
            Assert.That(shadow.enabled, Is.EqualTo(shadow.sharedMaterial.GetFloat("_Opacity") > 0));
            cycle.PreviewMinute = -1;
        }

        /// <summary>실제 선분을 막았다가 열고 가상 키보드로 한 번만 조사되는지 확인한다.</summary>
        [UnityTest, Category("AB-007")]
        public IEnumerator Village_Interact_BlocksWallThenAcceptsOneHold()
        {
            yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(Path), LoadSceneMode.Single);
            yield return null;
            var interaction = Object.FindFirstObjectByType<VillageInteraction>();
            var sign = interaction.GetComponent<VillageSigns>().Post(0);
            var body = interaction.GetComponentInChildren<PlayerMotor>().GetComponent<Rigidbody2D>();
            float unit = interaction.transform.lossyScale.x;
            // 테스트에서 실제 자동 저장 슬롯에 기록하지 않는다.
            Object.FindFirstObjectByType<VillageSave>().enabled = false;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var obstacle = new GameObject("AB-007 선분 차단");
            int count = 0;
            string received = null;
            void Record(string id) { count++; received = id; }
            interaction.Inspected += Record;
            try
            {
                // 기본 시장 앞의 빈 공간에 발을 놓고 발 반경 바깥쪽에 얇은 벽을 만든다.
                body.position = (Vector2)sign.position + Vector2.down * (.48f * unit);
                obstacle.transform.position = sign.position + Vector3.down * (.10f * unit);
                obstacle.AddComponent<BoxCollider2D>().size = new Vector2(.4f, .04f) * unit;
                Physics2D.SyncTransforms();
                yield return null;
                Assert.That(interaction.CurrentId, Is.Not.EqualTo("market"));
                obstacle.SetActive(false);
                yield return null;
                Assert.That(interaction.CurrentId, Is.EqualTo("market"));

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return new WaitForSecondsRealtime(InputSystem.settings.defaultHoldTime + .25f);
                yield return null;
                Assert.That(received, Is.EqualTo("market"));
                Assert.That(count, Is.EqualTo(1));
                Assert.That(interaction.GetComponent<VillageDialogue>().Locked, Is.False,
                    "시장 표지는 조사만 되며 제빵사의 대화를 열지 않는다.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }
            finally
            {
                interaction.Inspected -= Record;
                InputSystem.RemoveDevice(keyboard);
                Object.Destroy(obstacle);
            }
        }

        /// <summary>기본 설정에서 E 조사부터 질문 선택과 입력 반환까지 실제 UI 맵을 거친다.</summary>
        [UnityTest, Category("AB-008")]
        public IEnumerator Village_Dialogue_FreezesUntilButtonsReleased()
        {
            yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(Path), LoadSceneMode.Single);
            yield return null;
            var dialogue = Object.FindFirstObjectByType<VillageDialogue>();
            var baker = dialogue.GetComponent<VillageLife>().Actor("npc.baker");
            Assert.That(baker, Is.Not.Null);
            var motor = dialogue.GetComponentInChildren<PlayerMotor>();
            var body = motor.GetComponent<Rigidbody2D>();
            var clock = dialogue.GetComponent<SessionHost>().Session.Clock;
            var player = InputSystem.actions.FindActionMap("Player", true);
            var attack = player.FindAction("Attack", true);
            bool attackBefore = attack.enabled;
            int attacks = 0;
            void CountAttack(InputAction.CallbackContext context) => attacks++;
            // 테스트에서 실제 자동 저장 슬롯에 기록하지 않는다.
            Object.FindFirstObjectByType<VillageSave>().enabled = false;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                attack.Enable();
                attack.performed += CountAttack;
                body.position = (Vector2)baker.position + Vector2.down * .16f;
                Physics2D.SyncTransforms();
                yield return null;
                Assert.That(dialogue.GetComponent<VillageInteraction>().CurrentId, Is.EqualTo("npc.baker"));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return new WaitForSecondsRealtime(InputSystem.settings.defaultHoldTime + .25f);
                yield return null;
                Assert.That(dialogue.Stage, Is.EqualTo(Domain.DialogueFlow.Stage.Questions));
                Assert.That(dialogue.CurrentSpeaker, Is.EqualTo("npc.baker"));
                Assert.That(player.enabled, Is.False);
                Assert.That(motor.enabled, Is.False);
                double time = clock.MinuteOfDay;
                Vector2 feet = body.position;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
                yield return null;
                yield return null;
                Assert.That(dialogue.Stage, Is.EqualTo(Domain.DialogueFlow.Stage.Answer));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
                yield return new WaitForFixedUpdate();
                yield return null;
                Assert.That(body.position, Is.EqualTo(feet));
                Assert.That(clock.MinuteOfDay, Is.EqualTo(time));

                // Esc 두 번으로 목록과 종료를 거친다. E를 누른 동안은 재개방을 막아야 한다.
                for (int i = 0; i < 2; i++)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E, Key.Escape));
                    yield return null;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                    yield return null;
                }
                Assert.That(dialogue.Stage, Is.EqualTo(Domain.DialogueFlow.Stage.Releasing));
                Assert.That(player.enabled, Is.False);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                yield return null;
                yield return null;
                Assert.That(dialogue.Locked, Is.False);
                Assert.That(player.FindAction("Interact", true).enabled, Is.True);
                Assert.That(motor.enabled, Is.True);
                Assert.That(attack.enabled, Is.True);
                Assert.That(attacks, Is.Zero);
            }
            finally
            {
                dialogue.enabled = false;
                attack.performed -= CountAttack;
                if (!attackBefore) attack.Disable();
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest, Category("AB-064")]
        public IEnumerator Opening_SkipReleasesInputWithoutAcceptingQuest()
        {
            VillageOpening.SuppressForTests = false;
            yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(Path));
            yield return null;
            var host = Object.FindFirstObjectByType<SessionHost>();
            var opening = host.GetComponent<VillageOpening>();
            var dialogue = host.GetComponent<VillageDialogue>();
            var motor = host.GetComponentInChildren<PlayerMotor>();
            Assert.That(opening, Is.Not.Null);
            Assert.That(opening.Active && dialogue.OpeningActive, Is.True);
            Assert.That(motor.enabled, Is.False);
            Assert.That(host.Session.AbsoluteMinute, Is.EqualTo(Domain.WorldTime.StartMinute));
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));
                yield return null;
                yield return null;
                Assert.That(dialogue.Locked, Is.True);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                yield return null;
                yield return null;
                Assert.That(opening.Active || dialogue.Locked, Is.False);
                Assert.That(motor.enabled, Is.True);
                Assert.That(host.Session.World.GrainQuest, Is.EqualTo(Domain.GrainQuestIntent.Unknown));
                Assert.That(host.Session.World.Route, Is.EqualTo(Domain.GrainRoute.Open));
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }

        [UnityTest, Category("AB-064")]
        public IEnumerator Opening_ApproachesRealBakerBeforeQuestOffer()
        {
            VillageOpening.SuppressForTests = false;
            yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(Path));
            yield return null;
            var host = Object.FindFirstObjectByType<SessionHost>();
            var opening = host.GetComponent<VillageOpening>();
            var dialogue = host.GetComponent<VillageDialogue>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                for (int i=0; i<5; i++)
                {
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter));
                    yield return null;
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null;
                }
                float deadline = Time.realtimeSinceStartup + 14f;
                while(opening.Active && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(opening.Active, Is.False);
                Assert.That(dialogue.Stage, Is.EqualTo(Domain.DialogueFlow.Stage.Questions));
                Assert.That(host.GetComponent<VillageInteraction>().CanSpeakTo("npc.baker"), Is.True);
                Assert.That(host.Session.World.GrainQuest, Is.EqualTo(Domain.GrainQuestIntent.Offered));
                Assert.That(host.Session.World.Route, Is.EqualTo(Domain.GrainRoute.Open));
                Assert.That(host.Session.AbsoluteMinute, Is.EqualTo(Domain.WorldTime.StartMinute));
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }

        /// <summary>다음 테스트가 마을 오브젝트를 발견하지 않도록 임시 빈 씬으로 교체한다.</summary>
        [UnityTearDown]
        public IEnumerator UnloadVillage()
        {
            VillageOpening.SuppressForTests = false;
            var village = SceneManager.GetSceneByPath(Path);
            if (village.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("AB003_Cleanup_" + village.handle));
                yield return SceneManager.UnloadSceneAsync(village);
            }
        }
    }
}
