using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashbound.Editor
{
    /// <summary>빌드 순서나 Play 설정을 변경하지 않고 마을을 단독으로 연다.</summary>
    internal static class VillageMenu
    {
        private const string Path = "Assets/_Game/Scenes/Village.unity";

        [MenuItem("Ashbound/Village 씬 열기", true)]
        private static bool CanOpen() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Ashbound/Village 씬 열기")]
        private static void Open()
        {
            // 저장을 요청하기 전에 대상이 있는지 확인해 현재 씬을 보호한다.
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Path) == null)
            {
                Debug.LogError($"[AB-003] 씬을 찾을 수 없습니다. {Path}");
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(Path, OpenSceneMode.Single);
        }
    }
}
