#import <UIKit/UIKit.h>

extern "C" void DragonKebabLightImpact()
{
    static UIImpactFeedbackGenerator *generator = nil;
    if (generator == nil)
        generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
    [generator impactOccurred];
}
