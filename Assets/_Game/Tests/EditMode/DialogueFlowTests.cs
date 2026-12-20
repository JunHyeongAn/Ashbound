using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    /// <summary>UI 구현과 무관하게 선택 분기와 입력 잠금을 검증한다.</summary>
    [Category("AB-008")]
    public sealed class DialogueFlowTests
    {
        /// <summary>답변을 닫으면 원래 질문에 커서가 남는다.</summary>
        [TestCase(0)]
        [TestCase(1)]
        public void Submit_Answer_ReturnsToSameQuestion(int index)
        {
            var flow = new DialogueFlow();
            flow.Open();
            flow.Submit(index);
            Assert.That(flow.State, Is.EqualTo(DialogueFlow.Stage.Answer));
            flow.Submit(0);
            Assert.That(flow.Selected, Is.EqualTo(index));
            Assert.That(flow.State, Is.EqualTo(DialogueFlow.Stage.Questions));
        }

        /// <summary>종료 버튼을 계속 눌러도 재진입·입력 반환이 발생하지 않는다.</summary>
        [Test]
        public void Exit_Held_LocksUntilReleased()
        {
            var flow = new DialogueFlow();
            flow.Open();
            flow.Move(-1);
            flow.Submit(flow.Selected);
            Assert.That(flow.TryRelease(true), Is.False);
            Assert.That(flow.Open(), Is.False);
            Assert.That(flow.TryRelease(false), Is.True);
            Assert.That(flow.Locked, Is.False);
            Assert.That(flow.Open(), Is.True);
            Assert.That(flow.Selected, Is.Zero);
        }

        /// <summary>잘못된 선택은 무시하고 취소는 한 단계씩 동작한다.</summary>
        [Test]
        public void Cancel_InvalidIndexAndBack_DoNotSkipStages()
        {
            var flow = new DialogueFlow();
            flow.Open();
            flow.Submit(7);
            Assert.That(flow.State, Is.EqualTo(DialogueFlow.Stage.Questions));
            flow.Submit(1);
            flow.Cancel();
            Assert.That(flow.State, Is.EqualTo(DialogueFlow.Stage.Questions));
            flow.Cancel();
            Assert.That(flow.State, Is.EqualTo(DialogueFlow.Stage.Releasing));
        }
    }
}
