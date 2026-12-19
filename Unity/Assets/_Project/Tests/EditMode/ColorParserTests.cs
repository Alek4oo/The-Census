using System;
using Census.Core.Data;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class ColorParserTests
    {
        [TestCase("#BBF26D", 0xBBF26D)]
        [TestCase("#bbf26d", 0xBBF26D)]
        [TestCase("BBF26D", 0xBBF26D)]
        [TestCase("#000000", 0x000000)]
        [TestCase("#FFFFFF", 0xFFFFFF)]
        public void Parse_ValidColour_ReturnsRgbNumber(string text, int expected)
        {
            Assert.That(ColorParser.Parse(text), Is.EqualTo(expected));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("#BBF26")]
        [TestCase("#BBF26D00")]
        [TestCase("#GGGGGG")]
        [TestCase("red")]
        public void Parse_InvalidColour_Throws(string text)
        {
            Assert.Throws<FormatException>(() => ColorParser.Parse(text));
        }
    }
}
