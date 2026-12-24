using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Ipc.Exceptions;

namespace TwitchAudio;

internal sealed class ChatIntegration : IDisposable
{
    private readonly Action<string> play;
    private readonly ICallGateSubscriber<string> register;
    private readonly ICallGateSubscriber<string, object?> unregister;
    private readonly ICallGateSubscriber<object?> available;
    private readonly ICallGateSubscriber<string, PlayerPayload?, ulong, Payload?, SeString?, SeString?, object?> invoke;
    private string? id;

    public ChatIntegration(IDalamudPluginInterface pluginInterface, Action<string> play)
    {
        this.play = play;
        register = pluginInterface.GetIpcSubscriber<string>("ChatTwo.Register");
        unregister = pluginInterface.GetIpcSubscriber<string, object?>("ChatTwo.Unregister");
        available = pluginInterface.GetIpcSubscriber<object?>("ChatTwo.Available");
        invoke = pluginInterface.GetIpcSubscriber<string, PlayerPayload?, ulong, Payload?, SeString?, SeString?, object?>("ChatTwo.Invoke");

        available.Subscribe(Register);
        invoke.Subscribe(DrawMenuItem);
        Register();
    }

    public void Dispose()
    {
        available.Unsubscribe(Register);
        invoke.Unsubscribe(DrawMenuItem);
        if (id == null)
            return;

        try
        {
            unregister.InvokeAction(id);
        }
        catch (IpcNotReadyError)
        {
        }

        id = null;
    }

    private void Register()
    {
        try
        {
            id = register.InvokeFunc();
        }
        catch (IpcNotReadyError)
        {
            id = null;
        }
    }

    private void DrawMenuItem(string target, PlayerPayload? sender, ulong contentId, Payload? payload, SeString? senderString, SeString? content)
    {
        if (id == null || target != id || GetUri(payload) is not { } uri || !TwitchLink.TryGetChannel(uri, out var channel))
            return;

        if (ImGui.Selectable($"Play {channel} in Twitchy Player"))
            play(channel);
    }

    private static Uri? GetUri(Payload? payload)
    {
        var type = payload?.GetType();
        return type?.Name == "UriPayload" ? type.GetProperty("Uri")?.GetValue(payload) as Uri : null;
    }
}
