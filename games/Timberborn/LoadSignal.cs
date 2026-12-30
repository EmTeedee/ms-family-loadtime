using System;
using System.IO.Pipes;
using Bindito.Core;
using Timberborn.GameSceneLoading;
using Timberborn.SceneLoading;
using Timberborn.SingletonSystem;
using UnityEngine;

[Context("MainMenu")]
internal class LoadSignalConfigurator : Configurator
{
    protected override void Configure()
    {
        Bind<LoadSignal>().AsSingleton();
    }
}

// Tells the service when the game has started, and when a savegame or new scenario starts and
// finishes loading. It holds no secrets and reports no values.
internal class LoadSignal : IPostLoadableSingleton
{
    // The loading screen outlives all scenes, so subscribing once is enough
    private static bool started;
    private static ISceneLoader sceneLoader;
    private static NamedPipeClientStream savegame;

    private readonly LoadingScreen loadingScreen;
    private readonly ISceneLoader loader;

    public LoadSignal(LoadingScreen loadingScreen, ISceneLoader loader)
    {
        this.loadingScreen = loadingScreen;
        this.loader = loader;
    }

    public void PostLoad()
    {
        if (started) return;
        started = true;
        sceneLoader = loader;
        loadingScreen.LoadingScreenEnabled += LoadingStarted;
        loadingScreen.LoadingScreenDisabled += LoadingFinished;
        try
        {
            using (var pipe = Connect())
            {
                pipe.WriteByte((byte)'S'); // startup finished
                pipe.ReadByte(); // stay connected until the service has checked us
            }
        }
        catch (Exception e) { Debug.Log("[LoadSignal] " + e.Message); }
    }

    private static void LoadingStarted(object sender, EventArgs args)
    {
        // Only loading into a game counts, not going back to a menu
        GameSceneParameters game;
        if (!sceneLoader.HasAnySceneParameters() || !sceneLoader.TryGetSceneParameters(out game)) return;
        try
        {
            savegame = Connect();
            savegame.WriteByte((byte)'L');
        }
        catch (Exception e) { Debug.Log("[LoadSignal] " + e.Message); }
    }

    private static void LoadingFinished(object sender, EventArgs args)
    {
        if (savegame == null) return;
        try
        {
            savegame.WriteByte((byte)'E');
            savegame.Dispose();
        }
        catch (Exception e) { Debug.Log("[LoadSignal] " + e.Message); }
        savegame = null;
    }

    private static NamedPipeClientStream Connect()
    {
        var pipe = new NamedPipeClientStream(".", "gameload", PipeDirection.InOut);
        pipe.Connect(2000);
        return pipe;
    }
}
