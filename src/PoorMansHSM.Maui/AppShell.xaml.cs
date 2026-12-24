namespace PoorMansHSM.Maui;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        
        Routing.RegisterRoute(nameof(ScanCipherPage), typeof(ScanCipherPage));
        Routing.RegisterRoute(nameof(KeyPage), typeof(KeyPage));
        Routing.RegisterRoute(nameof(MessagePage), typeof(MessagePage));
        Routing.RegisterRoute(nameof(WriteMessagePage), typeof(WriteMessagePage));
        Routing.RegisterRoute(nameof(SealedMessagePage), typeof(SealedMessagePage));
        Routing.RegisterRoute(nameof(SettingsPage), typeof(SettingsPage));
    }
}
