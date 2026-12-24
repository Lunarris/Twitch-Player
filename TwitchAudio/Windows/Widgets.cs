using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;

namespace TwitchAudio.Windows;

internal static class Widgets
{
    public static bool IconButton(FontAwesomeIcon icon, string id, string tooltip, Vector2 size = default)
    {
        bool clicked;
        using (ImRaii.PushFont(UiBuilder.IconFont))
            clicked = ImGui.Button($"{icon.ToIconString()}###{id}", size);

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(tooltip);

        return clicked;
    }

    public static bool OptionCheckbox(ref bool value, string label, string description)
    {
        var changed = ImGui.Checkbox(label, ref value);
        HelpText(description);
        return changed;
    }

    public static void HelpText(string text)
    {
        using (ImRaii.TextWrapPos(0.0f))
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetStyle().Colors[(int)ImGuiCol.TextDisabled]))
            ImGui.TextUnformatted(text);
    }

    public static void Header(string text)
    {
        ImGui.TextUnformatted(text);
        ImGui.Separator();
        ImGui.Spacing();
    }
}
