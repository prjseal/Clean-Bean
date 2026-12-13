using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace CleanBean.Core.Persistence;

// Clean Bean's own tables. They live in the same database as Umbraco (SQLite
// here) and are created by the migration plan in Migrations/. Each class is
// both the table definition (Create.Table<T>() reads these attributes) and
// the row type NPoco reads and writes.

/// <summary>A message sent through the Contact page's form.</summary>
[TableName(TableName)]
[PrimaryKey("id", AutoIncrement = true)]
[ExplicitColumns]
public class ContactSubmissionDto
{
    public const string TableName = "cleanBeanContactSubmission";

    [Column("id")]
    [PrimaryKeyColumn(AutoIncrement = true)]
    public int Id { get; set; }

    [Column("name")]
    [Length(200)]
    public string Name { get; set; } = string.Empty;

    [Column("email")]
    [Length(254)]
    public string Email { get; set; } = string.Empty;

    [Column("message")]
    [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
    public string Message { get; set; } = string.Empty;

    [Column("createdUtc")]
    public DateTime CreatedUtc { get; set; }
}

/// <summary>
/// An order a member placed from the Place Order page. The drink details are
/// a snapshot of their saved usual at the time, so later edits to the usual
/// (or the menu) don't rewrite order history.
/// </summary>
[TableName(TableName)]
[PrimaryKey("id", AutoIncrement = true)]
[ExplicitColumns]
public class OrderDto
{
    public const string TableName = "cleanBeanOrder";

    [Column("id")]
    [PrimaryKeyColumn(AutoIncrement = true)]
    public int Id { get; set; }

    [Column("memberKey")]
    [Index(IndexTypes.NonClustered, Name = "IX_cleanBeanOrder_memberKey")]
    public Guid MemberKey { get; set; }

    [Column("memberName")]
    [Length(200)]
    public string MemberName { get; set; } = string.Empty;

    [Column("memberEmail")]
    [Length(254)]
    public string MemberEmail { get; set; } = string.Empty;

    [Column("drinkKey")]
    [NullSetting(NullSetting = NullSettings.Null)]
    public Guid? DrinkKey { get; set; }

    [Column("drinkName")]
    [Length(200)]
    public string DrinkName { get; set; } = string.Empty;

    [Column("milk")]
    [Length(30)]
    public string Milk { get; set; } = string.Empty;

    [Column("size")]
    [Length(30)]
    public string Size { get; set; } = string.Empty;

    [Column("extraShot")]
    public bool ExtraShot { get; set; }

    [Column("addBake")]
    public bool AddBake { get; set; }

    [Column("notes")]
    [Length(500)]
    [NullSetting(NullSetting = NullSettings.Null)]
    public string? Notes { get; set; }

    [Column("pickup")]
    [Length(30)]
    public string Pickup { get; set; } = string.Empty;

    /// <summary>One of <see cref="OrderOptions.Statuses"/>.</summary>
    [Column("status")]
    [Length(20)]
    public string Status { get; set; } = OrderOptions.Received;

    [Column("createdUtc")]
    public DateTime CreatedUtc { get; set; }

    [Column("updatedUtc")]
    public DateTime UpdatedUtc { get; set; }
}

/// <summary>
/// One message in a member's thread with the café. A thread is every
/// message with the same member key; staff replies have FromStaff set.
/// </summary>
[TableName(TableName)]
[PrimaryKey("id", AutoIncrement = true)]
[ExplicitColumns]
public class MessageDto
{
    public const string TableName = "cleanBeanMessage";

    [Column("id")]
    [PrimaryKeyColumn(AutoIncrement = true)]
    public int Id { get; set; }

    [Column("memberKey")]
    [Index(IndexTypes.NonClustered, Name = "IX_cleanBeanMessage_memberKey")]
    public Guid MemberKey { get; set; }

    [Column("fromStaff")]
    public bool FromStaff { get; set; }

    [Column("staffUserKey")]
    [NullSetting(NullSetting = NullSettings.Null)]
    public Guid? StaffUserKey { get; set; }

    [Column("staffName")]
    [Length(200)]
    [NullSetting(NullSetting = NullSettings.Null)]
    public string? StaffName { get; set; }

    [Column("body")]
    [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
    public string Body { get; set; } = string.Empty;

    [Column("createdUtc")]
    public DateTime CreatedUtc { get; set; }

    [Column("readByMemberUtc")]
    [NullSetting(NullSetting = NullSettings.Null)]
    public DateTime? ReadByMemberUtc { get; set; }

    [Column("readByStaffUtc")]
    [NullSetting(NullSetting = NullSettings.Null)]
    public DateTime? ReadByStaffUtc { get; set; }
}
