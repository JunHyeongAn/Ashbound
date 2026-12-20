using Ashbound.Application;
using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>씬에서 새 게임 세션을 보유한다. AB-003의 부트스트랩에서 한 개만 배치한다.</summary>
    [DisallowMultipleComponent]
    public sealed class SessionHost : MonoBehaviour
    {
        /// <summary>Awake 이후에 사용한다. 다른 컴포넌트에서는 Start 이후에 참조한다.</summary>
        public GameSession Session { get; private set; }

        private void Awake()
        {
            // OnEnable에서 생성하면 일시적으로 비활성화할 때 진행 상황이 초기화된다.
            Session = new GameSession();
        }
    }
}
