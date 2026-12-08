using MiraAPI.GameOptions;
using ProjetMogus.Features.Maps.Settings;

namespace ProjetMogus.Features.Maps;

public static class MapSettingsRegistry
{
    /// <summary>
    /// Réglages propres à une carte, ou null pour une carte sans groupe de réglages
    /// (Dleks, carte ajoutée par un autre mod).
    /// </summary>
    public static IMapSettings? Find(int mapId)
    {
        return (MapNames)mapId switch
        {
            MapNames.Skeld => OptionGroupSingleton<SkeldSettings>.Instance,
            MapNames.MiraHQ => OptionGroupSingleton<MiraSettings>.Instance,
            MapNames.Polus => OptionGroupSingleton<PolusSettings>.Instance,
            MapNames.Airship => OptionGroupSingleton<AirshipSettings>.Instance,
            MapNames.Fungle => OptionGroupSingleton<FungleSettings>.Instance,
            _ => null,
        };
    }
}
