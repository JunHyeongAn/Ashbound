using Ashbound.Unity;
using UnityEditor;
using UnityEngine;

namespace Ashbound.Editor
{
    /// <summary>빌드에 연결된 설정 에셋을 직접 편집한다. 변경 취소는 Unity Undo를 사용한다.</summary>
    internal sealed class AshboundSettingsWindow : EditorWindow
    {
        private const string Folder = "Assets/_Game/Settings/";
        private Vector2 _scroll;

        [MenuItem("Ashbound/게임 설정")]
        private static void ShowSettings() => GetWindow<AshboundSettingsWindow>("게임 설정");

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.HelpBox("카메라와 속도는 Play 중에도 즉시 변경됩니다. 건물은 다음 Play부터 반영됩니다. Ctrl+Z로 취소할 수 있습니다.", MessageType.Info);
            DrawSettings<WorldScaleSettings>("마을 전체 · 다음 Play부터 적용", "_scalePercent", "에셋 크기 (%)", 75);
            DrawSettings<CameraSettings>("카메라 · 높을수록 멀리", "_viewPercent", "시야 (%)", 121);
            DrawSettings<MovementSettings>("여행자 · 다음 Play부터 적용", "_playerPercent", "캐릭터 크기 (%)", 70);
            DrawSettings<MovementSettings>("플레이어", "_speed", "이동 속도 (칸/초)", 4);
            DrawSaves();
            DrawWorld();
            DrawResidents();
            DrawInteraction();
            DrawDialogue();
            DrawDaylight();
            DrawVillage();
            EditorGUILayout.EndScrollView();
        }

        private bool _saveOpen;

        private void DrawSaves()
        {
            _saveOpen = EditorGUILayout.Foldout(_saveOpen, "저장 · 기능 키", true);
            if (!_saveOpen) return;
            var settings = AssetDatabase.LoadAssetAtPath<SaveSettings>(Folder + "SaveSettings.asset");
            if (!settings)
            {
                EditorGUILayout.HelpBox("SaveSettings.asset을 확인하세요.", MessageType.Error);
                return;
            }
            using (var data = new SerializedObject(settings))
            {
                void Field(string field, string text) =>
                    EditorGUILayout.PropertyField(data.FindProperty(field), new GUIContent(text));
                Field("_auto", "대화 종료 시 자동 저장");
                Field("_hud", "저장 안내와 소지품");
                Field("_save", "수동 저장 F키 번호");
                Field("_manual", "수동 불러오기 F키");
                Field("_latest", "자동 불러오기 F키");
                data.ApplyModifiedProperties();
            }
            if (GUILayout.Button("저장 설정 기본값 복원"))
            {
                var initial = CreateInstance<SaveSettings>();
                Undo.RecordObject(settings, "저장 설정 복원");
                EditorUtility.CopySerializedManagedFieldsOnly(initial, settings);
                EditorUtility.SetDirty(settings);
                DestroyImmediate(initial);
            }
            if (!settings.Valid) EditorGUILayout.HelpBox("키 번호가 중복됩니다.", MessageType.Warning);
            else if (GUILayout.Button("저장 설정 적용")) AssetDatabase.SaveAssetIfDirty(settings);
            EditorGUILayout.SelectableLabel(UnityEngine.Application.persistentDataPath + "/Ashbound");
        }

        private bool _worldOpen;

        private void DrawWorld()
        {
            _worldOpen = EditorGUILayout.Foldout(_worldOpen, "세계 · 배급 · 주민 일정", true);
            if (!_worldOpen) return;
            var settings = AssetDatabase.LoadAssetAtPath<WorldSettings>(Folder + "WorldSettings.asset");
            if (!settings)
            {
                EditorGUILayout.HelpBox("WorldSettings.asset을 확인하세요.", MessageType.Error);
                return;
            }
            EditorGUILayout.HelpBox("새 회차부터 적용됩니다. 수면 시간과 조명 일출은 별도입니다.", MessageType.Info);
            using (var data = new SerializedObject(settings))
            {
                void Number(string field, string label) =>
                    EditorGUILayout.PropertyField(data.FindProperty(field), new GUIContent(label));
                Number("_coins", "소지금 (닢)");
                Number("_stock", "첫날 빵 수량");
                Number("_price", "첫날 단가");
                Number("_shareStock", "공개 배급 수량");
                Number("_sharePrice", "공개 배급 단가");
                Number("_shipStock", "공식 운송 수량");
                Number("_shipPrice", "공식 운송 단가");
                Number("_deadline", "선택 마감 (시)");
                Number("_dawn", "기상 및 결과 적용 (시)");
                Number("_work", "주민 출근 (시)");
                Number("_inn", "여관 방문 (시)");
                Number("_home", "귀가 (시)");
                Number("_walkSpeed", "주민 보행 속도");
                Number("_residentScale", "주민 크기");
                Number("_trust", "신뢰 증가량");
                data.ApplyModifiedProperties();
            }
            if (GUILayout.Button("세계 기본값 복원"))
            {
                var defaults = CreateInstance<WorldSettings>();
                Undo.RecordObject(settings, "세계 설정 복원");
                EditorUtility.CopySerializedManagedFieldsOnly(defaults, settings);
                EditorUtility.SetDirty(settings);
                DestroyImmediate(defaults);
            }
            try
            {
                settings.Snapshot();
                if (GUILayout.Button("세계 설정 저장")) AssetDatabase.SaveAssetIfDirty(settings);
            }
            catch (System.ArgumentException error) { EditorGUILayout.HelpBox(error.Message, MessageType.Error); }
            if (!EditorApplication.isPlaying) return;
            var host = Object.FindFirstObjectByType<SessionHost>();
            if (!host || host.Session == null) return;
            var w = host.Session.World;
            EditorGUILayout.HelpBox($"현재 {w.Route} · 익일 적용 {w.Applied} · 빵 {w.Stock}개 / {w.Price}닢\n" +
                $"제빵사 {w.Location(w.Baker)} 신뢰 {w.Baker.Trust} · 경비 {w.Location(w.Guard)}\n" +
                $"뱃사공 {w.Location(w.Boatman)} 신뢰 {w.Boatman.Trust}", MessageType.Info);
        }

        private bool _residentOpen;
        private int _resident;
        private static readonly string[] ResidentNames = { "제빵사", "경비", "뱃사공" };
        private static readonly string[] ResidentFiles = { "Baker", "Guard", "Boatman" };

        // 실행 중 인스턴스에만 저장하고 잃어버리는 일이 없도록 원본 프리팹을 편집한다.
        private void DrawResidents()
        {
            _residentOpen = EditorGUILayout.Foldout(_residentOpen, "주민별 외형과 경유지", true);
            if (!_residentOpen) return;
            _resident = EditorGUILayout.Popup("주민", _resident, ResidentNames);
            string path = "Assets/_Game/Prefabs/" + ResidentFiles[_resident] + ".prefab";
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!root || !root.TryGetComponent<ResidentView>(out var actor))
            {
                EditorGUILayout.HelpBox(path + " 연결을 확인하세요.", MessageType.Error);
                return;
            }
            EditorGUILayout.HelpBox("세계 설정에 개인 배율을 곱합니다. 위치는 기준점에서 오른쪽과 위쪽이 양수입니다. 다음 마을 진입부터 반영됩니다.", MessageType.Info);
            using (var data = new SerializedObject(actor))
            {
                void Field(string key, string label) =>
                    EditorGUILayout.PropertyField(data.FindProperty(key), new GUIContent(label));
                Field("_column", "주민 시트 열");
                Field("_size", "크기 배율");
                Field("_speed", "속도 배율");
                Field("_work", "근무지 입구 기준");
                Field("_inn", "공터 중심 기준");
                Field("_home", "집 입구 기준");
                data.ApplyModifiedProperties();
            }
            if (GUILayout.Button("선택 주민 저장"))
            {
                PrefabUtility.SavePrefabAsset(root, out bool success);
                if (!success) Debug.LogError("[AB-014] 저장 실패 · " + path);
            }
        }

        private bool _dialogueOpen;
        private int _place;
        private static readonly string[] PlaceIds = { "market", "warehouse", "dock", "gate", "home" };

        private void DrawDialogue()
        {
            _dialogueOpen = EditorGUILayout.Foldout(_dialogueOpen, "대화 · 질문과 답변", true);
            if (!_dialogueOpen) return;
            var asset = AssetDatabase.LoadAssetAtPath<DialogueSettings>(Folder + "DialogueSettings.asset");
            if (!asset)
            {
                EditorGUILayout.HelpBox("DialogueSettings.asset을 확인하세요.", MessageType.Error);
                return;
            }
            using (var data = new SerializedObject(asset))
            {
                EditorGUILayout.PropertyField(data.FindProperty("_enabled"), new GUIContent("대화창 사용"));
                EditorGUILayout.PropertyField(data.FindProperty("_fontSize"), new GUIContent("글자 크기"));
                _place = EditorGUILayout.Popup("장소", _place, Names);
                var entry = data.FindProperty(PlaceIds[_place]);
                EditorGUILayout.HelpBox("첫 문장은 입구 조사 설정에서 편집합니다. 짧은 문장으로 작성하세요.", MessageType.Info);
                void Field(string key, string label, int limit)
                {
                    var value = entry.FindPropertyRelative(key);
                    EditorGUILayout.LabelField(label);
                    value.stringValue = EditorGUILayout.TextArea(value.stringValue, GUILayout.MinHeight(limit > 40 ? 52 : 24));
                    if (string.IsNullOrWhiteSpace(value.stringValue))
                        EditorGUILayout.HelpBox("빈 항목이 있으면 이 장소는 간단 조사만 표시합니다.", MessageType.Warning);
                    else if (value.stringValue.Length > limit)
                        EditorGUILayout.HelpBox($"작은 화면에서는 {limit}자 이내를 권장합니다.", MessageType.Warning);
                }
                Field("title", "제목", 22);
                Field("first", "질문 1", 24);
                Field("firstReply", "답변 1", 90);
                Field("second", "질문 2", 24);
                Field("secondReply", "답변 2", 90);
                EditorGUILayout.PropertyField(entry.FindPropertyRelative("replies"),
                    new GUIContent("질문 1 · 조건별 답변"), true);
                EditorGUILayout.HelpBox("첫 항목에서 시작합니다. 조건이 맞으면 Text를 보여 준 뒤 Next로, 아니면 Otherwise로 갑니다. 빈 연결은 종료입니다.", MessageType.Info);
                var labels = data.FindProperty("_actions");
                EditorGUILayout.LabelField("사건 행동 · 빈칸이면 기본 문구", EditorStyles.boldLabel);
                for (int i = 0; i < labels.arraySize; i++)
                    EditorGUILayout.PropertyField(labels.GetArrayElementAtIndex(i),
                        new GUIContent(Domain.VillageStory.Caption((Domain.VillageCommand)(i + 1))));
                data.ApplyModifiedProperties();
            }
            if (GUILayout.Button("선택 장소 대화 복원"))
            {
                var initial = CreateInstance<DialogueSettings>();
                using (var defaults = new SerializedObject(initial))
                using (var target = new SerializedObject(asset))
                {
                    target.CopyFromSerializedProperty(defaults.FindProperty(PlaceIds[_place]));
                    target.ApplyModifiedProperties();
                }
                DestroyImmediate(initial);
            }
            bool valid = true;
            foreach (string place in PlaceIds)
            {
                // 대화창을 꺼도 원본을 검증할 수 있게 직렬화된 장소 데이터를 읽는다.
                var source = asset.Source(place);
                try { _ = new Domain.DialogueGraph(source.replies); }
                catch (System.ArgumentException error)
                {
                    valid = false;
                    EditorGUILayout.HelpBox(place + " · " + error.Message, MessageType.Error);
                }
            }
            using (new EditorGUI.DisabledScope(!valid))
                if (GUILayout.Button("대화 저장")) AssetDatabase.SaveAssetIfDirty(asset);
        }

        private bool _interactionOpen;

        private void DrawInteraction()
        {
            _interactionOpen = EditorGUILayout.Foldout(_interactionOpen, "상호작용 · 입구 조사", true);
            if (!_interactionOpen) return;
            var asset = AssetDatabase.LoadAssetAtPath<InteractionSettings>(Folder + "InteractionSettings.asset");
            if (!asset)
            {
                EditorGUILayout.HelpBox("InteractionSettings.asset을 확인하세요.", MessageType.Error);
                return;
            }
            using (var data = new SerializedObject(asset))
            {
                EditorGUILayout.PropertyField(data.FindProperty("_range"), new GUIContent("거리 (칸)"));
                EditorGUILayout.PropertyField(data.FindProperty("_seconds"), new GUIContent("표시 시간 (초)"));
                EditorGUILayout.HelpBox("문구를 비우면 해당 표지는 조사 대상에서 제외됩니다.", MessageType.Info);
                var notes = data.FindProperty("_notes");
                if (notes.arraySize == Names.Length)
                {
                    for (int i = 0; i < Names.Length; i++)
                    {
                        EditorGUILayout.LabelField(Names[i]);
                        var note = notes.GetArrayElementAtIndex(i);
                        note.stringValue = EditorGUILayout.TextArea(note.stringValue, EditorStyles.textArea,
                            GUILayout.MinHeight(38));
                    }
                }
                else EditorGUILayout.HelpBox("문구가 5개여야 합니다. 기본값 복원으로 복구하세요.", MessageType.Error);
                data.ApplyModifiedProperties();
            }
            if (GUILayout.Button("상호작용 기본값 복원"))
            {
                var initial = CreateInstance<InteractionSettings>();
                Undo.RecordObject(asset, "조사 설정 복원");
                EditorUtility.CopySerializedManagedFieldsOnly(initial, asset);
                EditorUtility.SetDirty(asset);
                DestroyImmediate(initial);
            }
            if (GUILayout.Button("상호작용 저장")) AssetDatabase.SaveAssetIfDirty(asset);
        }

        private bool _lightingOpen = true;

        private void DrawDaylight()
        {
            _lightingOpen = EditorGUILayout.Foldout(_lightingOpen, "시간 · 낮밤 · 그림자", true);
            if (!_lightingOpen) return;
            var asset = AssetDatabase.LoadAssetAtPath<DaylightSettings>(Folder + "DaylightSettings.asset");
            if (!asset)
            {
                EditorGUILayout.HelpBox("DaylightSettings.asset을 확인하세요.", MessageType.Error);
                return;
            }

            using (var data = new SerializedObject(asset))
            {
                void Field(string key, string title) =>
                    EditorGUILayout.PropertyField(data.FindProperty(key), new GUIContent(title));
                Field("_rate", "게임 분 / 실제 초");
                Field("_sunrise", "일출 (시)");
                Field("_sunset", "일몰 (시)");
                Field("_day", "한낮");
                Field("_dusk", "박명");
                Field("_night", "밤");
                Field("_opacity", "그림자 농도");
                Field("_length", "그림자 길이");
                Field("_showClock", "시계 표시");
                data.ApplyModifiedProperties();
            }
            if (GUILayout.Button("시간과 조명 기본값 복원"))
            {
                var initial = CreateInstance<DaylightSettings>();
                Undo.RecordObject(asset, "시간과 조명 복원");
                EditorUtility.CopySerializedManagedFieldsOnly(initial, asset);
                EditorUtility.SetDirty(asset);
                DestroyImmediate(initial);
            }
            if (GUILayout.Button("시간과 조명 저장")) AssetDatabase.SaveAssetIfDirty(asset);

            if (!EditorApplication.isPlaying) return;
            var light = Object.FindFirstObjectByType<VillageDaylight>();
            if (!light) return;
            EditorGUILayout.HelpBox("미리보기 중 시계가 멈춥니다. 실시간 복귀 또는 창 닫기로 해제하세요.", MessageType.Info);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("아침")) light.PreviewMinute = (asset.Sunrise + 2) * 60;
                if (GUILayout.Button("정오")) light.PreviewMinute = 720;
                if (GUILayout.Button("해질녘")) light.PreviewMinute = asset.Sunset * 60;
                if (GUILayout.Button("밤")) light.PreviewMinute = 1320;
            }
            if (light.PreviewMinute >= 0)
            {
                int minute = light.PreviewMinute;
                light.PreviewMinute = EditorGUILayout.IntSlider($"{minute / 60:00}:{minute % 60:00}", minute, 0, 1439);
                if (GUILayout.Button("실시간 복귀")) light.PreviewMinute = -1;
            }
        }

        private VillageSettings _draft;

        private void OnDisable()
        {
            if (EditorApplication.isPlaying)
            {
                var light = Object.FindFirstObjectByType<VillageDaylight>();
                if (light) light.PreviewMinute = -1;
            }
            if (_draft) DestroyImmediate(_draft);
        }

        // 화면의 아래쪽이 마을 남쪽이다. 입구를 선택한 뒤 드래그해 1/4칸 단위로 이동한다.
        private int _drag = -1;
        private static readonly string[] Fields = { "_market", "_warehouse", "_dock", "_gate", "_home" };
        private static readonly string[] Names = { "시장", "창고", "부두", "성문", "집" };

        private void DrawMap(VillageSettings layout)
        {
            var area = GUILayoutUtility.GetAspectRect(2f);
            EditorGUI.DrawRect(area, new Color(.13f, .19f, .18f));
            float unit = area.width / 16;
            Vector2 Point(Vector2 p) => area.center + new Vector2(p.x, -p.y) * unit;
            Rect Zone(float x, float y, float w, float h) =>
                new Rect(Point(new Vector2(x,y)), new Vector2(w,h)*unit);
            var obstacle = new Color(.53f,.33f,.16f);
            EditorGUI.DrawRect(Zone(2,.5f,2,1), obstacle);
            EditorGUI.DrawRect(Zone(-5,2.75f,2,1), obstacle);
            EditorGUI.DrawRect(Zone(-5,1.75f,1,1), obstacle);
            EditorGUI.DrawRect(Zone(-.25f,.25f,.5f,.5f), Color.white);
            Event e = Event.current;
            int control = GUIUtility.GetControlID(FocusType.Passive);
            for (int i = 0; i < Fields.Length; i++)
            {
                Vector2 p = layout.Position(i);
                float half = Domain.VillageRoutes.HalfWidth(i);
                if (half > 0)
                    EditorGUI.DrawRect(Zone(p.x-half, p.y+Domain.VillageRoutes.Front+Domain.VillageRoutes.Depth,
                        2*half, Domain.VillageRoutes.Depth), new Color(.17f,.42f,.45f));
                var handle = new Rect(Point(p) - new Vector2(16,9), new Vector2(32,18));
                GUI.Box(handle, Names[i]);
                if (e.type == EventType.MouseDown && e.button == 0 && handle.Contains(e.mousePosition))
                {
                    _drag = i;
                    GUIUtility.hotControl = control;
                    e.Use();
                }
            }
            if (GUIUtility.hotControl != control || _drag < 0) return;
            if (e.type == EventType.MouseDrag)
            {
                Vector2 delta = (e.mousePosition - area.center) / unit;
                using (var data = new SerializedObject(layout))
                {
                    data.FindProperty(Fields[_drag]).vector2Value = new Vector2(
                        Mathf.Clamp(Mathf.Round(delta.x*4)/4, -7.5f, 7.5f),
                        Mathf.Clamp(Mathf.Round(-delta.y*4)/4, -3.5f, 3.5f));
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
                e.Use();
                Repaint();
            }
            if (e.type == EventType.MouseUp)
            {
                GUIUtility.hotControl = 0;
                _drag = -1;
                e.Use();
            }
        }

        private void DrawVillage()
        {
            EditorGUILayout.LabelField("마을 배치 · 입구 기준 좌표", EditorStyles.boldLabel);
            var layout = AssetDatabase.LoadAssetAtPath<VillageSettings>(Folder + "VillageSettings.asset");
            if (!layout)
            {
                EditorGUILayout.HelpBox("VillageSettings.asset을 확인하세요.", MessageType.Error);
                return;
            }
            // 숫자 입력 중의 불완전한 좌표는 실제 에셋과 분리한다.
            if (!_draft)
            {
                _draft = Instantiate(layout);
                _draft.hideFlags = HideFlags.HideAndDontSave;
            }
            using (var data = new SerializedObject(_draft))
            {
                void Position(string field, string label)
                {
                    var value = data.FindProperty(field);
                    value.vector2Value = EditorGUILayout.Vector2Field(label, value.vector2Value);
                }
                Position("_market", "시장");
                Position("_warehouse", "창고");
                Position("_dock", "부두");
                Position("_gate", "성문");
                Position("_home", "귀가");
                EditorGUILayout.PropertyField(data.FindProperty("_occlusionAlpha"), new GUIContent("가림 불투명도"));
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            DrawMap(_draft);
            string reason = _draft.ValidationError();
            bool valid = reason.Length == 0;
            if (!valid) EditorGUILayout.HelpBox(reason, MessageType.Warning);
            using (new EditorGUI.DisabledScope(!valid))
            {
                if (GUILayout.Button("마을 배치 적용 및 저장"))
                {
                    Undo.RecordObject(layout, "마을 표지 배치");
                    EditorUtility.CopySerializedManagedFieldsOnly(_draft, layout);
                    EditorUtility.SetDirty(layout);
                    AssetDatabase.SaveAssetIfDirty(layout);
                }
            }
            if (GUILayout.Button("에셋에서 다시 읽기"))
                EditorUtility.CopySerializedManagedFieldsOnly(layout, _draft);
            if (GUILayout.Button("기본 배치 불러오기"))
            {
                DestroyImmediate(_draft);
                _draft = CreateInstance<VillageSettings>();
                _draft.hideFlags = HideFlags.HideAndDontSave;
            }
        }

        private static void DrawSettings<T>(string title, string field, string label, int initial)
            where T : ScriptableObject
        {
            string path = Folder + typeof(T).Name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                EditorGUILayout.HelpBox(path + " 파일을 확인하세요.", MessageType.Error);
                return;
            }

            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            using (var data = new SerializedObject(asset))
            {
                var value = data.FindProperty(field);
                EditorGUILayout.PropertyField(value, new GUIContent(label));
                if (GUILayout.Button($"기본값 복원 ({initial})"))
                {
                    if (value.propertyType == SerializedPropertyType.Integer) value.intValue = initial;
                    else value.floatValue = initial;
                }
                data.ApplyModifiedProperties();
            }
            if (GUILayout.Button(typeof(T).Name + " 저장")) AssetDatabase.SaveAssetIfDirty(asset);
            EditorGUILayout.Space();
        }
    }
}
