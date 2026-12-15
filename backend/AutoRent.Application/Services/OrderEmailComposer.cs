using System.Globalization;
using System.Net;
using System.Text;
using AutoRent.Application.Abstractions;
using AutoRent.Application.DTOs.Orders;
using AutoRent.Domain.Entities;

namespace AutoRent.Application.Services;

/// <summary>
/// Builds transactional plain-text and HTML emails for order lifecycle events.
/// </summary>
public static class OrderEmailComposer
{
    public static EmailMessage OrderPlaced(string toEmail, string toName, OrderDetailDto order)
    {
        var subject = $"[AutoRent Craiova] Order {order.OrderNumber} received";
        var text = new StringBuilder();
        var html = new StringBuilder();

        text.AppendLine(CultureInfo.InvariantCulture, $"Hello {toName},");
        text.AppendLine();
        text.AppendLine(CultureInfo.InvariantCulture, $"We received your AutoRent Craiova order {order.OrderNumber}.");
        text.AppendLine(CultureInfo.InvariantCulture, $"Pick-up location: {order.PickupLocationName} ({order.PickupLocationAddress})");
        text.AppendLine(CultureInfo.InvariantCulture, $"Total: {FormatMoney(order.TotalAmount, order.Currency)} (Status: {order.Status} / {order.PaymentStatus})");
        text.AppendLine();
        text.AppendLine("Cars in your order:");
        foreach (var item in order.Items)
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"- {item.Description}: {FormatWindow(item.StartDate, item.EndDate)} — {FormatMoney(item.LineTotal, order.Currency)}");
        }
        text.AppendLine();
        text.AppendLine("Your reservation is confirmed once Stripe payment succeeds.");

        html.Append("<div style=\"font-family:Arial,sans-serif;max-width:600px;color:#17202b;\">");
        html.Append(CultureInfo.InvariantCulture, $"<h2>Order {Encode(order.OrderNumber)} received</h2>");
        html.Append(CultureInfo.InvariantCulture, $"<p>Hello {Encode(toName)},</p>");
        html.Append(CultureInfo.InvariantCulture, $"<p>We received your AutoRent Craiova order <strong>{Encode(order.OrderNumber)}</strong>. Complete card payment in Stripe to lock in your cars.</p>");
        html.Append(CultureInfo.InvariantCulture, $"<p><strong>Pick-up:</strong> {Encode(order.PickupLocationName)} ({Encode(order.PickupLocationAddress)})<br/>");
        html.Append(CultureInfo.InvariantCulture, $"<strong>Total:</strong> {Encode(FormatMoney(order.TotalAmount, order.Currency))}</p>");
        html.Append("<ul>");
        foreach (var item in order.Items)
        {
            html.Append(CultureInfo.InvariantCulture, $"<li><strong>{Encode(item.Description)}</strong> — {Encode(FormatWindow(item.StartDate, item.EndDate))} ({Encode(FormatMoney(item.LineTotal, order.Currency))})</li>");
        }
        html.Append("</ul>");
        html.Append("<p>Thank you for choosing AutoRent Craiova.</p></div>");

        return new EmailMessage(toEmail, toName, subject, text.ToString(), html.ToString());
    }

    public static EmailMessage PaymentConfirmed(string toEmail, string toName, Order order)
    {
        var subject = $"[AutoRent Craiova] Payment confirmed — Order {order.OrderNumber}";
        var pickupName = order.PickupLocation?.Name ?? "AutoRent office";
        var pickupAddress = order.PickupLocation?.Address ?? "Craiova";
        var text = new StringBuilder();
        var html = new StringBuilder();

        text.AppendLine(CultureInfo.InvariantCulture, $"Hello {toName},");
        text.AppendLine();
        text.AppendLine(CultureInfo.InvariantCulture, $"Your Stripe payment for order {order.OrderNumber} is confirmed.");
        text.AppendLine(CultureInfo.InvariantCulture, $"Total paid: {FormatMoney(order.TotalAmount, order.Currency)}");
        text.AppendLine(CultureInfo.InvariantCulture, $"Pick-up: {pickupName} ({pickupAddress})");
        text.AppendLine();
        text.AppendLine("Confirmed reservations:");
        foreach (var item in order.Items.OrderBy(i => i.Id))
        {
            var bookingRef = item.Reservation?.BookingReference ?? "Pending";
            text.AppendLine(CultureInfo.InvariantCulture, $"- {item.CarDescriptionSnapshot} | {FormatWindow(item.StartDate, item.EndDate)} | Ref: {bookingRef}");
        }
        text.AppendLine();
        text.AppendLine("Please bring your driving licence and order number at pick-up.");

        html.Append("<div style=\"font-family:Arial,sans-serif;max-width:600px;color:#17202b;\">");
        html.Append(CultureInfo.InvariantCulture, $"<h2>Payment confirmed — {Encode(order.OrderNumber)}</h2>");
        html.Append(CultureInfo.InvariantCulture, $"<p>Hello {Encode(toName)},</p>");
        html.Append(CultureInfo.InvariantCulture, $"<p>Your payment of <strong>{Encode(FormatMoney(order.TotalAmount, order.Currency))}</strong> has been verified. Your keys are reserved.</p>");
        html.Append(CultureInfo.InvariantCulture, $"<p><strong>Pick-up:</strong> {Encode(pickupName)} ({Encode(pickupAddress)})</p>");
        html.Append("<ul>");
        foreach (var item in order.Items.OrderBy(i => i.Id))
        {
            var bookingRef = item.Reservation?.BookingReference ?? "Pending";
            html.Append(CultureInfo.InvariantCulture, $"<li><strong>{Encode(item.CarDescriptionSnapshot)}</strong> — {Encode(FormatWindow(item.StartDate, item.EndDate))} (Booking ref: <code>{Encode(bookingRef)}</code>)</li>");
        }
        html.Append("</ul>");
        html.Append("<p>Please bring your driving licence and order number at pick-up.</p></div>");

        return new EmailMessage(toEmail, toName, subject, text.ToString(), html.ToString());
    }

    public static EmailMessage OrderHandedOver(string toEmail, string toName, Order order)
    {
        var subject = $"[AutoRent Craiova] Keys handed over — Order {order.OrderNumber}";
        var text = $"Hello {toName},\n\nYour keys for order {order.OrderNumber} have been handed over. Have a safe trip!\n";
        var html = $"<div style=\"font-family:Arial,sans-serif;max-width:600px;color:#17202b;\"><h2>Keys handed over — {Encode(order.OrderNumber)}</h2><p>Hello {Encode(toName)},</p><p>Your rental for order <strong>{Encode(order.OrderNumber)}</strong> is now active. Have a safe trip!</p></div>";
        return new EmailMessage(toEmail, toName, subject, text, html);
    }

    public static EmailMessage OrderCancelled(string toEmail, string toName, Order order)
    {
        var subject = $"[AutoRent Craiova] Order {order.OrderNumber} cancelled";
        var text = $"Hello {toName},\n\nYour AutoRent Craiova order {order.OrderNumber} has been cancelled and any reserved vehicles have been released.\n";
        var html = $"<div style=\"font-family:Arial,sans-serif;max-width:600px;color:#17202b;\"><h2>Order {Encode(order.OrderNumber)} cancelled</h2><p>Hello {Encode(toName)},</p><p>Your order <strong>{Encode(order.OrderNumber)}</strong> has been cancelled and any reserved vehicles have been released.</p></div>";
        return new EmailMessage(toEmail, toName, subject, text, html);
    }

    private static string FormatMoney(decimal amount, string currency) =>
        string.Create(CultureInfo.InvariantCulture, $"{amount:0.00} {currency}");

    private static string FormatWindow(DateTimeOffset start, DateTimeOffset end) =>
        string.Create(CultureInfo.InvariantCulture, $"{start:yyyy-MM-dd HH:mm} UTC to {end:yyyy-MM-dd HH:mm} UTC");

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
