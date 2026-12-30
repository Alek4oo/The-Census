using System.Linq;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class LieFormulaTests
    {
        private static readonly GovernorConfig Rules = TestGovernors.CreateWithLies();

        private static int Hidden(int honesty, int loyalty) => LieFormula.HiddenPerMille(honesty, loyalty, Rules);

        [TestCase(100, 20, 0)]
        [TestCase(80, 10, 0)] // honest enough, although he is disloyal
        [TestCase(79, 50, 3)]
        [TestCase(50, 70, 90)]
        [TestCase(50, 50, 90)] // loyalty matters only below 50
        [TestCase(50, 25, 135)]
        [TestCase(13, 70, 201)]
        [TestCase(0, 60, 240)]
        [TestCase(0, 30, 336)]
        [TestCase(0, 10, 400)] // 432 without the limit
        public void HiddenPerMille_KnownGovernors(int honesty, int loyalty, int expected)
        {
            Assert.That(Hidden(honesty, loyalty), Is.EqualTo(expected));
        }

        [Test]
        public void HiddenPerMille_WorseCharacter_NeverHidesLess()
        {
            for (var honesty = 0; honesty <= Governor.MaxTrait; honesty++)
            {
                for (var loyalty = 0; loyalty <= Governor.MaxTrait; loyalty++)
                {
                    var hidden = Hidden(honesty, loyalty);
                    var who = $"honesty {honesty}, loyalty {loyalty}";

                    Assert.That(hidden, Is.InRange(0, 400), who);
                    if (honesty > 0)
                        Assert.That(Hidden(honesty - 1, loyalty), Is.GreaterThanOrEqualTo(hidden), who);
                    if (loyalty > 0)
                        Assert.That(Hidden(honesty, loyalty - 1), Is.GreaterThanOrEqualTo(hidden), who);
                }
            }
        }

        [TestCase(0, 0, 0)]
        [TestCase(200, 160, 240)]
        [TestCase(400, 320, 400)] // 480 without the limit
        public void HiddenOutputPerMille_IsCloseToTheHiddenPeople(int hiddenPeople, int min, int max)
        {
            var random = new DeterministicRandom(42);

            var hidden = Enumerable.Range(0, 1000)
                .Select(_ => LieFormula.HiddenOutputPerMille(hiddenPeople, Rules, random)).ToArray();

            Assert.That(hidden.Min(), Is.EqualTo(min));
            Assert.That(hidden.Max(), Is.EqualTo(max));
        }

        [Test]
        public void HiddenOutputPerMille_TakesOneRandomNumber_AlsoForAnHonestGovernor()
        {
            var honest = new DeterministicRandom(42);
            var liar = new DeterministicRandom(42);

            LieFormula.HiddenOutputPerMille(0, Rules, honest);
            LieFormula.HiddenOutputPerMille(300, Rules, liar);

            Assert.That(honest.State, Is.EqualTo(liar.State));
            Assert.That(honest.State, Is.Not.EqualTo(new DeterministicRandom(42).State));
        }
    }
}
