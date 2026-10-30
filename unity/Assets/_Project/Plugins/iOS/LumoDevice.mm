// The player's Dynamic Type size for Lumo.Game.Fx.DeviceText (docs/08): 1 at the default size, more when larger.
#import <UIKit/UIKit.h>

extern "C" float LumoFontScale()
{
    return (float)[[UIFontMetrics defaultMetrics] scaledValueForValue:1.0];
}
