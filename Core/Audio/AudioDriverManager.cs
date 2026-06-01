using NAudio.CoreAudioApi;
using NAudio.Wave;
using ProDAW.Core.Models;

namespace ProDAW.Core.Audio;

public sealed class AudioDriverManager
{
    public IReadOnlyList<string> GetOutputDevices(AudioDriverType driver)
    {
        return driver switch
        {
            AudioDriverType.Wasapi => EnumerateWasapi(),
            AudioDriverType.DirectSound => EnumerateWasapi(),
            _ => ["Default ASIO Device"]
        };
    }

    private static List<string> EnumerateWasapi()
    {
        var list = new List<string>();
        var enumerator = new MMDeviceEnumerator();
        foreach (var device in enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
            list.Add(device.FriendlyName);
        return list;
    }
}
