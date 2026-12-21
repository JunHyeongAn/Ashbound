using System.Collections.Generic;
using Ashbound.Application;
using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>씬에서 새 게임 세션을 보유한다. AB-003의 부트스트랩에서 한 개만 배치한다.</summary>
    [DisallowMultipleComponent]
    public sealed class SessionHost : MonoBehaviour
    {
        [SerializeField, Tooltip("새 게임 시작 시 복사할 세계 설정")] private WorldSettings _world;

        [SerializeField] private RegionTravelSettings _travelSettings;
        [SerializeField] private VillageSettings _villageSettings;
        private Dictionary<string, Vector2> _entrancePositions;
        internal bool FordOpen { get; private set; } = true;

        internal Vector2 EntrancePosition(string id, float x, float y) =>
            _entrancePositions != null && _entrancePositions.TryGetValue(id, out var custom)
                ? custom : new Vector2(x, y);

        /// <summary>Awake 이후에 사용한다. 다른 컴포넌트에서는 Start 이후에 참조한다.</summary>
        public GameSession Session { get; private set; }

        /// <summary>역직렬화와 무결성 검사가 끝난 별도 회차만 설치한다.</summary>
        internal void Replace(GameSession candidate) =>
            Session = candidate ?? throw new System.ArgumentNullException(nameof(candidate));

        private void Awake()
        {
            // OnEnable에서 생성하면 일시적으로 비활성화할 때 진행 상황이 초기화된다.
            Ashbound.Domain.RegionGraph regions = null;
            if (_travelSettings)
            {
                try
                {
                    regions = _travelSettings.Build(_villageSettings, out _entrancePositions);
                    FordOpen = _travelSettings.FordOpen;
                }
                catch (System.ArgumentException error)
                {
                    _entrancePositions = null;
                    Debug.LogWarning("[AB-050] " + error.Message + " 기본 지역 설정으로 시작합니다.", this);
                }
            }
            try { Session = new GameSession(_world ? _world.Snapshot() : null, regions); }
            catch (System.ArgumentException error)
            {
                Debug.LogError("[AB-009] " + error.Message + " 이번 회차는 기본값으로 시작합니다.", this);
                Session = new GameSession(regions: regions);
            }
        }
    }
}
