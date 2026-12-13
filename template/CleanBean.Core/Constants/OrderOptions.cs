namespace CleanBean.Core;

/// <summary>
/// The choices an order can carry. The Place Order view renders its pickup
/// select from <see cref="Pickup"/>, and the controller validates against the
/// same array, so the two can't drift.
/// </summary>
public static class OrderOptions
{
    public static readonly string[] Pickup = ["As soon as possible", "7:30am", "8:00am", "12:30pm"];

    public const string Received = "Received";
    public const string Ready = "Ready";
    public const string Collected = "Collected";

    /// <summary>The order lifecycle, in order: staff move an order along it.</summary>
    public static readonly string[] Statuses = [Received, Ready, Collected];

    /// <summary>
    /// The status that follows <paramref name="status"/>, or null when there is
    /// none (Collected is the end). Orders only ever move one step forward.
    /// </summary>
    public static string? Next(string status)
    {
        int index = Array.IndexOf(Statuses, status);
        return index >= 0 && index < Statuses.Length - 1 ? Statuses[index + 1] : null;
    }
}
