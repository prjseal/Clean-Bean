namespace CleanBean.Membership.Models;

/// <summary>Binds the Place Order page's form: the order-time choices only (the drink comes from the saved usual).</summary>
public class OrderFormModel
{
    public string Pickup { get; set; } = string.Empty;
}
