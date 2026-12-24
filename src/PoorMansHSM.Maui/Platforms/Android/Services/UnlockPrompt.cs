using Android.App;
using Android.Content;
using AndroidX.Biometric;
using AndroidX.Core.Content;
using AndroidX.Fragment.App;
using Java.Lang;
using Javax.Crypto;

namespace PoorMansHSM.Maui.Platforms.Android.Services;

/// <summary>
/// Asks the user to unlock with fingerprint, face or screen lock
/// </summary>
internal static class UnlockPrompt
{
    /// <summary>
    /// True if the phone has a PIN, pattern or password
    /// </summary>
    public static bool HasScreenLock =>
        ((KeyguardManager)Platform.AppContext.GetSystemService(Context.KeyguardService)!).IsDeviceSecure;

    /// <summary>
    /// True while Android asks the user to unlock
    /// </summary>
    public static bool IsShowing { get; private set; }

    /// <summary>
    /// Completes when the user has unlocked
    /// </summary>
    /// <param name="cipher">Cipher that the unlock authorizes, or null to unlock for a short time. Requires Android 11.</param>
    /// <exception cref="OperationCanceledException">The user dismissed the prompt</exception>
    public static Task ShowAsync(string title, string? subtitle, Cipher? cipher) => MainThread.InvokeOnMainThreadAsync(async () =>
    {
        if (Platform.CurrentActivity is not FragmentActivity activity)
            throw new InvalidOperationException("The app must be open to unlock a key");

        // Android would ignore the request without telling
        if (activity.SupportFragmentManager.IsStateSaved)
            throw new OperationCanceledException();

        // Strong biometrics can't be combined with the screen lock before Android 11
        var biometric = OperatingSystem.IsAndroidVersionAtLeast(30)
            ? BiometricManager.Authenticators.BiometricStrong
            : BiometricManager.Authenticators.BiometricWeak;

        var info = new BiometricPrompt.PromptInfo.Builder()
            .SetTitle(title)
            .SetSubtitle(subtitle)
            .SetAllowedAuthenticators(biometric | BiometricManager.Authenticators.DeviceCredential)
            .Build();

        var callback = new Callback();
        var prompt = new BiometricPrompt(activity, ContextCompat.GetMainExecutor(activity)!, callback);
        IsShowing = true;
        try
        {
            if (cipher != null)
                prompt.Authenticate(info, new BiometricPrompt.CryptoObject(cipher));
            else
                prompt.Authenticate(info);

            await callback.Result;
        }
        finally
        {
            IsShowing = false;
        }
    });

    private sealed class Callback : BiometricPrompt.AuthenticationCallback
    {
        private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Result => _completion.Task;

        public override void OnAuthenticationSucceeded(BiometricPrompt.AuthenticationResult result) =>
            _completion.TrySetResult();

        public override void OnAuthenticationError(int errorCode, ICharSequence errString)
        {
            if (errorCode is BiometricPrompt.ErrorUserCanceled or BiometricPrompt.ErrorNegativeButton or BiometricPrompt.ErrorCanceled)
                _completion.TrySetCanceled();
            else
                _completion.TrySetException(new InvalidOperationException(errString.ToString()));
        }
    }
}
