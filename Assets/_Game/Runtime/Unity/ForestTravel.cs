using System.Collections.Generic;
using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>마을 생성 후 조명 수집 전에 두 지역을 준비한다. 플레이어와 외곽 벽은 공유한다.</summary>
    [DefaultExecutionOrder(450)]
    public sealed class ForestTravel : MonoBehaviour
    {
        [SerializeField] private ForestSettings _settings;
        [SerializeField] private Texture2D _forest;
        [SerializeField] private Texture2D _forestposts;
        private readonly List<GameObject> _village = new List<GameObject>();
        private readonly Transform[] _posts = new Transform[3];
        private readonly List<Sprite> _sprites = new List<Sprite>();
        private GameObject _woods;
        private Rigidbody2D _player;
        private SessionHost _host;

        internal bool Outside => _woods && _woods.activeSelf;
        internal Transform Post(int index) => _posts[index];
        internal int Minutes => _settings.Minutes;

        private void Start()
        {
            if (!_settings || !_settings.Valid || !_forest || !_forestposts)
            {
                Debug.LogError("[AB-030] 숲 배치와 원화를 확인하세요.", this);
                enabled = false;
                return;
            }
            _host = GetComponent<SessionHost>();
            _player = GetComponentInChildren<PlayerMotor>().GetComponent<Rigidbody2D>();
            foreach (Transform child in transform)
            {
                if (child == _player.transform || !child.gameObject.activeSelf) continue;
                if (child.name == "North" || child.name == "South" || child.name == "West" || child.name == "East") continue;
                if (child.GetComponent<SpriteRenderer>() || child.GetComponent<BoxCollider2D>() ||
                    child.GetComponentInChildren<SpriteRenderer>()) _village.Add(child.gameObject);
            }
            _woods = new GameObject("숲길");
            _woods.transform.SetParent(transform, false);
            Draw(_woods, _forest, new Rect(0, 0, _forest.width, _forest.height), Vector2.one * .5f, -2);
            var labels = new[] { "숲지기", "약초꾼", "마을로 돌아가기" };
            for (int i = 0; i < 3; i++)
            {
                var post = new GameObject(labels[i]);
                _posts[i] = post.transform;
                post.transform.SetParent(_woods.transform, false);
                post.transform.localPosition = _settings.Point(i);
                post.transform.localScale = Vector3.one * _settings.Size;
                Draw(post, _forestposts, new Rect(i * 16, 0, 16, 24), new Vector2(.5f, 0), 2);
            }
            _woods.SetActive(false);
        }

        private void Draw(GameObject target, Texture2D texture, Rect rect, Vector2 pivot, int order)
        {
            var sprite = Sprite.Create(texture, rect, pivot, 16, 0, SpriteMeshType.FullRect);
            _sprites.Add(sprite);
            var view = target.AddComponent<SpriteRenderer>();
            view.sprite = sprite;
            view.sortingOrder = order;
        }

        // 불러오기는 지역 표시만 교체한다. 요금이나 시간은 새 이동에만 부과한다.
        internal void Display(bool forest)
        {
            if (forest && !_woods) throw new System.InvalidOperationException("숲 설정을 확인하세요.");
            if (Outside == forest) return;
            foreach (var obj in _village) obj.SetActive(!forest);
            _woods.SetActive(forest);
            Physics2D.SyncTransforms();
        }

        internal bool MoveTo(bool forest)
        {
            if (!_woods || !_host.Session.Travel(forest, Minutes)) return false;
            Display(forest);
            Vector2 arrival = forest ? _posts[2].position : GetComponent<VillageSigns>().Post(3).position;
            _player.linearVelocity = Vector2.zero;
            _player.position = arrival;
            return true;
        }

        private void OnDestroy()
        {
            foreach (var sprite in _sprites) if (sprite) Destroy(sprite);
        }
    }
}
