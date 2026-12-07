namespace Autoredi.Tests.Fixtures;

/// <summary>
/// String keys shared by keyed fixtures, so tests and registrations cannot drift.
/// </summary>
public static class ServiceKeys
{
    public const string Email = "email";
    public const string Sms = "sms";
    public const string Push = "push";
}
