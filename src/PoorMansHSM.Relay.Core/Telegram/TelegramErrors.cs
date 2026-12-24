using System.Net.Sockets;
using TL;

namespace PoorMansHSM.Relay.Telegram;

internal static class TelegramErrors
{
    public static RelayException ToRelayException(Exception exception) =>
        exception as RelayException ?? new RelayException(Describe(exception), exception);

    /// <summary>
    /// Telegram no longer accepts the saved sign-in, for example because the user ended it in another Telegram app
    /// </summary>
    public static bool IsSignedOut(Exception exception) =>
        exception is RpcException { Code: 401 } or RpcException { Message: "AUTH_KEY_DUPLICATED" };

    public static bool IsConnectionProblem(Exception exception) =>
        exception is TimeoutException or IOException or SocketException or ObjectDisposedException or OperationCanceledException;

    private static string Describe(Exception exception) => exception switch
    {
        RpcException rpc when IsSignedOut(rpc) => "You are signed out of Telegram. Sign in again.",
        RpcException rpc => Describe(rpc),
        _ when IsConnectionProblem(exception) => "Could not reach Telegram. Check the internet connection and try again.",
        _ => $"Something went wrong: {exception.Message}"
    };

    private static string Describe(RpcException exception) => exception.Message switch
    {
        "API_ID_INVALID" or "API_ID_PUBLISHED_FLOOD" => "Telegram did not accept the API ID and API hash. Check them at my.telegram.org.",
        "PHONE_NUMBER_INVALID" => "Telegram did not accept the phone number. Include the country code, for example +46.",
        "PHONE_NUMBER_BANNED" => "Telegram has blocked this phone number.",
        "PHONE_CODE_INVALID" => "The code was wrong too many times. Start again to get a new one.",
        "PHONE_CODE_EXPIRED" => "The code is too old. Start again to get a new one.",
        "PASSWORD_HASH_INVALID" => "The password was wrong too many times. Start again.",
        "PEER_FLOOD" => "Telegram has limited who your account can write to. Wait a while and try again.",
        "USER_IS_BLOCKED" or "YOU_BLOCKED_USER" => "The message can't be sent because one of you has blocked the other.",
        "USER_PRIVACY_RESTRICTED" or "PRIVACY_PREMIUM_REQUIRED" => "This person's privacy settings don't let you write to them.",
        "FLOOD_WAIT_X" => $"Telegram asks you to wait {FormatWait(exception.X)} before you try again.",
        _ => $"Telegram answered with an error: {exception.Message}"
    };

    private static string FormatWait(int seconds) => seconds switch
    {
        < 60 => $"{seconds} seconds",
        < 2 * 60 * 60 => $"{Math.Ceiling(seconds / 60.0)} minutes",
        _ => $"{Math.Ceiling(seconds / 3600.0)} hours"
    };
}
