using Dalamud.Configuration;
using System;

namespace TwitchAudio;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 0;

    public string Channel { get; set; } = "";
    public int Volume { get; set; } = 50;

    public bool UseTheme;
    public ThemeScheme ThemeScheme = ThemeScheme.Midnight;

    public void CopySettingsFrom(Configuration other)
    {
        UseTheme = other.UseTheme;
        ThemeScheme = other.ThemeScheme;
    }

    public void Save()
    {
        Plugin.PluginInterface.SavePluginConfig(this);
    }
}

public enum ThemeScheme
{
    Midnight,
    Slate,
    Ember,
}
