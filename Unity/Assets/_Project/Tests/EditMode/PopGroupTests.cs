using System;
using System.Linq;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class PopGroupTests
    {
        private static int[] SplitSizes(int population)
        {
            return PopGroup.Split(population, TestEconomy.Create()).Select(g => g.Size).ToArray();
        }

        [Test]
        public void Split_DividesByTheSharesInEconomyJson()
        {
            Assert.That(SplitSizes(10000), Is.EqualTo(new[] { 8000, 1400, 400, 200 }));
        }

        [Test]
        public void Split_LeftOverPeopleBecomePeasants()
        {
            // 14%, 4% and 2% of 10007 are rounded down to 1400, 400 and 200.
            Assert.That(SplitSizes(10007), Is.EqualTo(new[] { 8007, 1400, 400, 200 }));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(999)]
        [TestCase(40000)]
        [TestCase(int.MaxValue)]
        public void Split_NobodyIsLost(int population)
        {
            Assert.That(SplitSizes(population).Sum(), Is.EqualTo(population));
        }

        [Test]
        public void Split_NegativePopulation_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SplitSizes(-1));
        }

        [Test]
        public void Constructor_InvalidData_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PopGroup(SocialClass.Elite, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PopGroup((SocialClass)99, 10));
        }

        [Test]
        public void ProvinceState_UnorderedGroups_AreSortedByClass()
        {
            var province = new ProvinceState(1, 1, PopGroup.Split(10000, TestEconomy.Create()).Reverse(), 1,
                TestGovernors.Honest());

            Assert.That(province.Groups.Select(g => g.Class), Is.EqualTo(new[]
                { SocialClass.Peasants, SocialClass.Craftsmen, SocialClass.Merchants, SocialClass.Elite }));
        }

        [Test]
        public void ProvinceState_Population_IsTheSumOfTheGroups()
        {
            var province = TestEconomy.Province(1, 1, 10000);

            province.Groups[1].Size += 50;

            Assert.That(province.Population, Is.EqualTo(10050));
        }

        [Test]
        public void ProvinceState_MissingOrDoubleGroup_Throws()
        {
            var groups = PopGroup.Split(10000, TestEconomy.Create());

            Assert.Throws<ArgumentException>(() => new ProvinceState(1, 1, groups.Skip(1), 1, TestGovernors.Honest()));
            Assert.Throws<ArgumentException>(() => new ProvinceState(1, 1, groups.Append(groups[0]), 1,
                TestGovernors.Honest()));
            Assert.Throws<ArgumentNullException>(() => new ProvinceState(1, 1, null, 1, TestGovernors.Honest()));
        }
    }
}
