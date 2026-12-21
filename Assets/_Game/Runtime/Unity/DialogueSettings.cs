using System;
using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>고정 지점 ID에 연결할 조사 대화 원본. 첫 문장은 InteractionSettings에서 읽는다.</summary>
    public sealed class DialogueSettings : ScriptableObject
    {
        /// <summary>한 장소의 두 가지 질문과 답변이다.</summary>
        [Serializable]
        public sealed class Entry
        {
            [Tooltip("첫 문장 재정의. 빈칸이면 상황 설명을 자동 생성한다.")] public string opening;
            [Tooltip("표시 이름")] public string title;
            [Tooltip("첫 번째 질문")] public string first;
            [Tooltip("첫 번째 답변")] public string firstReply;
            [Tooltip("첫 질문의 조건별 답변. 첫 항목부터 시작하고 빈 연결에서 끝난다.")]
            public Domain.ReplyNode[] replies = Array.Empty<Domain.ReplyNode>();
            [Tooltip("두 번째 질문")] public string second;
            [Tooltip("두 번째 질문도 첫 질문과 독립적으로 조건을 평가한다.")]
            public Domain.ReplyNode[] secondReplies = Array.Empty<Domain.ReplyNode>();
            [Tooltip("두 번째 답변")] public string secondReply;

            /// <summary>편집기 미리보기와 실제 대화가 같은 우선순위로 본문을 선택한다.</summary>
            public System.Collections.Generic.List<string> Pages(Domain.WorldState world, string place, int question, string note)
            {
                var pages = new Domain.DialogueGraph(question == 0 ? replies : secondReplies).Read(world);
                if (pages.Count == 0)
                {
                    if (question == 0 && place == "gate" && string.IsNullOrWhiteSpace(opening))
                        pages.Add(Domain.VillageStory.Describe(world, place, note));
                    else pages.Add(question == 0 ? firstReply : secondReply);
                }
                return pages;
            }

            /// <summary>편집 중 비어 있는 항목이 있으면 기존 조사 방식으로 돌아간다.</summary>
            public bool Valid => !string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(first)
                && !string.IsNullOrWhiteSpace(firstReply) && !string.IsNullOrWhiteSpace(second)
                && !string.IsNullOrWhiteSpace(secondReply);
        }

        [SerializeField, Tooltip("끄면 짧은 조사 결과만 표시한다.")] private bool _enabled = true;
        [SerializeField, Range(14, 22), Tooltip("기준 화면에서의 본문 크기")] private int _fontSize = 17;
        [SerializeField] private Entry market = new Entry {
            replies = new Domain.ReplyNode[] {
                new Domain.ReplyNode { id = "share", condition = Domain.ReplyCondition.Shared,
                    text = "가격표 모서리에 작은 글씨로 적혀 있다. “한 집에 한 줄씩. 줄을 못 서는 집은 내가 간다.”", next = "signature", otherwise = "ship" },
                new Domain.ReplyNode { id = "signature", condition = Domain.ReplyCondition.Always,
                    text = "그 밑에 제빵사가 서명을 받기 시작했다. 첫 줄에는 네 이름이 적혀 있다.", next = "", otherwise = "" },
                new Domain.ReplyNode { id = "ship", condition = Domain.ReplyCondition.Shipped,
                    text = "가격표 뒷면에 배삯 영수증이 붙어 있다. 어제 보낸 곡물을 다시 사 오는 데 든 돈이다.", next = "", otherwise = "missed" },
                new Domain.ReplyNode { id = "missed", condition = Domain.ReplyCondition.Missed,
                    text = "가격표가 뒤집혀 있다. “화덕 열쇠는 이웃에게 맡겼습니다. 첫 배로 떠납니다.”", next = "", otherwise = "" },
            },
            title = "시장 · 빈 빵 가판대",
            first = "가격표 아래를 살핀다",
            firstReply = "두 닢, 세 닢, 다시 네 닢. 분필 자국이 겹쳐 있다. 마지막 숫자 옆에는 ‘외상 사절’이라고 적혀 있다.",
            second = "바구니를 들어 본다",
            secondReply = "바닥에 밀가루가 조금 남았다. 북쪽 창고의 붉은 밀랍 조각도 하나 묻어 있다."
        };
        [SerializeField] private Entry warehouse = new Entry {
            title = "창고 · 잠긴 문",
            first = "봉인을 들여다본다",
            firstReply = "밀랍에는 성문 위와 같은 문장이 찍혀 있다. 봉인을 떼면 경비가 금방 알아챌 것이다.",
            second = "문에 귀를 댄다",
            secondReply = "포대를 끌어당기는 소리 사이로 목소리가 샌다. “해 지기 전에 배에 실어야 해.”"
        };
        [SerializeField] private Entry dock = new Entry {
            title = "부두 · 젖은 잔교",
            first = "널빤지 위의 흔적을 좇는다",
            firstReply = "나뭇결 틈마다 보리 낟알이 끼어 있다. 수레바퀴 자국은 창고 쪽으로 이어진다.",
            second = "뱃사공의 쪽지를 읽는다",
            secondReply = "“빈 배로 돌아오지 말 것.” 종이 귀퉁이에 성문 경비대의 도장이 찍혀 있다."
        };
        [SerializeField] private Entry gate = new Entry {
            title = "성문 · 경비대 게시판",
            first = "배급 공고를 읽는다",
            firstReply = "오후 여섯 시에 명부를 닫는다. 아래에는 서툰 글씨로 가족 수를 고친 흔적이 보인다.",
            second = "교대표를 확인한다",
            secondReply = "저녁 근무자는 교대 직후 창고 봉인을 확인한다. 오늘은 순찰 인원도 두 배다."
        };
        [SerializeField] private Entry home = new Entry {
            title = "집 · 문턱",
            first = "흠집을 손끝으로 짚는다",
            firstReply = "작년 겨울에 장작을 쪼개다 도끼가 빗나갔던 자리다. 그때는 이웃에게 나눌 빵도 있었다.",
            second = "문틈에 꽂힌 편지를 펼친다",
            secondReply = "“오늘도 가게를 열지 못했어. 시간 나면 시장에 들러 줘.” 빵집에서 온 편지다."
        };

        [SerializeField] private Entry ranger = new Entry {
            title = "숲지기",
            opening = "길가의 소나무에 새로 난 칼자국이 있다.",
            first = "나무의 표식을 묻는다",
            firstReply = "“같은 길로 두 번 돌아오지 않으려고 새겨 둔 거야.”",
            second = "마을로 가는 길을 묻는다",
            secondReply = "“남쪽 이정표에서 내리막길을 따라가면 성문이 보여.”",
        };

        [SerializeField] private Entry herbalist = new Entry {
            title = "약초꾼",
            opening = "누군가 꽃대만 남기고 뿌리를 파냈다.",
            first = "바구니를 살펴본다",
            firstReply = "쓴풀 뿌리 사이에 푸른 실로 묶은 편지가 보인다.",
            second = "편지의 주인을 묻는다",
            secondReply = "“성 안에 있는 동생 거예요. 어제부터 답이 없네요.”",
        };

        [SerializeField, Tooltip("선택 행동의 표시 이름. 비우면 기본 문구를 사용한다.")]
        private string[] _actions = new string[8];

        /// <summary>명령 코드는 고정하고 화면 문구만 변경한다.</summary>
        public string Caption(Domain.VillageCommand command)
        {
            int i = (int)command - 1;
            return _actions != null && i >= 0 && i < _actions.Length && !string.IsNullOrWhiteSpace(_actions[i])
                ? _actions[i] : Domain.VillageStory.Caption(command);
        }

        /// <summary>대화창 본문 크기다.</summary>
        public int FontSize => Mathf.Clamp(_fontSize, 14, 22);

        /// <summary>비활성·미등록·불완전한 항목은 null을 반환한다.</summary>
        public Entry Find(string id)
        {
            var entry = Source(id);
            return _enabled && entry != null && entry.Valid ? entry : null;
        }

        private static readonly Entry BakerSpeech = new Entry
        {
            title = "린 · 제빵사", first = "오늘 빵 얘기를 묻는다",
            firstReply = "“한 덩이씩만 내놓고 있어요. 줄을 못 서는 집은 제가 찾아가요.”",
            second = "곡물 사정을 묻는다", secondReply = "“밀이 들어와야 내일도 화덕을 피울 수 있어요.”"
        };
        private static readonly Entry GuardSpeech = new Entry
        {
            title = "로한 · 경비", first = "성문 통행을 묻는다",
            firstReply = "“통과할 거라면 북쪽 성문으로 가. 닫힌 문은 억지로 열 수 없어.”",
            second = "배급을 묻는다", secondReply = "“오늘 명부가 마감되면 봉인부터 확인한다.”"
        };
        private static readonly Entry BoatmanSpeech = new Entry
        {
            title = "바렌 · 뱃사공", first = "배에 실을 짐을 묻는다",
            firstReply = "“창고가 열리면 손수레부터 끌고 갈 거야.”",
            second = "강 상류에 대해 묻는다", secondReply = "“어두워진 뒤에는 뱃사람도 강 한가운데를 지나지 않아.”"
        };

        private static readonly Entry InnkeeperSpeech = new Entry
        {
            title = "미라 · 여관 주인",
            opening = "“어서 와요. 재 묻은 등불 여관이에요. 침상은 여덟 닢이랍니다. 잠깐 앉아서 몸을 녹여도 괜찮아요.”",
            first = "여관은 오래되었나요?",
            firstReply = "“남편과 피난민을 재우려고 열었죠. 불이 난 뒤로 손님이 끊이지 않아요. 이제는 저 혼자 운영하지만요.”",
            second = "요즘 이 근처에 무슨 일이 있나요?",
            secondReply = "“북쪽 숲에 약탈자가 늘었대요. 해 진 뒤에는 밖에 나가지 않는 게 좋아요. 강에서도 이상한 소리가 난다더군요.”"
        };

        /// <summary>표지의 글과 주민이 직접 할 말을 별개로 유지한다.</summary>
        internal Entry FindResident(string id) => !_enabled ? null : id switch
        {
            "npc.baker" => BakerSpeech, "npc.guard" => GuardSpeech, "npc.boatman" => BoatmanSpeech, "npc.innkeeper" => InnkeeperSpeech, _ => null
        };

        /// <summary>편집기 검사용 원본이다. 비활성 장소도 반환한다.</summary>
        public Entry Source(string id)
        {
            return id switch {
                "market" => market, "warehouse" => warehouse, "dock" => dock,
                "gate" => gate, "home" => home, "ranger" => ranger, "herbalist" => herbalist, _ => null
            };
        }
    }
}
