// Vibración en iOS para Haptics.cs, que llama a ShokuPanHaptic con el número de HapticKind:
// 0 Light, 1 Medium y 2 Heavy son golpes; 3 Success, 4 Warning y 5 Failure son los avisos del sistema.
// Los generadores se crean la primera vez y se reusan. En teléfonos sin motor háptico no hacen nada.
#import <UIKit/UIKit.h>

static UIImpactFeedbackGenerator* shokuPanLight;
static UIImpactFeedbackGenerator* shokuPanMedium;
static UIImpactFeedbackGenerator* shokuPanHeavy;
static UINotificationFeedbackGenerator* shokuPanNotice;

static void ShokuPanHapticNow(int kind)
{
    switch (kind)
    {
        case 0:
            if (shokuPanLight == nil) shokuPanLight = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
            [shokuPanLight impactOccurred];
            break;
        case 1:
            if (shokuPanMedium == nil) shokuPanMedium = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium];
            [shokuPanMedium impactOccurred];
            break;
        case 2:
            if (shokuPanHeavy == nil) shokuPanHeavy = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleHeavy];
            [shokuPanHeavy impactOccurred];
            break;
        default:
            if (shokuPanNotice == nil) shokuPanNotice = [[UINotificationFeedbackGenerator alloc] init];
            [shokuPanNotice notificationOccurred:kind == 3 ? UINotificationFeedbackTypeSuccess
                                               : (kind == 4 ? UINotificationFeedbackTypeWarning : UINotificationFeedbackTypeError)];
            break;
    }
}

extern "C" void ShokuPanHaptic(int kind)
{
    // UIKit solo desde el hilo principal (en iOS, Unity ya corre ahí).
    if ([NSThread isMainThread]) ShokuPanHapticNow(kind);
    else dispatch_async(dispatch_get_main_queue(), ^{ ShokuPanHapticNow(kind); });
}
