using API.Data;
using API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stripe;
using System;

namespace API.Controllers;

[ApiController]
[Route("orders")]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public OrdersController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    // POST /orders/{orderId}/pay
    [HttpPost("{orderId}/pay")]
    public async Task<IActionResult> Pay(Guid orderId, [FromBody] PayRequest payload)
    {
        var order = await _db.Orders.Include(o => o.Payment).FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null) return NotFound(new { message = "Order not found" });

        // Already paid?
        if (order.Payment != null && order.Payment.Status == PaymentStatusEnum.SUCCESSFUL)
        {
            return Conflict(new { message = "Order already paid" });
        }

        // Validate totals (allow small float rounding tolerance)
        if (Math.Abs(order.TotalAmount - payload.TotalAmount) > 0.01f)
        {
            return UnprocessableEntity(new { message = "Total mismatch" });
        }

        // Ensure Stripe key present (try config then environment variable)
        var key = _config.GetValue<string>("Stripe:SecretKey");
        if (string.IsNullOrEmpty(key))
        {
            // ASP.NET Core maps configuration keys with ':' to env vars using '__'
            key = Environment.GetEnvironmentVariable("Stripe__SecretKey");
        }

        if (string.IsNullOrEmpty(key) && string.IsNullOrEmpty(StripeConfiguration.ApiKey))
        {
            return StatusCode(500, new { message = "Stripe API key not configured. Set Stripe:SecretKey in configuration or env var Stripe__SecretKey." });
        }

        if (!string.IsNullOrEmpty(key)) StripeConfiguration.ApiKey = key;

        var paymentIntentService = new PaymentIntentService();
        var createOptions = new PaymentIntentCreateOptions
        {
            Amount = (long)Math.Round(order.TotalAmount * 100),
            Currency = "eur",
            AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions { Enabled = true },
            Metadata = new Dictionary<string, string> { { "orderId", order.Id.ToString() } }
        };

        var pi = await paymentIntentService.CreateAsync(createOptions);

        // create or update payment record
        var payment = order.Payment ?? new Payment { Id = Guid.NewGuid(), OrderId = order.Id };
        payment.Amount = order.TotalAmount;
        payment.Status = PaymentStatusEnum.PENDING;
        payment.StripePaymentIntentId = pi.Id;

        if (order.Payment == null)
            _db.Payments.Add(payment);

        await _db.SaveChangesAsync();

        return Ok(new { clientSecret = pi.ClientSecret });
    }
}
