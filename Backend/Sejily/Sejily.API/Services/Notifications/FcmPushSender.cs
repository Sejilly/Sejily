using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Sejily.API.Services.Notifications;

/// <summary>
/// Sends a push notification to one phone through Firebase Cloud Messaging (FCM).
/// It connects to Firebase with the service-account JSON, given either as a file path in the
/// configuration key "Firebase:ServiceAccountPath" or as the JSON text in "Firebase:ServiceAccountJson"
/// (both kept in user-secrets or environment variables, never committed to git).
/// Program.cs uses this class only when one of them is available; otherwise it uses NullPushSender.
/// </summary>
public class FcmPushSender : IPushSender
{
    /// <summary>Configuration key holding the service-account JSON path.</summary>
    public const string ConfigKey = "Firebase:ServiceAccountPath";

    /// <summary>
    /// Configuration key holding the service-account JSON text itself. Use it on hosts that cannot
    /// keep a file (the value is a secret, so only user-secrets or environment variables).
    /// </summary>
    public const string JsonConfigKey = "Firebase:ServiceAccountJson";

    /// <summary>Optional: the Android notification channel the Flutter app created for these pushes.</summary>
    public const string AndroidChannelKey = "Firebase:AndroidChannelId";

    /// <summary>Optional: the https page the browser opens when the user clicks a web push.</summary>
    public const string WebLinkKey = "Firebase:WebPushLink";

    private const string AppName = "SejilyPush";

    private readonly ILogger<FcmPushSender> _logger;
    private readonly string? _androidChannelId;
    private readonly string? _webLink;

    // Firebase allows only one app per name in the whole process, so the first sender creates it
    // and every later sender reuses it.
    private static readonly object InitLock = new();
   private static FirebaseApp? _app;

    public FcmPushSender(IConfiguration configuration, ILogger<FcmPushSender> logger)
    {
        _logger = logger;
        _androidChannelId = NullIfBlank(configuration[AndroidChannelKey]);
        _webLink = NullIfBlank(configuration[WebLinkKey]);

        if (!IsConfigured(configuration))
        {
            throw new InvalidOperationException(
                $"Neither {JsonConfigKey} nor {ConfigKey} is configured; use NullPushSender instead.");
        }

        EnsureAppInitialized(configuration);
    }

    /// <summary>
    /// True when Firebase credentials are available: the JSON text is set, or the path points to a file.
    /// Program.cs uses this to choose between this sender and NullPushSender.
    /// </summary>
    public static bool IsConfigured(IConfiguration configuration)
    {
        if (!string.IsNullOrWhiteSpace(configuration[JsonConfigKey]))
        {
            return true;
        }

        var path = configuration[ConfigKey];
        return !string.IsNullOrWhiteSpace(path) && File.Exists(path);
    }

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public async Task<PushSendResult> SendAsync(
        string deviceToken, string title, string body,
        IReadOnlyDictionary<string, string> data,
        CancellationToken cancellationToken = default)
    {
        var message = new Message
        {
            Token = deviceToken,
            Notification = new Notification { Title = title, Body = body },
            // Extra key/value data sent with the push. The mobile app reads "requestId" from here to open
            // the right request page when the user taps the notification.
            Data = new Dictionary<string, string>(data),
            // High priority so Android shows the push right away, even when the phone is idle and the
            // app is closed. The channel is only set when it is configured, so the app's default is
            // used otherwise.
            Android = new AndroidConfig
            {
                Priority = Priority.High,
                Notification = _androidChannelId == null
                    ? null
                    : new AndroidNotification { ChannelId = _androidChannelId }
            },
            // For browsers. "Urgency: high" asks the push service to deliver now instead of waiting
            // (a normal push can be held back while the browser or device is idle), and "TTL" keeps
            // the push for one day if the browser is offline. Clicking the push opens the link, if
            // one is set (Firebase accepts only https links).
            Webpush = new WebpushConfig
            {
                Headers = new Dictionary<string, string>
                {
                    ["Urgency"] = "high",
                    ["TTL"] = "86400"
                },
                FcmOptions = _webLink == null
                    ? null
                    : new WebpushFcmOptions { Link = _webLink }
            }
        };

        try
        {
            // Use the app we created by name. FirebaseMessaging.DefaultInstance would look for an unnamed
            // default app, which we never create.
            await FirebaseMessaging.GetMessaging(_app!).SendAsync(message, cancellationToken);
            return PushSendResult.Sent;
        }
        catch (FirebaseMessagingException ex)
        {
            var result = Map(ex.MessagingErrorCode);

            if (result == PushSendResult.InvalidToken)
            {
                _logger.LogInformation(
                    "FCM rejected the token (…{TokenTail}, {ErrorCode}); the dispatcher will delete it.",
                    deviceToken.Length > 8 ? deviceToken[^8..] : deviceToken,
                    ex.MessagingErrorCode);
            }
            else
            {
                // A temporary problem (Firebase outage, quota...). Keep the token and only log it;
                // the notification is still available through the REST API.
                _logger.LogWarning(ex,
                    "FCM send failed ({ErrorCode}); keeping the token.",
                    ex.MessagingErrorCode);
            }

            return result;
        }
    }

    /// <summary>
    /// Decides what to do with a token after Firebase rejects it.
    /// Only "Unregistered" (for example the app was uninstalled) means the token is dead and should be
    /// deleted. "InvalidArgument" is NOT treated that way, because it can also mean our message was
    /// malformed, and we must not delete healthy tokens because of that.
    /// Internal so tests can call it without contacting Firebase.
    /// </summary>
    internal static PushSendResult Map(MessagingErrorCode? errorCode) => errorCode switch
    {
        MessagingErrorCode.Unregistered => PushSendResult.InvalidToken,
        _ => PushSendResult.Failed
    };

    private static void EnsureAppInitialized(IConfiguration configuration)
    {
        if (_app != null)
        {
            return;
        }

        lock (InitLock)
        {
            if (_app != null)
            {
                return;
            }

            // The JSON text wins over the file path when both are set.
            var json = configuration[JsonConfigKey];
            var credential = !string.IsNullOrWhiteSpace(json)
                ? GoogleCredential.FromJson(json)
                : GoogleCredential.FromFile(configuration[ConfigKey]!);

            _app = FirebaseApp.Create(new AppOptions { Credential = credential }, AppName);
        }
    }
}
