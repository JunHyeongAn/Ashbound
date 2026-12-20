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
            EditorGUILayout.HelpBox("Play 중에도 설정 파일이 변경됩니다. Ctrl+Z로 취소할 수 있습니다.", MessageType.Info);
            DrawSettings<CameraSettings>("카메라 · 높을수록 멀리", "_viewPercent", "시야 (%)", 121);
            DrawSettings<MovementSettings>("플레이어", "_speed", "이동 속도 (칸/초)", 4);
            EditorGUILayout.EndScrollView();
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
