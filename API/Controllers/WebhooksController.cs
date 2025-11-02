using API.Data;
using API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stripe;
using System.IO;
using System.Text;

namespace API.Controllers;


//PRECISO VERIFICAR QUANDO TIVERMOS O WEHOOK PUBLICO
[ApiController]
[Route("stripe")]
public class WebhooksController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly ILogger<WebhooksController> _log;

    public WebhooksController(AppDbContext db, IConfiguration config, ILogger<WebhooksController> log)
    {
        _db = db;
        _config = config;
        _log = log;
    }

    // POST /stripe/webhook
    [HttpPost("webhook")]
    public async Task<IActionResult> StripeWebhook()
    {
        Request.EnableBuffering();
        string json;
        using (var reader = new StreamReader(Request.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true))
        {
            json = await reader.ReadToEndAsync();
            Request.Body.Position = 0;
        }

        var sigHeader = Request.Headers["Stripe-Signature"].FirstOrDefault();

        var webhookSecret = _config.GetValue<string>("Stripe:WebhookSecret");
        if (string.IsNullOrEmpty(webhookSecret))
        {
            webhookSecret = Environment.GetEnvironmentVariable("Stripe__WebhookSecret");
        }

        if (string.IsNullOrEmpty(webhookSecret))
        {
            _log.LogError("Stripe webhook secret not configured (Stripe:WebhookSecret or Stripe__WebhookSecret)");
            return StatusCode(500, new { message = "Stripe webhook secret not configured" });
        }

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(json, sigHeader, webhookSecret);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Webhook signature verification failed");
            return BadRequest($"Webhook Error: {ex.Message}");
        }

        _log.LogInformation("Received stripe event: {Type}", stripeEvent.Type);

        try
        {
            switch (stripeEvent.Type)
            {
                case Events.PaymentIntentSucceeded:
                {
                    var pi = stripeEvent.Data.Object as PaymentIntent;
                    if (pi == null)
                    {
                        _log.LogWarning("payment_intent.succeeded with unexpected data object");
                        break;
                    }

                    _log.LogInformation("PaymentIntent succeeded: {Id}", pi.Id);

                    var payment = await _db.Payments.Include(p => p.Order).FirstOrDefaultAsync(p => p.StripePaymentIntentId == pi.Id);
                    if (payment == null)
                    {
                        _log.LogWarning("No payment record found for intent {Id}", pi.Id);
                        break;
                    }

                    payment.Status = PaymentStatusEnum.SUCCESSFUL;
                    if (pi.Charges?.Data?.Count > 0)
                    {
                        payment.StripeChargeId = pi.Charges.Data[0].Id;
                    }

                    await _db.SaveChangesAsync();
                    _log.LogInformation("Payment {PaymentId} updated to SUCCESSFUL", payment.Id);
                    break;
                }

                case Events.PaymentIntentPaymentFailed:
                {
                    var pi = stripeEvent.Data.Object as PaymentIntent;
                    if (pi == null) break;

                    _log.LogInformation("PaymentIntent failed: {Id}", pi.Id);
                    var payment = await _db.Payments.FirstOrDefaultAsync(p => p.StripePaymentIntentId == pi.Id);
                    if (payment != null)
                    {
                        payment.Status = PaymentStatusEnum.FAILED;
                        await _db.SaveChangesAsync();
                        _log.LogInformation("Payment {PaymentId} updated to FAILED", payment.Id);
                    }
                    else
                    {
                        _log.LogWarning("No payment record found for failed intent {Id}", pi.Id);
                    }

                    break;
                }

                default:
                    _log.LogInformation("Unhandled event type: {Type}", stripeEvent.Type);
                    break;
            }
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Error handling stripe event {Type}", stripeEvent.Type);
            return StatusCode(500, new { message = "Error processing webhook" });
        }

        return Ok("ok");
    }
}
