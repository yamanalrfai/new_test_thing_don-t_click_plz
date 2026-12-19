using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.Contact;
using SafeDrive.Core.Service;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/contact")]
[Authorize(Roles = "Admin,SafetyManager,Driver")]
public class ContactController(
    IEmailService emailService,
    IConfiguration configuration) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> SendMessage(
        [FromBody] ContactUsRequestDto dto,
        CancellationToken cancellationToken)
    {
        var recipient =
            configuration["ContactUs:RecipientEmail"];

        if (string.IsNullOrWhiteSpace(recipient))
        {
            return Problem(
                detail: "Support inbox is not configured.",
                statusCode: 503
            );
        }

        var userEmail =
            User.FindFirstValue(ClaimTypes.Email);

        var userId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        var safeSubject = WebUtility.HtmlEncode(
            dto.Subject.Trim()
        );

        var safeMessage = WebUtility.HtmlEncode(
            dto.Message.Trim()
        );

        var safeEmail = WebUtility.HtmlEncode(
            userEmail ?? "Unknown"
        );

        var safeUserId = WebUtility.HtmlEncode(
            userId ?? "Unknown"
        );

        var emailBody = $"""
            <h2>New Contact Us Message</h2>

            <p><strong>User ID:</strong> {safeUserId}</p>
            <p><strong>Email:</strong> {safeEmail}</p>
            <p><strong>Subject:</strong> {safeSubject}</p>

            <hr />

            <p style="white-space: pre-wrap;">{safeMessage}</p>
            """;

        await emailService.SendAsync(
            recipient,
            $"SafeDrive Contact: {dto.Subject.Trim()}",
            emailBody,
            cancellationToken
        );

        return Ok(new
        {
            message = "Your message has been sent successfully."
        });
    }
}