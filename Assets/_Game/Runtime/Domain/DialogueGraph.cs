using System;
using System.Collections.Generic;

namespace Ashbound.Domain
{
    /// <summary>새벽 적용 전에는 확정한 선택도 아직 마을에 드러나지 않는다.</summary>
    public enum ReplyCondition { Always, Shared, Shipped, Missed, SoldOut, HasBread }

    /// <summary>첫 질문의 답변 한 장. 조건이 맞지 않으면 표시 없이 otherwise로 넘어간다.</summary>
    [Serializable]
    public sealed class ReplyNode
    {
        public string id;
        public ReplyCondition condition;
        public string text;
        public string next;
        public string otherwise;

        internal bool Matches(WorldState world) => condition switch
        {
            ReplyCondition.Always => true,
            ReplyCondition.Shared => world.Applied && world.Route == GrainRoute.Share,
            ReplyCondition.Shipped => world.Shipment,
            ReplyCondition.Missed => world.Applied && world.Route == GrainRoute.Missed,
            ReplyCondition.SoldOut => world.Stock == 0,
            ReplyCondition.HasBread => world.Bread > 0,
            _ => false
        };
    }

    /// <summary>첫 노드에서 시작하며 빈 연결은 종료다. 모든 분기를 검사한 뒤에만 사용한다.</summary>
    public sealed class DialogueGraph
    {
        private readonly Dictionary<string, ReplyNode> _nodes = new Dictionary<string, ReplyNode>();
        private readonly string _start;

        /// <summary>편집 중 잘못된 연결은 장소별 오류로 보고한다. 긴 사슬의 재귀도 제한한다.</summary>
        public DialogueGraph(ReplyNode[] nodes)
        {
            if (nodes == null || nodes.Length == 0) return;
            if (nodes.Length > 64) throw new ArgumentException("답변은 장소당 64개까지 가능합니다.");
            foreach (var n in nodes)
            {
                if (n == null || string.IsNullOrWhiteSpace(n.id) || string.IsNullOrWhiteSpace(n.text))
                    throw new ArgumentException("답변 ID와 본문을 채우세요.");
                if (_nodes.ContainsKey(n.id)) throw new ArgumentException("중복 ID · " + n.id);
                if (!Enum.IsDefined(typeof(ReplyCondition), n.condition))
                    throw new ArgumentException("알 수 없는 조건 · " + n.id);
                if (n.condition == ReplyCondition.Always && !string.IsNullOrEmpty(n.otherwise))
                    throw new ArgumentException("Always에는 조건 실패 연결을 둘 수 없습니다 · " + n.id);
                _nodes.Add(n.id, n);
            }
            _start = nodes[0].id;
            var done = new HashSet<string>();
            var visiting = new HashSet<string>();
            void Check(string id)
            {
                if (string.IsNullOrEmpty(id) || done.Contains(id)) return;
                if (!_nodes.TryGetValue(id, out var n)) throw new ArgumentException("없는 ID · " + id);
                if (!visiting.Add(id)) throw new ArgumentException("순환 연결 · " + id);
                Check(n.next);
                Check(n.otherwise);
                visiting.Remove(id);
                done.Add(id);
            }
            Check(_start);
            foreach (string id in _nodes.Keys)
                if (!done.Contains(id)) throw new ArgumentException("도달할 수 없는 ID · " + id);
        }

        /// <summary>열 때 본문을 복사해 편집 중인 값이 진행 중 대화에 섞이지 않게 한다.</summary>
        public List<string> Read(WorldState world)
        {
            var pages = new List<string>();
            string id = _start;
            while (!string.IsNullOrEmpty(id))
            {
                var n = _nodes[id];
                bool show = n.Matches(world);
                if (show) pages.Add(n.text);
                id = show ? n.next : n.otherwise;
            }
            return pages;
        }
    }
}
