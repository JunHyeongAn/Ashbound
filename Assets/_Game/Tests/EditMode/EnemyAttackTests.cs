using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    [Category("AB-053")]
    public sealed class EnemyAttackTests
    {
        [Test]
        public void WindupActiveAndRecoveryKeepStartingDirection()
        {
            var enemy = ReadyEnemy();
            Assert.That(enemy.BeginAttack(3, 4, .5f, .25f, .5f), Is.True);
            Assert.That(enemy.AttackPhase, Is.EqualTo(EnemyAttackPhase.Windup));
            Assert.That(enemy.AttackDirectionX, Is.EqualTo(.6f).Within(.0001f));
            Assert.That(enemy.AttackDirectionY, Is.EqualTo(.8f).Within(.0001f));
            Assert.That(enemy.BeginAttack(-5, 0, .5f, .25f, .5f), Is.False);
            Assert.That(enemy.StepAttack(.25f), Is.False);
            Assert.That(enemy.TryAttackHit(3, 4, 5, .8f), Is.False);
            Assert.That(enemy.StepAttack(.25f), Is.True);
            Assert.That(enemy.AttackPhase, Is.EqualTo(EnemyAttackPhase.Active));
            Assert.That(enemy.TryAttackHit(-3, -4, 5, .8f), Is.False);
            Assert.That(enemy.TryAttackHit(3, 4, 4, .8f), Is.False);
            Assert.That(enemy.TryAttackHit(3, 4, 5, .8f), Is.True);
            Assert.That(enemy.TryAttackHit(3, 4, 5, .8f), Is.False);
            Assert.That(enemy.StepAttack(.25f), Is.True);
            Assert.That(enemy.AttackPhase, Is.EqualTo(EnemyAttackPhase.Recovery));
            Assert.That(enemy.TryAttackHit(3, 4, 5, .8f), Is.False);
            Assert.That(enemy.StepAttack(.5f), Is.False);
            Assert.That(enemy.AttackPhase, Is.EqualTo(EnemyAttackPhase.Idle));
        }

        [Test]
        public void LongFrameThatCrossesAllPhasesCanHitOnlyOnce()
        {
            var enemy = ReadyEnemy();
            Assert.That(enemy.BeginAttack(1, 0, .5f, .25f, .5f), Is.True);
            Assert.That(enemy.StepAttack(2), Is.True);
            Assert.That(enemy.AttackPhase, Is.EqualTo(EnemyAttackPhase.Idle));
            Assert.That(enemy.TryAttackHit(1, 0, 2, 1), Is.True);
            Assert.That(enemy.TryAttackHit(1, 0, 2, 1), Is.False);
            Assert.That(enemy.StepAttack(.1f), Is.False);
            Assert.That(enemy.TryAttackHit(1, 0, 2, 1), Is.False);
        }

        [TestCase(8, EnemyState.Surrender)]
        [TestCase(10, EnemyState.Dead)]
        public void SurrenderAndDeathCancelEvenAnAlreadyOpenWindow(int damage, EnemyState state)
        {
            var enemy = ReadyEnemy();
            Assert.That(enemy.BeginAttack(1, 0, .5f, .25f, .5f), Is.True);
            Assert.That(enemy.StepAttack(.5f), Is.True);
            Assert.That(enemy.Hit(damage), Is.True);
            Assert.That(enemy.State, Is.EqualTo(state));
            Assert.That(enemy.AttackPhase, Is.EqualTo(EnemyAttackPhase.Idle));
            Assert.That(enemy.TryAttackHit(1, 0, 2, 1), Is.False);
            Assert.That(enemy.BeginAttack(1, 0, .5f, .25f, .5f), Is.False);
        }

        [Test]
        public void InvalidStartAndReturnDoNotProduceAnAttack()
        {
            var enemy = new ForestOpponent(10, 2);
            Assert.That(enemy.BeginAttack(1, 0, .5f, .25f, .5f), Is.False);
            enemy.Sense(1, 0, 5, 8);
            Assert.That(enemy.BeginAttack(0, 0, .5f, .25f, .5f), Is.False);
            Assert.That(enemy.BeginAttack(1, 0, .5f, float.PositiveInfinity, .5f), Is.False);
            Assert.That(enemy.BeginAttack(1, 0, .5f, .25f, .5f), Is.True);
            enemy.Sense(9, 8, 5, 8);
            Assert.That(enemy.State, Is.EqualTo(EnemyState.Return));
            Assert.That(enemy.AttackPhase, Is.EqualTo(EnemyAttackPhase.Idle));
            Assert.That(enemy.StepAttack(1), Is.False);
        }

        private static ForestOpponent ReadyEnemy()
        {
            var enemy = new ForestOpponent(10, 2);
            enemy.Sense(1, 0, 5, 8);
            return enemy;
        }
    }
}
