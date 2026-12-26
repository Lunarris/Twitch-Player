using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using TwitchAudio.Windows.SettingsTabs;

namespace TwitchAudio.Windows;

public sealed class SettingsWindow : ColorThemedWindow
{
    private readonly Plugin plugin;
    private readonly Configuration mutable = new();
    private readonly List<ISettingsTab> tabs;
    private int currentTab;
    private bool previewing;

    public Configuration? Preview => previewing ? mutable : null;

    public SettingsWindow(Plugin plugin) : base("Twitchy Player settings###twitchaudio-settings")
    {
        Flags = ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;

        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(420, 280),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue)
        };

        RespectCloseHotkey = false;
        DisableWindowSounds = true;

        this.plugin = plugin;
        tabs = [new ThemeSettings(mutable), new About()];
    }

    public override void OnOpen()
    {
        mutable.CopySettingsFrom(plugin.Configuration);
        previewing = true;
    }

    public override void OnClose() => previewing = false;

    public override void Draw()
    {
        using (var table = ImRaii.Table("##twitchaudio-settings-table", 2))
        {
            if (table.Success)
            {
                ImGui.TableSetupColumn("tab", ImGuiTableColumnFlags.WidthFixed);
                ImGui.TableSetupColumn("settings", ImGuiTableColumnFlags.WidthStretch);

                ImGui.TableNextColumn();

                for (var i = 0; i < tabs.Count; i++)
                    if (ImGui.Selectable($"{tabs[i].Name}###tab-{i}", currentTab == i))
                        currentTab = i;

                ImGui.TableNextColumn();

                var style = ImGui.GetStyle();
                var height = ImGui.GetContentRegionAvail().Y - style.FramePadding.Y * 2 - style.ItemSpacing.Y - style.ItemInnerSpacing.Y * 2 - ImGui.CalcTextSize("A").Y;

                using var child = ImRaii.Child("##twitchaudio-settings", new Vector2(-1, height));
                if (child.Success)
                    tabs[currentTab].Draw();
            }
        }

        ImGui.Separator();

        var save = ImGui.Button("Save");

        ImGui.SameLine();

        if (ImGui.Button("Save and close"))
        {
            save = true;
            IsOpen = false;
        }

        ImGui.SameLine();

        if (ImGui.Button("Discard"))
            IsOpen = false;

        if (!save)
            return;

        plugin.Configuration.CopySettingsFrom(mutable);
        plugin.Configuration.Save();
    }
}
