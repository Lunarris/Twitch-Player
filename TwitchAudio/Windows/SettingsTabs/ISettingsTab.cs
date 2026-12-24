namespace TwitchAudio.Windows.SettingsTabs;

public interface ISettingsTab
{
    string Name { get; }
    void Draw();
}
