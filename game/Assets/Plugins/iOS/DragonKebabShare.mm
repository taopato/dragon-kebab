// System share sheet for the "Share" button in Settings (StoreLinks.Share).
#import <UIKit/UIKit.h>

extern UIViewController *UnityGetGLViewController();

extern "C" void DK_ShareText(const char *text)
{
    if (text == NULL) return;
    NSString *message = [NSString stringWithUTF8String:text];
    UIViewController *host = UnityGetGLViewController();
    if (message == nil || host == nil || host.presentedViewController != nil) return;
    UIActivityViewController *sheet = [[UIActivityViewController alloc] initWithActivityItems:@[message]
                                                                        applicationActivities:nil];
    // iPad shows the sheet as a popover and needs a source.
    sheet.popoverPresentationController.sourceView = host.view;
    sheet.popoverPresentationController.sourceRect = CGRectMake(CGRectGetMidX(host.view.bounds), CGRectGetMidY(host.view.bounds), 1, 1);
    sheet.popoverPresentationController.permittedArrowDirections = 0;
    [host presentViewController:sheet animated:YES completion:nil];
}
