using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using O2C.Api.Helpers;
using O2C.Core.Dtos;
using O2C.Core.Dtos.Payments;
using O2C.Core.Enums;
using O2C.Core.Interfaces;
using O2C.Infrastructure.Data;

namespace O2C.Api.Controllers;

[ApiController]
[Route("api/admin/payments")]
[Authorize(Roles = "Admin")]
public class AdminPaymentsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IAuditService _audit;

    public AdminPaymentsController(AppDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    /// <summary>
    /// List all payments with optional filters. Admin can see everything.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var total = await _db.Payments.CountAsync();

        var payments = await _db.Payments
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new PaymentDetailDto(
                p.Id, p.OrderId, p.Amount, p.Currency, p.Method,
                p.Status, p.FailureReason, p.RefundedAmount,
                p.CreatedAt, p.UpdatedAt))
            .ToListAsync();

        return Ok(new { items = payments, totalCount = total, page, pageSize });
    }

    /// <summary>
    /// Get a specific payment with all its details.
    /// </summary>
    [HttpGet("{paymentId:guid}")]
    public async Task<IActionResult> Get(Guid paymentId)
    {
        var payment = await _db.Payments.FindAsync(paymentId);
        if (payment == null)
            return NotFound(new ApiError("Payment not found."));

        return Ok(new PaymentDetailDto(
            payment.Id, payment.OrderId, payment.Amount, payment.Currency,
            payment.Method, payment.Status, payment.FailureReason,
            payment.RefundedAmount, payment.CreatedAt, payment.UpdatedAt));
    }

    /// <summary>
    /// Issue a full or partial refund. Idempotency key prevents double-refund.
    /// </summary>
    [HttpPost("{paymentId:guid}/refund")]
    public async Task<IActionResult> Refund(Guid paymentId, [FromBody] RefundRequest req)
    {
        var correlationId = HttpContext.GetCorrelationId();

        var payment = await _db.Payments.Include(p => p.Order).FirstOrDefaultAsync(p => p.Id == paymentId);
        if (payment == null)
            return NotFound(new ApiError("Payment not found."));

        // can only refund captured payments
        if (payment.Status != PaymentStatus.Captured && payment.Status != PaymentStatus.PartiallyRefunded)
            return BadRequest(new ApiError($"Cannot refund — payment is {payment.Status}."));

        var maxRefundable = payment.Amount - payment.RefundedAmount;
        if (req.Amount > maxRefundable)
            return BadRequest(new ApiError($"Refund amount exceeds maximum refundable ({maxRefundable:C})."));

        // already refunded check (idempotency)
        if (payment.RefundReason != null && payment.RefundNotes == req.IdempotencyKey)
            return Ok(new PaymentResultDto(payment.Id, payment.Status, null));

        payment.RefundedAmount += req.Amount;
        payment.RefundReason = req.ReasonCode;
        payment.RefundNotes = req.IdempotencyKey; // double as idempotency marker
        payment.UpdatedAt = DateTime.UtcNow;

        payment.Status = payment.RefundedAmount >= payment.Amount
            ? PaymentStatus.Refunded
            : PaymentStatus.PartiallyRefunded;

        await _db.SaveChangesAsync();

        await _audit.LogAsync("Payment", paymentId, "Refund",
            User.GetEmail(), reason: req.ReasonCode,
            details: $"Amount: {req.Amount:C} — {req.Notes}", correlationId: correlationId,
            orderId: payment.OrderId);

        return Ok(new PaymentResultDto(payment.Id, payment.Status, null));
    }
}
