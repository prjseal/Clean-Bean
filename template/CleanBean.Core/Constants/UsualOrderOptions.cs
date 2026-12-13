namespace CleanBean.Core;

/// <summary>
/// The fixed option sets the usual-order form renders. The view builds its
/// selects from these and the controller validates against them, so the two
/// can't silently diverge (security review F14 — defense-in-depth, output is
/// already encoded).
/// </summary>
public static class UsualOrderOptions
{
    public static readonly string[] Milk = ["Whole", "Oat", "Almond", "None"];

    public static readonly string[] Size = ["Regular", "Large"];
}
