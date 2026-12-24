using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

namespace TwitchAudio.Windows;

public sealed class MainWindow : ThemedWindow
{
    private const float ContentWidth = 270f;

    private readonly Plugin plugin;

    public MainWindow(Plugin plugin) : base("Twitchy Player###twitchaudio-main")
    {
        Flags = ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;

        TitleBarButtons.Add(new TitleBarButton
        {
            Icon = FontAwesomeIcon.Cog,
            IconOffset = new Vector2(2, 1),
            Click = _ => plugin.ToggleSettings(),
            ShowTooltip = () => ImGui.SetTooltip("Settings"),
        });

        this.plugin = plugin;
    }

    public override void Draw()
    {
        plugin.Player.Poll();

        var width = ContentWidth * ImGuiHelpers.GlobalScale;
        DrawNowPlaying(width);
        ImGui.Spacing();
        DrawVolume(width);
        ImGui.Spacing();
        DrawChannelBox(width);
    }

    private void DrawNowPlaying(float width)
    {
        var player = plugin.Player;
        var active = player.State is PlayerState.Connecting or PlayerState.Playing;
        var channel = player.Channel.Length > 0 ? player.Channel : plugin.Configuration.Channel.Trim();
        var size = ImGui.GetTextLineHeight() * 2 + ImGui.GetStyle().ItemSpacing.Y;
        var clearSize = ImGui.GetFrameHeight();
        var start = ImGui.GetCursorPosX();
        var corner = ImGui.GetCursorScreenPos();
        var textEnd = corner + new Vector2(width - clearSize - ImGui.GetStyle().ItemSpacing.X, size);

        using (ImRaii.PushStyle(ImGuiStyleVar.FrameRounding, size / 2))
        using (ImRaii.PushStyle(ImGuiStyleVar.FramePadding, Vector2.Zero))
        using (ImRaii.Disabled(!active && channel.Length == 0))
        {
            var icon = active ? FontAwesomeIcon.Stop : FontAwesomeIcon.Play;
            if (Widgets.IconButton(icon, "playstop", active ? "Stop" : "Play", new Vector2(size)))
            {
                if (active)
                    player.Stop();
                else
                    Play(channel);
            }
        }

        ImGui.SameLine();
        using (ImRaii.Group())
        {
            ImGui.PushClipRect(corner, textEnd, true);
            ImGui.TextUnformatted(channel.Length > 0 ? channel : "No channel");
            ImGui.PopClipRect();
            DrawStatus(player.State);
        }

        if (channel.Length == 0)
            return;

        ImGui.SameLine(start + width - clearSize);
        using (ImRaii.PushStyle(ImGuiStyleVar.FramePadding, Vector2.Zero))
        using (ImRaii.PushColor(ImGuiCol.Button, Vector4.Zero))
            if (Widgets.IconButton(FontAwesomeIcon.Times, "clear", active ? "Stop and clear" : "Clear", new Vector2(clearSize)))
                Clear();
    }

    private static void DrawStatus(PlayerState state)
    {
        var colors = ImGui.GetStyle().Colors;
        var line = ImGui.GetTextLineHeight();
        var radius = line * 0.22f;
        var color = colors[(int)(state == PlayerState.Playing ? ImGuiCol.CheckMark : ImGuiCol.TextDisabled)];

        var center = ImGui.GetCursorScreenPos() + new Vector2(radius, line / 2);
        ImGui.GetWindowDrawList().AddCircleFilled(center, radius, ImGui.GetColorU32(color));
        ImGui.Dummy(new Vector2(radius * 2, line));
        ImGui.SameLine();

        using (ImRaii.PushColor(ImGuiCol.Text, colors[(int)ImGuiCol.TextDisabled]))
            ImGui.TextUnformatted(state switch
            {
                PlayerState.Connecting => "Connecting...",
                PlayerState.Playing => "Playing",
                PlayerState.Ended => "Stream ended",
                _ => "Stopped",
            });
    }

    private void DrawVolume(float width)
    {
        var config = plugin.Configuration;
        var volume = config.Volume;
        var icon = volume == 0 ? FontAwesomeIcon.VolumeOff : volume < 50 ? FontAwesomeIcon.VolumeDown : FontAwesomeIcon.VolumeUp;
        var iconWidth = ImGui.GetTextLineHeight() * 1.5f;
        var start = ImGui.GetCursorPosX();

        using var padding = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(ImGui.GetStyle().FramePadding.X, 1f * ImGuiHelpers.GlobalScale));

        ImGui.AlignTextToFramePadding();
        using (ImRaii.PushFont(UiBuilder.IconFont))
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetStyle().Colors[(int)ImGuiCol.TextDisabled]))
            ImGui.TextUnformatted(icon.ToIconString());

        ImGui.SameLine(start + iconWidth);
        ImGui.SetNextItemWidth(width - iconWidth);
        if (ImGui.SliderInt("##volume", ref volume, 0, 100, "%d%%", ImGuiSliderFlags.AlwaysClamp))
        {
            config.Volume = volume;
            plugin.Player.SetVolume(volume);
        }

        if (ImGui.IsItemDeactivatedAfterEdit())
            config.Save();
    }

    private void DrawChannelBox(float width)
    {
        var config = plugin.Configuration;
        var channel = config.Channel;
        var button = ImGui.GetFrameHeight();

        ImGui.SetNextItemWidth(width - button - ImGui.GetStyle().ItemInnerSpacing.X);
        if (ImGui.InputTextWithHint("##channel", "Channel name", ref channel, 26))
            config.Channel = channel;

        var play = ImGui.IsItemDeactivated()
            && (ImGui.IsKeyPressed(ImGuiKey.Enter) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter));

        ImGui.SameLine(0, ImGui.GetStyle().ItemInnerSpacing.X);
        using (ImRaii.PushStyle(ImGuiStyleVar.FramePadding, Vector2.Zero))
        using (ImRaii.Disabled(string.IsNullOrWhiteSpace(channel)))
            play |= Widgets.IconButton(FontAwesomeIcon.ArrowRight, "go", "Play this channel", new Vector2(button));

        if (play && !string.IsNullOrWhiteSpace(channel))
        {
            config.Save();
            Play(channel);
        }
    }

    private void Clear()
    {
        plugin.Player.Clear();
        plugin.Configuration.Channel = "";
        plugin.Configuration.Save();
    }

    private void Play(string channel) => _ = plugin.Play(channel);
}
