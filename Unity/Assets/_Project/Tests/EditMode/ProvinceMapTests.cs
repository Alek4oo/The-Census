using System;
using Census.Core.Model;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class ProvinceMapTests
    {
        private const int Red = 0xFF0000;
        private const int Blue = 0x0000FF;

        private static readonly ProvinceRegistry Provinces = new ProvinceRegistry(new[]
        {
            new Province(1, "a", "A", Red, ResourceType.Grain, true, new[] { 2 }),
            new Province(2, "b", "B", Blue, ResourceType.Wood, false, new[] { 1 }),
        });

        // 3 x 2 map, row 0 is the bottom row:
        //   y=1: Red  Blue  Foreign
        //   y=0: Red  Sea   Blue
        private static ProvinceMap CreateMap(int unknownAt = -1, int unknownColor = 0)
        {
            var pixels = new[] { Red, MapColors.Sea, Blue, Red, Blue, MapColors.Foreign };
            if (unknownAt >= 0)
                pixels[unknownAt] = unknownColor;
            return new ProvinceMap(3, 2, pixels, Provinces);
        }

        [TestCase(0, 0, 1)]
        [TestCase(2, 0, 2)]
        [TestCase(0, 1, 1)]
        [TestCase(1, 1, 2)]
        public void ProvinceAt_ProvincePixel_ReturnsProvince(int x, int y, int expectedId)
        {
            Assert.That(CreateMap().ProvinceAt(x, y).Id, Is.EqualTo(expectedId));
        }

        [TestCase(1, 0)] // sea
        [TestCase(2, 1)] // foreign land
        public void ProvinceAt_ReservedColour_ReturnsNull(int x, int y)
        {
            Assert.That(CreateMap().ProvinceAt(x, y), Is.Null);
        }

        [TestCase(-1, 0)]
        [TestCase(3, 0)]
        [TestCase(0, 2)]
        [TestCase(0, -1)]
        public void ProvinceAt_OutsideMap_ReturnsNull(int x, int y)
        {
            Assert.That(CreateMap().ProvinceAt(x, y), Is.Null);
        }

        [Test]
        public void ColorKey_PacksRgb()
        {
            Assert.That(ProvinceMap.ColorKey(0xBB, 0xF2, 0x6D), Is.EqualTo(0xBBF26D));
        }

        [Test]
        public void UnknownColors_CleanMap_IsEmpty()
        {
            Assert.That(CreateMap().UnknownColors(), Is.Empty);
        }

        [Test]
        public void UnknownColors_StrayPixel_IsReported()
        {
            var map = CreateMap(unknownAt: 1, unknownColor: 0x7F007F); // a blended Red+Blue edge pixel
            Assert.That(map.UnknownColors(), Is.EqualTo(new[] { 0x7F007F }));
        }

        [Test]
        public void PixelCountByProvince_CountsEachProvince()
        {
            var counts = CreateMap().PixelCountByProvince();
            Assert.That(counts[1], Is.EqualTo(2));
            Assert.That(counts[2], Is.EqualTo(2));
        }

        [Test]
        public void Constructor_WrongPixelCount_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ProvinceMap(3, 2, new int[5], Provinces));
        }

        [TestCase(1, 0, MapColors.Sea)]
        [TestCase(2, 1, MapColors.Foreign)]
        [TestCase(1, 1, Blue)]
        public void ColorKeyAt_ReturnsRawColour(int x, int y, int expected)
        {
            Assert.That(CreateMap().ColorKeyAt(x, y), Is.EqualTo(expected));
        }

        [TestCase(3, 0)]
        [TestCase(0, -1)]
        public void ColorKeyAt_OutsideMap_Throws(int x, int y)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CreateMap().ColorKeyAt(x, y));
        }
    }
}
