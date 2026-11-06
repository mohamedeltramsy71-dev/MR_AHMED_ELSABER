using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Chat;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LmsPlatform.API.Controllers;

[ApiController]
[Route("api/chat")]
[Authorize]
public class ChatController : ControllerBase
{
    private const long AttachmentRequestLimit = 11L * 1024 * 1024;

    private readonly IChatService _chat;
    private readonly ICurrentUser _current;

    public ChatController(IChatService chat, ICurrentUser current)
    {
        _chat = chat;
        _current = current;
    }

    [HttpGet("conversations")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<IReadOnlyList<ConversationDto>>> Conversations(CancellationToken ct)
        => Ok(await _chat.GetConversationsAsync(_current.UserId, ct));

    [HttpPost("conversations/with/{studentId:int}")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<ConversationDto>> StartWith(int studentId, CancellationToken ct)
        => Ok(await _chat.StartWithAsync(_current.UserId, studentId, ct));

    [HttpGet("conversation")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<ConversationDto>> MyConversation(CancellationToken ct)
        => Ok(await _chat.GetMyConversationAsync(_current.UserId, ct));

    [HttpGet("conversations/{id:int}/messages")]
    public async Task<ActionResult<IReadOnlyList<ChatMessageDto>>> Messages(
        int id, [FromQuery] long? beforeId, [FromQuery] int take = 30, CancellationToken ct = default)
        => Ok(await _chat.GetMessagesAsync(_current.UserId, id, beforeId, take, ct));

    // احتياط عند انقطاع SignalR
    [HttpPost("conversations/{id:int}/messages")]
    [EnableRateLimiting("chat")]
    public async Task<ActionResult<ChatMessageDto>> Send(int id, SendMessageRequest request, CancellationToken ct)
        => Ok(await _chat.SendAsync(_current.UserId, id, request.Content, null, ct));

    [HttpPost("conversations/{id:int}/attachment")]
    [EnableRateLimiting("chat")]
    [RequestSizeLimit(AttachmentRequestLimit)]
    public async Task<ActionResult<ChatMessageDto>> Attach(
        int id, IFormFile? file, [FromForm] string? content, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            throw new ValidationFailedException("file", "الملف مطلوب");

        await using var stream = file.OpenReadStream();
        var attachment = new ChatAttachment(stream, file.FileName, file.ContentType);

        return Ok(await _chat.SendAsync(_current.UserId, id, content, attachment, ct));
    }

    [HttpPost("conversations/{id:int}/read")]
    public async Task<IActionResult> Read(int id, CancellationToken ct)
    {
        await _chat.MarkReadAsync(_current.UserId, id, ct);
        return NoContent();
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCount(CancellationToken ct)
        => Ok(new { count = await _chat.GetUnreadCountAsync(_current.UserId, ct) });

    [HttpGet("attachments/{messageId:long}")]
    public async Task<IActionResult> Attachment(long messageId, CancellationToken ct)
    {
        var f = await _chat.GetAttachmentAsync(_current.UserId, messageId, ct);

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "private, no-store";
        return File(f.Stream, f.ContentType, f.FileName, enableRangeProcessing: true);
    }
}