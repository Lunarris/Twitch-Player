using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace TwitchAudio;

public enum PlayerState
{
    Stopped,
    Connecting,
    Playing,
    Ended,
}

internal sealed class TwitchPlayer(string directory) : IDisposable
{
    private readonly TwitchStream stream = new();
    private readonly object gate = new();
    private Mpv? mpv;
    private int request;
    private int volume = 100;
    private bool disposed;

    public PlayerState State { get; private set; }
    public string Channel { get; private set; } = "";

    public async Task PlayAsync(string channel)
    {
        var login = TwitchStream.NormalizeChannel(channel);
        if (!File.Exists(Path.Combine(directory, Mpv.FileName)))
            throw new PlaybackException($"{Mpv.FileName} is missing from the plugin folder.");

        int id;
        lock (gate)
        {
            if (disposed)
                return;

            id = ++request;
            mpv?.Stop();
            Channel = login;
            State = PlayerState.Connecting;
        }

        try
        {
            var url = await Task.Run(() => stream.GetAudioUrlAsync(login)).ConfigureAwait(false);
            lock (gate)
            {
                if (id != request)
                    return;

                mpv ??= new Mpv(directory);
                mpv.DrainEnded();
                mpv.SetVolume(volume);
                mpv.Load(url);
                State = PlayerState.Playing;
            }
        }
        catch
        {
            lock (gate)
            {
                if (id != request)
                    return;

                State = PlayerState.Stopped;
            }

            throw;
        }
    }

    public void Stop()
    {
        lock (gate)
        {
            request++;
            State = PlayerState.Stopped;
            mpv?.Stop();
        }
    }

    public void Clear()
    {
        lock (gate)
        {
            Stop();
            Channel = "";
        }
    }

    public void SetVolume(int value)
    {
        lock (gate)
        {
            volume = Math.Clamp(value, 0, 100);
            mpv?.SetVolume(volume);
        }
    }

    public void Poll()
    {
        if (!Monitor.TryEnter(gate))
            return;

        try
        {
            if (mpv != null && mpv.DrainEnded() && State == PlayerState.Playing)
                State = PlayerState.Ended;
        }
        finally
        {
            Monitor.Exit(gate);
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            disposed = true;
            request++;
            State = PlayerState.Stopped;
            mpv?.Dispose();
            mpv = null;
        }

        stream.Dispose();
    }
}
