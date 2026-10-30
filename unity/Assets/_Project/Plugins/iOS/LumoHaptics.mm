// Haptic taps for Lumo.Game.Fx.Haptics (docs/08 "Haptik"). 0 tick, 1 lamp lit, 2 level solved.
#import <UIKit/UIKit.h>

extern "C" void LumoHaptic(int kind)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (kind == 2)
        {
            UINotificationFeedbackGenerator *g = [[UINotificationFeedbackGenerator alloc] init];
            [g notificationOccurred:UINotificationFeedbackTypeSuccess];
            return;
        }
        UIImpactFeedbackGenerator *g = [[UIImpactFeedbackGenerator alloc]
            initWithStyle:(kind == 0 ? UIImpactFeedbackStyleLight : UIImpactFeedbackStyleMedium)];
        [g impactOccurred];
    });
}
