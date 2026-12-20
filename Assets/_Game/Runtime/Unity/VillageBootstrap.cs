using Ashbound.Application;
using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>마을 진입 시 같은 오브젝트의 호스트에서 이번 씬의 세션을 가져온다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SessionHost))]
    public sealed class VillageBootstrap : MonoBehaviour
    {
        /// <summary>Start가 완료되면 유효하다. 씬을 교체할 때 이전 참조를 재사용하지 않는다.</summary>
        public GameSession Session { get; private set; }

        private void Start()
        {
            // 컴포넌트 사이 Awake 순서에 의존하지 않는다. 세션 생성은 호스트만 담당한다.
            Session = GetComponent<SessionHost>().Session;
            if (Session == null)
            {
                Debug.LogError("[AB-003] SessionHost 초기화 실패", this);
                enabled = false;
                return;
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"[AB-003] Village 초기화 완료 · 시작 시각 {Session.AbsoluteMinute}분", this);
#endif
        }
    }
}
