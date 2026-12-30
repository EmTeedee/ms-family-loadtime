using System;
using System.IO.Pipes;
using UnityEngine;

// Tells the service "the main menu is up". It holds no secrets and reports no values.
[KSPAddon(KSPAddon.Startup.MainMenu, true)]
public class LoadSignal : MonoBehaviour
{
    void Start()
    {
        try
        {
            using (var pipe = new NamedPipeClientStream(".", "gameload", PipeDirection.InOut))
            {
                pipe.Connect(2000);
                pipe.WriteByte((byte)'S'); // startup finished
                pipe.ReadByte(); // stay connected until the service has checked us
            }
        }
        catch (Exception e) { Debug.Log("[LoadSignal] " + e.Message); }
    }
}
