using ProDAW.Core.Plugins;
using ProDAW.Plugins.Effects;
using ProDAW.Plugins.Instruments;

namespace ProDAW.Plugins;

public static class PluginRegistry
{
    public static void RegisterAll(PluginHost host)
    {
        foreach (var plugin in new IPlugin[]
        {
            new AnalogSynth(),
            new WavetableSynth(),
            new FmSynth(),
            new Sampler(),
            new DrumMachine()
        })
            host.RegisterBuiltIn(plugin);

        foreach (var effect in EffectRegistry.CreateAll())
            host.RegisterBuiltIn(effect);
    }
}
