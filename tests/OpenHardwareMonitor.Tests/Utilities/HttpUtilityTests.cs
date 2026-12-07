using System;
using OpenHardwareMonitor.Utilities;
using Xunit;

namespace OpenHardwareMonitor.Tests {
  public class HttpUtilityTests {
    [Theory]
    [InlineData("", "")]
    [InlineData("a b+c&d=é/?", "a%20b%2Bc%26d%3D%C3%A9%2F%3F")]
    public void EncodesTextForAUrlParameter(string input, string expected) {
      Assert.Equal(expected, HttpUtility.UrlEncode(input));
    }

    [Theory]
    [InlineData(32764)]
    [InlineData(32765)]
    [InlineData(32766)]
    [InlineData(65531)]
    public void EncodesLongValuesWithoutDroppingCharacters(int length) {
      string input = new string('&', length - 1) + "é";

      Assert.Equal(Uri.EscapeDataString(input), HttpUtility.UrlEncode(input));
    }
  }
}
