using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashbound.Editor
{
    /// <summary>AB-001 초기 씬과 실행 상태를 확인한다. 프로젝트 설정은 수정하지 않는다.</summary>
    internal sealed class BaselineWindow : EditorWindow
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Ashbound/프로젝트 점검")]
        private static void ShowWindow()
        {
            GetWindow<BaselineWindow>("프로젝트 점검");
        }

        // Play 전환 중에는 활성 씬이 교체될 수 있어 전환 완료 후 다시 그린다.
        private void OnEnable() => EditorApplication.playModeStateChanged += RefreshState;
        private void OnDisable() => EditorApplication.playModeStateChanged -= RefreshState;
        private void RefreshState(PlayModeStateChange state) => Repaint();

        private void OnGUI()
        {
            GUILayout.Label("AB-001  초기 실행 확인", EditorStyles.boldLabel);
            bool exists = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null;
            bool enabledInBuild = EditorBuildSettings.scenes.Any(s => s.enabled && s.path == ScenePath);
            bool active = SceneManager.GetActiveScene().path == ScenePath;
            bool playing = EditorApplication.isPlaying && active && !EditorApplication.isPaused;
            string report = string.Join("\n", new[]
            {
                $"AB-001 | {DateTime.UtcNow:u} | {SystemInfo.operatingSystem}",
                $"Unity {UnityEngine.Application.unityVersion}",
                Line(UnityEngine.Application.unityVersion == "6000.3.24f1", "편집기 버전", "Hub에서 6000.3.24f1로 열기"),
                Line(exists, "SampleScene", "씬과 .meta 파일 확인"),
                Line(enabledInBuild, "빌드 목록", "Build Profiles의 Scene List 확인"),
                Line(active, "활성 씬", "SampleScene 열기"),
                Line(playing, "실행 중", "SampleScene에서 Play 시작 또는 일시정지 해제")
            });
            EditorGUILayout.HelpBox(report, MessageType.Info);

            // 사용자가 저장 대화상자를 취소하면 현재 작업 중인 씬을 그대로 둔다.
            using (new EditorGUI.DisabledScope(!exists || active || EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("SampleScene 열기") &&
                    EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    EditorSceneManager.OpenScene(ScenePath);
                    GUIUtility.ExitGUI();
                }
            }
            if (GUILayout.Button("현재 결과 복사"))
                EditorGUIUtility.systemCopyBuffer = report;

            EditorGUILayout.HelpBox("Play 중 결과를 복사하세요. Console 오류와 패키지 변경은 별도로 확인하세요.",
                MessageType.None);
        }

        private static string Line(bool passed, string label, string help) =>
            passed ? $"[확인] {label}" : $"[대기] {label} — {help}";
    }
}
