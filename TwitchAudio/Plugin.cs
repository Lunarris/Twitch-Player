using System;
using System.Threading.Tasks;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using TwitchAudio.Windows;

namespace TwitchAudio;

public sealed class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IChatGui Chat { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;

    private const string CommandName = "/twitch";

    private readonly WindowSystem windowSystem = new("TwitchAudio");
    private readonly MainWindow mainWindow;
    private readonly SettingsWindow settingsWindow;
    private readonly ChatIntegration chatIntegration;

    public Configuration Configuration { get; }
    internal TwitchPlayer Player { get; }

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();

        Player = new TwitchPlayer(PluginInterface.AssemblyLocation.Directory!.FullName);
        Player.SetVolume(Configuration.Volume);

        mainWindow = new MainWindow(this);
        settingsWindow = new SettingsWindow(this);
        windowSystem.AddWindow(mainWindow);
        windowSystem.AddWindow(settingsWindow);

        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open the player. \"/twitch name\" plays a channel, \"/twitch stop\" stops."
        });

        PluginInterface.UiBuilder.Draw += DrawUi;
        PluginInterface.UiBuilder.OpenConfigUi += ToggleSettings;
        PluginInterface.UiBuilder.OpenMainUi += mainWindow.Toggle;

        chatIntegration = new ChatIntegration(PluginInterface, PlayFromChat);
    }

    public void Dispose()
    {
        chatIntegration.Dispose();

        PluginInterface.UiBuilder.Draw -= DrawUi;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleSettings;
        PluginInterface.UiBuilder.OpenMainUi -= mainWindow.Toggle;

        CommandManager.RemoveHandler(CommandName);
        windowSystem.RemoveAllWindows();
        Player.Dispose();
    }

    public void ToggleSettings() => settingsWindow.Toggle();

    internal async Task Play(string channel)
    {
        try
        {
            await Player.PlayAsync(channel);
        }
        catch (PlaybackException e)
        {
            await PrintError(e.Message);
        }
        catch (Exception e)
        {
            Log.Error(e, "Twitch playback failed");
            await PrintError($"Couldn't play {channel}. See /xllog for details.");
        }
    }

    private void PlayFromChat(string channel)
    {
        mainWindow.IsOpen = true;
        _ = Play(channel);
    }

    private static Task PrintError(string message)
        => Framework.RunOnFrameworkThread(() => Chat.PrintError(message, "Twitchy Player"));

    private void DrawUi()
    {
        var themeConfig = settingsWindow.Preview ?? Configuration;
        Theme.Update(themeConfig.UseTheme, themeConfig.ThemeScheme);
        windowSystem.Draw();
    }

    private void OnCommand(string command, string args)
    {
        var arg = args.Trim();

        switch(arg)
        {
            case "mute":
                Player.SetVolume(0);
                break;
            case "stop":
                Player.Stop();
                break;
            default:
                mainWindow.Toggle();
                break;
        }
    }
}
