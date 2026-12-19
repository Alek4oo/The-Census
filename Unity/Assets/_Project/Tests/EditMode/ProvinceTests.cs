using System;
using System.Collections.Generic;
using Census.Core.Model;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class ProvinceTests
    {
        private static Province Create(int id = 3, string key = "philippopolis", string name = "Philippopolis",
            int colorKey = 0xBBF26D, IEnumerable<int> neighbors = null)
        {
            return new Province(id, key, name, colorKey, ResourceType.Grain, false,
                neighbors ?? new[] { 2, 4, 6, 8 });
        }

        [Test]
        public void Constructor_ValidData_StoresAllValues()
        {
            var p = new Province(1, "constantinople", "Constantinople", 0xBF5656,
                ResourceType.Fish, true, new[] { 2, 22, 23 });

            Assert.That(p.Id, Is.EqualTo(1));
            Assert.That(p.Key, Is.EqualTo("constantinople"));
            Assert.That(p.Name, Is.EqualTo("Constantinople"));
            Assert.That(p.ColorKey, Is.EqualTo(0xBF5656));
            Assert.That(p.Resource, Is.EqualTo(ResourceType.Fish));
            Assert.That(p.IsCapital, Is.True);
            Assert.That(p.NeighborIds, Is.EqualTo(new[] { 2, 22, 23 }));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Constructor_IdNotPositive_Throws(int id)
        {
            Assert.Throws<ArgumentException>(() => Create(id: id));
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void Constructor_EmptyName_Throws(string name)
        {
            Assert.Throws<ArgumentException>(() => Create(name: name));
        }

        [Test]
        public void Constructor_EmptyKey_Throws()
        {
            Assert.Throws<ArgumentException>(() => Create(key: ""));
        }

        [TestCase(-1)]
        [TestCase(0x1000000)]
        public void Constructor_ColorOutOfRange_Throws(int colorKey)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Create(colorKey: colorKey));
        }

        [Test]
        public void Constructor_OwnIdAsNeighbor_Throws()
        {
            Assert.Throws<ArgumentException>(() => Create(id: 3, neighbors: new[] { 2, 3 }));
        }

        [Test]
        public void Constructor_NullNeighbors_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => new Province(3, "philippopolis", "Philippopolis", 0xBBF26D, ResourceType.Grain, false, null));
        }

        [Test]
        public void NeighborIds_ChangingSourceArray_DoesNotChangeProvince()
        {
            var source = new[] { 2, 4 };
            var p = Create(neighbors: source);

            source[0] = 99;

            Assert.That(p.NeighborIds, Is.EqualTo(new[] { 2, 4 }));
        }
    }
}
