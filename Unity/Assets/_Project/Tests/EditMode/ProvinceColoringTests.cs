using System;
using System.IO;
using System.Linq;
using Census.Core.Data;
using Census.Core.Model;
using NUnit.Framework;
using UnityEngine;

namespace Census.Core.Tests
{
    public class ProvinceColoringTests
    {
        // Triangle: 1, 2 and 3 all touch each other; 4 touches only 3.
        private static readonly ProvinceRegistry Triangle = new ProvinceRegistry(new[]
        {
            new Province(1, "a", "A", 0x110000, ResourceType.Grain, true, new[] { 2, 3 }),
            new Province(2, "b", "B", 0x220000, ResourceType.Grain, false, new[] { 1, 3 }),
            new Province(3, "c", "C", 0x330000, ResourceType.Grain, false, new[] { 1, 2, 4 }),
            new Province(4, "d", "D", 0x440000, ResourceType.Grain, false, new[] { 3 }),
        });

        private static void AssertNeighboursDiffer(ProvinceRegistry provinces, int colorCount)
        {
            var colors = ProvinceColoring.Assign(provinces, colorCount);
            foreach (var p in provinces.All)
            {
                Assert.That(colors[p.Id], Is.InRange(0, colorCount - 1));
                foreach (var n in p.NeighborIds)
                    Assert.That(colors[n], Is.Not.EqualTo(colors[p.Id]), $"Provinces {p.Id} and {n}");
            }
        }

        [Test]
        public void Assign_Triangle_NeighboursGetDifferentColours()
        {
            AssertNeighboursDiffer(Triangle, 3);
        }

        [Test]
        public void Assign_RealMap_SixColoursAreEnough()
        {
            var json = File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "Data", "provinces.json"));
            AssertNeighboursDiffer(ProvinceLoader.Load(json), 6);
        }

        [Test]
        public void Assign_IsDeterministic()
        {
            var first = ProvinceColoring.Assign(Triangle, 4);
            var second = ProvinceColoring.Assign(Triangle, 4);
            Assert.That(second.OrderBy(kv => kv.Key), Is.EqualTo(first.OrderBy(kv => kv.Key)));
        }

        [Test]
        public void Assign_TooFewColours_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => ProvinceColoring.Assign(Triangle, 2));
        }

        [Test]
        public void Assign_ZeroColours_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ProvinceColoring.Assign(Triangle, 0));
        }
    }
}
