using CleanBean.Core;
using CleanBean.Core.Composing;
using System.ComponentModel.DataAnnotations;
using Asp.Versioning;
using CleanBean.Core.Persistence;
using CleanBean.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Common.Attributes;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.Common.Authorization;
using Umbraco.Cms.Web.Common.Routing;

namespace CleanBean.Backoffice.Controllers;

/// <summary>
/// The staff inbox's API, called by the Café section in the backoffice
/// (wwwroot/App_Plugins/CafeInbox). Lives under /umbraco/cafe-inbox/api/v1/.
/// Backoffice login is required by the policy, and every action also checks
/// the user can see the Café section, so an editor without it gets 403.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[BackOfficeRoute($"{ApiName}/api/v{{version:apiVersion}}")]
[Authorize(Policy = AuthorizationPolicies.BackOfficeAccess)]
[MapToApi(ApiName)]
[ApiExplorerSettings(GroupName = ApiName)]
public class CafeInboxController : ControllerBase
{
    public const string ApiName = "cafe-inbox";

    private readonly OrderService _orderService;
    private readonly MessageService _messageService;
    private readonly IMemberService _memberService;
    private readonly IBackOfficeSecurityAccessor _backOfficeSecurityAccessor;

    public CafeInboxController(
        OrderService orderService,
        MessageService messageService,
        IMemberService memberService,
        IBackOfficeSecurityAccessor backOfficeSecurityAccessor)
    {
        _orderService = orderService;
        _messageService = messageService;
        _memberService = memberService;
        _backOfficeSecurityAccessor = backOfficeSecurityAccessor;
    }

    private IUser? CurrentUser => _backOfficeSecurityAccessor.BackOfficeSecurity?.CurrentUser;

    private bool HasCafeAccess => CurrentUser?.AllowedSections.Contains(CafeSection.Alias) == true;

    /// <summary>Orders, newest first. Pass a status to see only those (e.g. Received).</summary>
    [HttpGet("orders")]
    [ProducesResponseType<IEnumerable<OrderDto>>(StatusCodes.Status200OK)]
    public IActionResult GetOrders(string? status = null, int take = 50)
    {
        if (!HasCafeAccess) return Forbid();
        if (status is not null && !OrderOptions.Statuses.Contains(status)) return BadRequest("Unknown status.");
        return Ok(_orderService.All(status, Math.Clamp(take, 1, 200)));
    }

    public record StatusRequest([Required] string Status);

    /// <summary>Moves an order along: Received → Ready → Collected.</summary>
    [HttpPost("orders/{id:int}/status")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public IActionResult SetOrderStatus(int id, StatusRequest request)
    {
        if (!HasCafeAccess) return Forbid();
        if (!OrderOptions.Statuses.Contains(request.Status)) return BadRequest("Unknown status.");
        (StatusChange result, OrderDto? order) = _orderService.SetStatus(id, request.Status);
        return result switch
        {
            StatusChange.NotFound => NotFound(),
            // Only one step forward: an order can't skip Ready or go backwards.
            StatusChange.NotNextStep => Conflict($"An order that is {order!.Status} can't be marked {request.Status}."),
            _ => Ok(order),
        };
    }

    public record ThreadRow(Guid MemberKey, string MemberName, string MemberEmail, string LastBody, bool LastFromStaff, DateTime LastUtc, int Unread, int MessageCount);

    /// <summary>One row per member who has written in, most recent activity first.</summary>
    [HttpGet("threads")]
    [ProducesResponseType<IEnumerable<ThreadRow>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetThreads()
    {
        if (!HasCafeAccess) return Forbid();
        IReadOnlyList<ThreadSummary> threads = _messageService.Threads();
        Dictionary<Guid, IMember> members = (await _memberService.GetByKeysAsync(threads.Select(t => t.MemberKey).ToArray()))
            .ToDictionary(m => m.Key);

        return Ok(threads.Select(t =>
        {
            members.TryGetValue(t.MemberKey, out IMember? member);
            return new ThreadRow(
                t.MemberKey,
                member?.Name ?? "Former member",
                member?.Email ?? string.Empty,
                t.LastBody,
                t.LastFromStaff,
                t.LastUtc,
                t.UnreadByStaff,
                t.MessageCount);
        }));
    }

    public record ThreadMessage(int Id, bool FromStaff, string Author, string Body, DateTime CreatedUtc);

    /// <summary>A member's whole thread, oldest first. Opening it marks the member's messages read by staff.</summary>
    [HttpGet("threads/{memberKey:guid}")]
    [ProducesResponseType<IEnumerable<ThreadMessage>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetThread(Guid memberKey)
    {
        if (!HasCafeAccess) return Forbid();
        IMember? member = (await _memberService.GetByKeysAsync(memberKey)).FirstOrDefault();
        IReadOnlyList<MessageDto> thread = _messageService.Thread(memberKey);
        _messageService.MarkReadByStaff(memberKey);

        return Ok(thread.Select(m => new ThreadMessage(
            m.Id,
            m.FromStaff,
            m.FromStaff ? (m.StaffName ?? "Clean Bean") : (member?.Name ?? "Member"),
            m.Body,
            m.CreatedUtc)));
    }

    public record ReplyRequest([Required, MaxLength(2000)] string Body);

    /// <summary>Adds a staff reply to the member's thread. They see it on their Messages page.</summary>
    [HttpPost("threads/{memberKey:guid}/reply")]
    [ProducesResponseType<ThreadMessage>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Reply(Guid memberKey, ReplyRequest request)
    {
        if (!HasCafeAccess || CurrentUser is null) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Body)) return BadRequest("Write a reply first.");
        if ((await _memberService.GetByKeysAsync(memberKey)).FirstOrDefault() is null) return NotFound();

        MessageDto reply = _messageService.ReplyFromStaff(memberKey, CurrentUser.Key, CurrentUser.Name ?? "Clean Bean", request.Body.Trim());
        _messageService.MarkReadByStaff(memberKey);
        return Ok(new ThreadMessage(reply.Id, true, reply.StaffName ?? "Clean Bean", reply.Body, reply.CreatedUtc));
    }
}
