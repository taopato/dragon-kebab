// True when the app was installed from TestFlight (its App Store receipt is a sandbox receipt).
// MonetizationConfig uses it to keep test ads in TestFlight builds.
#import <Foundation/Foundation.h>

extern "C" bool DK_IsTestFlight()
{
    NSURL *url = [[NSBundle mainBundle] appStoreReceiptURL];
    return url != nil && [[url lastPathComponent] isEqualToString:@"sandboxReceipt"];
}
