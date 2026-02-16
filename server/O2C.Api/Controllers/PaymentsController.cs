using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using O2C.Api.Helpers;
using O2C.Core.Dtos;
using O2C.Core.Dtos.Payments;
using O2C.Core.Entities;
using O2C.Core.Enums;
using O2C.Core.Interfaces;
using O2C.Infrastructure.Data;

namespace O2C.Api.Controllers;

[ApiController]
[Route("api/payments")]
[Authorize]
public class PaymentsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IAuditService _audit;

    public PaymentsController(AppDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    /// <summary>
    /// Authorize a payment for an order. Idempotency key prevents double-charge.
    /// In a real system this would call Stripe/Braintree — here we simulate it.
    /// </summary>
    [HttpPost("authorize")]
    public async Task<IActionResult> Authorize([FromBody] AuthorizePaymentRequest req)
    {
        var correlationId = HttpContext.GetCorrelationId();

        // idempotency — already processed?
        var existing = await _db.Payments.FirstOrDefaultAsync(p => p.IdempotencyKey == req.IdempotencyKey);
        if (existing != null)
            return Ok(new PaymentResultDto(existing.Id, existing.Status, existing.FailureReason));

        var order = await _db.Orders.FindAsync(req.OrderId);
        if (order == null)
            return NotFound(new ApiError("Order not found."));

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = req.OrderId,
            Amount = req.Amount,
            Currency = req.Currency,
            Method = req.Method,
            IdempotencyKey = req.IdempotencyKey,
            Status = PaymentStatus.Authorized // simulate successful auth
        };

        _db.Payments.Add(payment);
        order.Status = OrderStatus.PaymentPending;
        order.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _audit.LogAsync("Payment", payment.Id, "PaymentAuthorized",
            User.GetEmail(), correlationId: correlationId, orderId: order.Id);

        return Ok(new PaymentResultDto(payment.Id, payment.Status, null));
    }

    /// <summary>
    /// Capture a previously authorized payment. Transitions order to Paid.
    /// </summary>
    [HttpPost("{paymentId:guid}/capture")]
    public async Task<IActionResult> Capture(Guid paymentId, [FromBody] CapturePaymentRequest req)
    {
        var correlationId = HttpContext.GetCorrelationId();

        var payment = await _db.Payments.Include(p => p.Order).FirstOrDefaultAsync(p => p.Id == paymentId);
        if (payment == null)
            return NotFound(new ApiError("Payment not found."));

        if (payment.Status != PaymentStatus.Authorized)
            return BadRequest(new ApiError($"Cannot capture — payment is {payment.Status}."));

        payment.Status = PaymentStatus.Captured;
        payment.UpdatedAt = DateTime.UtcNow;
        payment.Order.Status = OrderStatus.Paid;
        payment.Order.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        await _audit.LogAsync("Payment", payment.Id, "PaymentCaptured",
            User.GetEmail(), correlationId: correlationId, orderId: payment.OrderId);

        return Ok(new PaymentResultDto(payment.Id, payment.Status, null));
    }

    /// <summary>
    /// Get payment details by ID.
    /// </summary>
    [HttpGet("{paymentId:guid}")]
    public async Task<IActionResult> Get(Guid paymentId)
    {
        var payment = await _db.Payments.FindAsync(paymentId);
        if (payment == null)
            return NotFound(new ApiError("Payment not found."));

        var dto = new PaymentDetailDto(
            payment.Id, payment.OrderId, payment.Amount, payment.Currency,
            payment.Method, payment.Status, payment.FailureReason,
            payment.RefundedAmount, payment.CreatedAt, payment.UpdatedAt);

        return Ok(dto);
    }

    /// <summary>
    /// Get the payment status for a specific order.
    /// </summary>
    [HttpGet("by-order/{orderId:guid}")]
    public async Task<IActionResult> GetByOrder(Guid orderId)
    {
        var payment = await _db.Payments
            .Where(p => p.OrderId == orderId)
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync();

        if (payment == null)
            return NotFound(new ApiError("No payment found for this order."));

        return Ok(new PaymentResultDto(payment.Id, payment.Status, payment.FailureReason));
    }
}
