using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace TwitchAudio.Windows.SettingsTabs;

public sealed class ThemeSettings(Configuration mutable) : ISettingsTab
{
    public string Name => "Theme";

    public void Draw()
    {
        using var wrap = ImRaii.TextWrapPos(0.0f);

        Widgets.Header("Built-in theme");

        Widgets.OptionCheckbox(ref mutable.UseTheme, "Use built-in theme",
            "Color the player windows with one of the color schemes from Chat 3. While this is off, they use your Dalamud style.");
        ImGui.Spacing();

        using (ImRaii.Disabled(!mutable.UseTheme))
        using (var combo = ImRaii.Combo("Color scheme", Theme.SchemeName(mutable.ThemeScheme)))
        {
            if (combo)
            {
                foreach (var scheme in Enum.GetValues<ThemeScheme>())
                    if (ImGui.Selectable(Theme.SchemeName(scheme), mutable.ThemeScheme == scheme))
                        mutable.ThemeScheme = scheme;
            }
        }
    }
}
