using Census.Core.Data;
using Census.Core.Model;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class MapValidatorTests
    {
        private const int Red = 0xFF0000;
        private const int Blue = 0x0000FF;
        private const int Green = 0x00FF00;

        private static ProvinceRegistry Registry(int[] redNeighbours, int[] blueNeighbours, int[] greenNeighbours) =>
            new ProvinceRegistry(new[]
            {
                new Province(1, "red", "Red", Red, ResourceType.Grain, true, redNeighbours),
                new Province(2, "blue", "Blue", Blue, ResourceType.Grain, false, blueNeighbours),
                new Province(3, "green", "Green", Green, ResourceType.Grain, false, greenNeighbours),
            });

        // 3 x 1 map: Red | Blue | Green. Red-Blue and Blue-Green touch, Red-Green do not.
        private static readonly int[] Row = { Red, Blue, Green };

        [Test]
        public void Validate_MatchingMapAndJson_IsValid()
        {
            var map = new ProvinceMap(3, 1, Row, Registry(new[] { 2 }, new[] { 1, 3 }, new[] { 2 }));
            var report = MapValidator.Validate(map);

            Assert.That(report.IsValid, Is.True, string.Join("\n", report.Problems()));
            Assert.That(report.Problems(), Is.Empty);
        }

        [Test]
        public void Validate_TouchingButNotListed_ReportsMissingNeighbour()
        {
            var map = new ProvinceMap(3, 1, Row, Registry(new[] { 2 }, new[] { 1 }, new int[0]));
            var report = MapValidator.Validate(map);

            Assert.That(report.MissingNeighbors, Is.EqualTo(new[] { (2, 3) }));
            Assert.That(report.IsValid, Is.False);
        }

        [Test]
        public void Validate_ListedButNotTouching_ReportsExtraNeighbour()
        {
            var map = new ProvinceMap(3, 1, Row, Registry(new[] { 2, 3 }, new[] { 1, 3 }, new[] { 1, 2 }));
            var report = MapValidator.Validate(map);

            Assert.That(report.ExtraNeighbors, Is.EqualTo(new[] { (1, 3) }));
            Assert.That(report.MissingNeighbors, Is.Empty);
        }

        [Test]
        public void Validate_ProvinceWithoutPixels_IsReported()
        {
            var map = new ProvinceMap(3, 1, new[] { Red, Blue, MapColors.Sea },
                Registry(new[] { 2 }, new[] { 1 }, new int[0]));
            var report = MapValidator.Validate(map);

            Assert.That(report.ProvincesWithoutPixels, Is.EqualTo(new[] { 3 }));
        }

        [Test]
        public void Validate_UnknownColour_IsReported()
        {
            var map = new ProvinceMap(3, 1, new[] { Red, Blue, 0x123456 },
                Registry(new[] { 2 }, new[] { 1 }, new int[0]));
            var report = MapValidator.Validate(map);

            Assert.That(report.UnknownColors, Is.EqualTo(new[] { 0x123456 }));
        }

        [Test]
        public void ProvinceContacts_CountsTouchingPixelEdges()
        {
            // 2 x 2: Red Blue / Red Blue -> two Red-Blue edges; sea is ignored.
            var map = new ProvinceMap(2, 2, new[] { Red, Blue, Red, Blue },
                Registry(new[] { 2 }, new[] { 1 }, new int[0]));

            Assert.That(map.ProvinceContacts()[(1, 2)], Is.EqualTo(2));
            Assert.That(map.ProvinceContacts().Count, Is.EqualTo(1));
        }
    }
}
