namespace Ashbound.Domain
{
    /// <summary>두 질문과 종료로 구성된 한 번의 조사. 키 해제 전에는 재진입을 차단한다.</summary>
    public sealed class DialogueFlow
    {
        /// <summary>선택 화면, 답변, 입력 해제 대기를 각각 분리한다.</summary>
        public enum Stage { Closed, Questions, Answer, Releasing }

        /// <summary>현재 대화 단계다.</summary>
        public Stage State { get; private set; }
        /// <summary>0과 1은 질문, 마지막 항목은 종료다. 답변에서 돌아와도 같은 항목을 유지한다.</summary>
        public int Selected { get; private set; }
        /// <summary>입력 해제 대기를 포함해 플레이어 조작과 세계 시계를 잠근다.</summary>
        public bool Locked => State != Stage.Closed;

        /// <summary>마지막 선택지는 항상 종료다.</summary>
        public int ExitIndex { get; private set; } = 2;

        /// <summary>두 기본 질문 다음에 선택 행동을 하나까지 추가한다.</summary>
        public bool Open(bool extra = false, int questions = 2)
        {
            if (Locked || questions < 0 || questions > 2) return false;
            ExitIndex = questions + (extra ? 1 : 0);
            Selected = 0;
            State = Stage.Questions;
            return true;
        }

        /// <summary>한 번의 방향 입력으로 위아래 순환한다.</summary>
        public void Move(int step)
        {
            if (State == Stage.Questions)
                Selected = (Selected + System.Math.Sign(step) + ExitIndex + 1) % (ExitIndex + 1);
        }

        /// <summary>답변의 확인 버튼은 목록으로, 목록의 종료 버튼은 해제 대기로 이동한다.</summary>
        public void Submit(int index)
        {
            if (State == Stage.Answer && index == 0)
            {
                State = Stage.Questions;
                return;
            }
            if (State != Stage.Questions || index < 0 || index > ExitIndex) return;
            Selected = index;
            State = index == ExitIndex ? Stage.Releasing : Stage.Answer;
        }

        /// <summary>답변에서 취소하면 한 단계 돌아가고, 질문에서 취소하면 닫는다.</summary>
        public void Cancel()
        {
            if (State == Stage.Answer) State = Stage.Questions;
            else if (State == Stage.Questions) State = Stage.Releasing;
        }

        /// <summary>조사·공격·UI 버튼이 모두 해제된 뒤에만 입력을 반환한다.</summary>
        public bool TryRelease(bool held)
        {
            if (State != Stage.Releasing || held) return false;
            State = Stage.Closed;
            return true;
        }
    }
}
