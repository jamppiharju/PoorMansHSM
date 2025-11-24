namespace PoorMansHSM.Maui;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        
        Routing.RegisterRoute(nameof(ScanCipherPage), typeof(ScanCipherPage));
    }
}
