using System.Text;
using AutoRent.Application.Abstractions;
using AutoRent.Application.DTOs.Payments;
using AutoRent.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoRent.Api.Controllers;

[ApiController]
[Route("api/v1/payments")]
[Produces("application/json")]
public sealed class PaymentsController(PaymentService paymentService, ICurrentUser currentUser) : ControllerBase
{
    [HttpPost("checkout")]
    [Authorize]
    [ProducesResponseType<StartPaymentCheckoutResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public Task<StartPaymentCheckoutResponse> StartCheckout(StartPaymentCheckoutRequest request, CancellationToken ct) =>
        paymentService.StartCheckoutAsync(currentUser.RequiredUserId, request, ct);

    [HttpPost("webhook")]
    [AllowAnonymous]
    [RequestSizeLimit(1_048_576)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Webhook(CancellationToken ct)
    {
        using var reader = new StreamReader(
            Request.Body,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: false,
            leaveOpen: true);
        var rawBody = await reader.ReadToEndAsync(ct);
        var signatureHeader = Request.Headers["Stripe-Signature"].ToString();

        await paymentService.HandleWebhookAsync(rawBody, signatureHeader, ct);
        return Ok(new { received = true });
    }
}
