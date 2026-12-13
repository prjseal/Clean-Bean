using CleanBean.Core.Persistence;
using NPoco;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Extensions;

namespace CleanBean.Core.Services;

// Small services over Clean Bean's own tables. Each call opens an Umbraco
// scope (a unit of work on Umbraco's own database connection and
// transaction) and completes it when it writes. Every member-facing method
// takes the member's key and only ever touches that member's rows.

public class ContactService
{
    private readonly IScopeProvider _scopeProvider;

    public ContactService(IScopeProvider scopeProvider) => _scopeProvider = scopeProvider;

    public ContactSubmissionDto Add(string name, string email, string message)
    {
        var row = new ContactSubmissionDto
        {
            Name = name,
            Email = email,
            Message = message,
            CreatedUtc = DateTime.UtcNow,
        };

        using IScope scope = _scopeProvider.CreateScope();
        scope.Database.Insert(row);
        scope.Complete();
        return row;
    }
}

public class OrderService
{
    private readonly IScopeProvider _scopeProvider;

    public OrderService(IScopeProvider scopeProvider) => _scopeProvider = scopeProvider;

    public OrderDto Place(OrderDto order)
    {
        order.Status = OrderOptions.Received;
        order.CreatedUtc = order.UpdatedUtc = DateTime.UtcNow;

        using IScope scope = _scopeProvider.CreateScope();
        scope.Database.Insert(order);
        scope.Complete();
        return order;
    }

    /// <summary>A member's own orders, newest first.</summary>
    public IReadOnlyList<OrderDto> ForMember(Guid memberKey, int take)
    {
        using IScope scope = _scopeProvider.CreateScope(autoComplete: true);
        Sql<ISqlContext> sql = scope.SqlContext.Sql()
            .Select<OrderDto>()
            .From<OrderDto>()
            .Where<OrderDto>(x => x.MemberKey == memberKey)
            .OrderByDescending<OrderDto>(x => x.Id);
        return scope.Database.Fetch<OrderDto>(sql).Take(take).ToList();
    }

    /// <summary>Every order, newest first, optionally only those with one status (staff side).</summary>
    public IReadOnlyList<OrderDto> All(string? status, int take)
    {
        using IScope scope = _scopeProvider.CreateScope(autoComplete: true);
        Sql<ISqlContext> sql = scope.SqlContext.Sql().Select<OrderDto>().From<OrderDto>();
        if (!string.IsNullOrEmpty(status))
        {
            sql = sql.Where<OrderDto>(x => x.Status == status);
        }

        return scope.Database.Fetch<OrderDto>(sql.OrderByDescending<OrderDto>(x => x.Id)).Take(take).ToList();
    }

    /// <summary>Deletes every order a member placed (their account was closed).</summary>
    public int DeleteForMember(Guid memberKey)
    {
        using IScope scope = _scopeProvider.CreateScope();
        int deleted = scope.Database.Delete<OrderDto>(scope.SqlContext.Sql().Where<OrderDto>(x => x.MemberKey == memberKey));
        scope.Complete();
        return deleted;
    }

    /// <summary>Moves an order to a new status. Returns null if there's no such order.</summary>
    /// <summary>
    /// Moves an order to <paramref name="status"/>, which must be the next step
    /// after its current one (Received → Ready → Collected). Returns the result
    /// and the order (null when no order has that id).
    /// </summary>
    public (StatusChange Result, OrderDto? Order) SetStatus(int id, string status)
    {
        using IScope scope = _scopeProvider.CreateScope();
        OrderDto? order = scope.Database.SingleOrDefaultById<OrderDto>(id);
        if (order is null)
        {
            return (StatusChange.NotFound, null);
        }

        if (OrderOptions.Next(order.Status) != status)
        {
            return (StatusChange.NotNextStep, order);
        }

        order.Status = status;
        order.UpdatedUtc = DateTime.UtcNow;
        scope.Database.Update(order);
        scope.Complete();
        return (StatusChange.Changed, order);
    }
}

/// <summary>What <see cref="OrderService.SetStatus"/> did.</summary>
public enum StatusChange
{
    Changed,
    NotFound,
    NotNextStep,
}

/// <summary>One row per member in the staff inbox's thread list.</summary>
public record ThreadSummary(Guid MemberKey, string LastBody, bool LastFromStaff, DateTime LastUtc, int UnreadByStaff, int MessageCount);

public class MessageService
{
    private readonly IScopeProvider _scopeProvider;

    public MessageService(IScopeProvider scopeProvider) => _scopeProvider = scopeProvider;

    /// <summary>A member's whole thread, oldest first.</summary>
    public IReadOnlyList<MessageDto> Thread(Guid memberKey)
    {
        using IScope scope = _scopeProvider.CreateScope(autoComplete: true);
        Sql<ISqlContext> sql = scope.SqlContext.Sql()
            .Select<MessageDto>()
            .From<MessageDto>()
            .Where<MessageDto>(x => x.MemberKey == memberKey)
            .OrderBy<MessageDto>(x => x.Id);
        return scope.Database.Fetch<MessageDto>(sql);
    }

    public MessageDto SendFromMember(Guid memberKey, string body)
        => Insert(new MessageDto { MemberKey = memberKey, Body = body, FromStaff = false });

    public MessageDto ReplyFromStaff(Guid memberKey, Guid staffUserKey, string staffName, string body)
        => Insert(new MessageDto
        {
            MemberKey = memberKey,
            Body = body,
            FromStaff = true,
            StaffUserKey = staffUserKey,
            StaffName = staffName,
            // Writing a reply means staff have read the thread.
        });

    /// <summary>Deletes a member's whole thread (their account was closed).</summary>
    public int DeleteForMember(Guid memberKey)
    {
        using IScope scope = _scopeProvider.CreateScope();
        int deleted = scope.Database.Delete<MessageDto>(scope.SqlContext.Sql().Where<MessageDto>(x => x.MemberKey == memberKey));
        scope.Complete();
        return deleted;
    }

    /// <summary>Staff replies the member hasn't seen yet (the member nav badge).</summary>
    public int UnreadByMember(Guid memberKey)
    {
        using IScope scope = _scopeProvider.CreateScope(autoComplete: true);
        Sql<ISqlContext> sql = scope.SqlContext.Sql()
            .SelectCount()
            .From<MessageDto>()
            .Where<MessageDto>(x => x.MemberKey == memberKey && x.FromStaff && x.ReadByMemberUtc == null);
        return scope.Database.ExecuteScalar<int>(sql);
    }

    /// <summary>Marks every staff reply in the member's thread as read by them. Returns how many changed.</summary>
    public int MarkReadByMember(Guid memberKey)
        => MarkRead(memberKey, fromStaff: true, "readByMemberUtc");

    /// <summary>Marks every member message in the thread as read by staff.</summary>
    public int MarkReadByStaff(Guid memberKey)
        => MarkRead(memberKey, fromStaff: false, "readByStaffUtc");

    /// <summary>
    /// One summary per thread for the staff inbox, newest activity first.
    /// Built in memory from the whole table, which is fine at a single café's
    /// volume; a busier site would group in SQL instead.
    /// </summary>
    public IReadOnlyList<ThreadSummary> Threads()
    {
        using IScope scope = _scopeProvider.CreateScope(autoComplete: true);
        List<MessageDto> all = scope.Database.Fetch<MessageDto>(
            scope.SqlContext.Sql().Select<MessageDto>().From<MessageDto>().OrderBy<MessageDto>(x => x.Id));

        return all
            .GroupBy(m => m.MemberKey)
            .Select(g =>
            {
                MessageDto last = g.Last();
                return new ThreadSummary(
                    g.Key,
                    last.Body,
                    last.FromStaff,
                    last.CreatedUtc,
                    g.Count(m => !m.FromStaff && m.ReadByStaffUtc == null),
                    g.Count());
            })
            .OrderByDescending(t => t.LastUtc)
            .ToList();
    }

    private MessageDto Insert(MessageDto message)
    {
        message.CreatedUtc = DateTime.UtcNow;
        using IScope scope = _scopeProvider.CreateScope();
        scope.Database.Insert(message);
        scope.Complete();
        return message;
    }

    private int MarkRead(Guid memberKey, bool fromStaff, string column)
    {
        using IScope scope = _scopeProvider.CreateScope();
        // Column names are fixed strings from this class, never user input.
        int changed = scope.Database.Execute(
            $"UPDATE {MessageDto.TableName} SET {column} = @0 WHERE memberKey = @1 AND fromStaff = @2 AND {column} IS NULL",
            DateTime.UtcNow, memberKey, fromStaff);
        scope.Complete();
        return changed;
    }
}
