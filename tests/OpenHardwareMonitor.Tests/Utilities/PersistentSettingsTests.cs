using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using Xunit;

namespace OpenHardwareMonitor.Tests {
  public class PersistentSettingsTests : IDisposable {
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("ohm-tests-");

    private string SettingsPath => Path.Combine(directory.FullName, "settings.config");

    [Fact]
    public void SaveAndLoadPreserveTypedValuesAndXmlSpecialCharacters() {
      PersistentSettings settings = new PersistentSettings();
      const string Key = "name <&>";
      const string Label = "Датчик \"A\" & <B>";
      Color color = Color.FromArgb(0x80, 0x11, 0x22, 0x33);
      settings.SetValue(Key, Label);
      settings.SetValue("port", 8085);
      settings.SetValue("enabled", true);
      settings.SetValue("hidden", false);
      settings.SetValue("color", color);

      CultureInfo originalCulture = CultureInfo.CurrentCulture;
      try {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
        settings.SetValue("temperature", 42.5f);
        settings.Save(SettingsPath);

        PersistentSettings reloaded = new PersistentSettings();
        reloaded.Load(SettingsPath);

        Assert.Equal(Label, reloaded.GetValue(Key, ""));
        Assert.Equal(8085, reloaded.GetValue("port", 0));
        Assert.True(reloaded.GetValue("enabled", false));
        Assert.False(reloaded.GetValue("hidden", true));
        Assert.Equal(color, reloaded.GetValue("color", Color.Empty));
        Assert.Equal("42.5", reloaded.GetValue("temperature", ""));
        Assert.Equal(42.5f, reloaded.GetValue("temperature", 0f));
      } finally {
        CultureInfo.CurrentCulture = originalCulture;
      }
    }

    [Fact]
    public void SaveReplacesExistingSettingsAndRemovesBackup() {
      PersistentSettings settings = new PersistentSettings();
      settings.SetValue("port", 8085);
      settings.SetValue("obsolete", "old");
      settings.Save(SettingsPath);
      File.Copy(SettingsPath, SettingsPath + ".backup");
      settings.SetValue("port", 9090);
      settings.Remove("obsolete");

      settings.Save(SettingsPath);

      PersistentSettings reloaded = new PersistentSettings();
      reloaded.Load(SettingsPath);
      Assert.Equal(9090, reloaded.GetValue("port", 0));
      Assert.False(reloaded.Contains("obsolete"));
      Assert.False(File.Exists(SettingsPath + ".backup"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LoadRecoversBackupWhenPrimaryIsUnreadableOrMissing(bool corruptPrimary) {
      PersistentSettings backup = new PersistentSettings();
      backup.SetValue("port", 8085);
      backup.Save(SettingsPath + ".backup");
      if (corruptPrimary)
        File.WriteAllText(SettingsPath, "<configuration>");

      PersistentSettings reloaded = new PersistentSettings();
      reloaded.Load(SettingsPath);

      Assert.Equal(8085, reloaded.GetValue("port", 0));
      Assert.False(File.Exists(SettingsPath));
    }

    [Fact]
    public void LoadKeepsExistingValuesWhenBothFilesAreUnreadable() {
      File.WriteAllText(SettingsPath, "invalid XML");
      File.WriteAllText(SettingsPath + ".backup", "invalid backup");
      PersistentSettings settings = new PersistentSettings();
      settings.SetValue("port", 8085);

      settings.Load(SettingsPath);

      Assert.Equal(8085, settings.GetValue("port", 0));
      Assert.False(File.Exists(SettingsPath));
      Assert.False(File.Exists(SettingsPath + ".backup"));
    }

    [Fact]
    public void LoadReadsOnlyCompleteEntriesInTheTopLevelAppSettings() {
      File.WriteAllText(SettingsPath, """
        <configuration>
          <appSettings>
            <add key="valid" value="value" />
            <add key="empty" value="" />
            <add key="noValue" />
            <add value="no key" />
            <other key="wrongElement" value="ignore" />
          </appSettings>
          <other>
            <appSettings><add key="nested" value="ignore" /></appSettings>
          </other>
        </configuration>
        """);
      PersistentSettings settings = new PersistentSettings();

      settings.Load(SettingsPath);

      Assert.Equal("value", settings.GetValue("valid", ""));
      Assert.Equal("", settings.GetValue("empty", "fallback"));
      Assert.False(settings.Contains("noValue"));
      Assert.False(settings.Contains("wrongElement"));
      Assert.False(settings.Contains("nested"));
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("invalid")]
    public void TypedGettersReturnFallbacksForMissingOrUnparseableValues(string key) {
      PersistentSettings settings = new PersistentSettings();
      settings.SetValue("invalid", "not a value");

      Assert.Equal(8085, settings.GetValue(key, 8085));
      Assert.Equal(1.25f, settings.GetValue(key, 1.25f));
      Assert.Equal(Color.Black, settings.GetValue(key, Color.Black));
      Assert.True(settings.GetValue("missing", true));
      Assert.Equal("fallback", settings.GetValue("missing", "fallback"));
    }

    public void Dispose() => directory.Delete(recursive: true);
  }
}
