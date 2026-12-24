using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;

namespace TwitchAudio.Windows.SettingsTabs;

public sealed class About : ISettingsTab
{
    public string Name => "About";

    public void Draw()
    {
        var manifest = Plugin.PluginInterface.Manifest;

        ImGui.TextUnformatted("Author:");
        ImGui.SameLine();
        ImGui.TextColored(ImGuiColors.ParsedGold, manifest.Author);

        ImGui.TextUnformatted("Version:");
        ImGui.SameLine();
        ImGui.TextColored(ImGuiColors.ParsedOrange, manifest.AssemblyVersion.ToString());

        ImGuiHelpers.ScaledDummy(10.0f);

        ImGui.TextUnformatted("Report a problem:");
        ImGui.SameLine();
        if (Widgets.IconButton(FontAwesomeIcon.ExternalLinkAlt, "githubIssues", "Open GitHub issues"))
            Dalamud.Utility.Util.OpenLink("https://github.com/Lunarris/Twitch-Player/issues");
    }
}
