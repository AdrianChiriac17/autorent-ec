using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using AutoRent.Application.DTOs.Orders;
using AutoRent.Application.DTOs.Payments;
using AutoRent.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using static AutoRent.IntegrationTests.Infrastructure.ApiClientExtensions;

namespace AutoRent.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class EmailNotificationsTests(ApiFixture api)
{
    [Fact]
    public async Task Checkout_webhook_payment_and_cancellation_send_transactional_emails_once()
    {
        var email = UniqueEmail("mail-flow");
        var client = api.CreateClient();
        var auth = await client.RegisterAsync(email);
        client.WithToken(auth.AccessToken);

        await using var db = await api.CreateDbContextAsync();
        var car = await db.Cars.AsNoTracking()
            .Where(c => c.CarModel.Name == "Sandero")
            .OrderBy(c => c.Id)
            .FirstAsync();
        var pickup = await db.PickupLocations.AsNoTracking().FirstAsync();

        var start = DateTimeOffset.UtcNow.AddDays(210);
        var addRes = await client.PostAsJsonAsync("/api/v1/cart/items", new
        {
            carId = car.Id,
            startDate = start,
            endDate = start.AddDays(2),
            extraOptionIds = Array.Empty<long>(),
        });
        Assert.Equal(HttpStatusCode.Created, addRes.StatusCode);

        var orderRes = await client.PostAsJsonAsync("/api/v1/checkout/orders", new
        {
            pickupLocationId = pickup.Id,
            billingAddress = new
            {
                fullName = "Mail Tester",
                addressLine = "Str. Unirii 15",
                city = "Craiova",
                county = "Dolj",
                postalCode = "200585",
                country = "Romania",
            },
            saveAddressToProfile = false,
        });
        Assert.Equal(HttpStatusCode.Created, orderRes.StatusCode);
        var order = (await orderRes.Content.ReadFromJsonAsync<OrderDetailDto>())!;

        Assert.Contains(api.EmailSender.Snapshot(), m =>
            m.ToEmail == email &&
            m.Subject.Contains(order.OrderNumber, StringComparison.Ordinal) &&
            m.Subject.Contains("received", StringComparison.OrdinalIgnoreCase));

        // Start payment & confirm via signed webhook
        var payRes = await client.PostAsJsonAsync("/api/v1/payments/checkout", new { orderId = order.Id });
        Assert.Equal(HttpStatusCode.OK, payRes.StatusCode);
        var checkout = (await payRes.Content.ReadFromJsonAsync<StartPaymentCheckoutResponse>())!;

        var amountCents = (long)decimal.Round(order.TotalAmount * 100m, 0, MidpointRounding.AwayFromZero);
        var payload = $$"""
            {
              "id": "evt_mail_{{Guid.NewGuid():N}}",
              "object": "event",
              "api_version": "2024-06-20",
              "type": "checkout.session.completed",
              "data": {
                "object": {
                  "id": "{{checkout.StripeSessionId}}",
                  "object": "checkout.session",
                  "payment_intent": "pi_mail_{{Guid.NewGuid():N}}",
                  "payment_status": "paid",
                  "amount_total": {{amountCents}},
                  "currency": "ron",
                  "metadata": {
                    "orderId": "{{order.Id.ToString(CultureInfo.InvariantCulture)}}",
                    "orderNumber": "{{order.OrderNumber}}"
                  }
                }
              }
            }
            """;

        var webhookReq1 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/payments/webhook")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json"),
        };
        webhookReq1.Headers.Add("Stripe-Signature", api.PaymentGateway.BuildValidStripeSignature(payload));
        Assert.Equal(HttpStatusCode.OK, (await api.CreateClient().SendAsync(webhookReq1)).StatusCode);

        // Replay exact same webhook -> must NOT send a duplicate payment email
        var webhookReq2 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/payments/webhook")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json"),
        };
        webhookReq2.Headers.Add("Stripe-Signature", api.PaymentGateway.BuildValidStripeSignature(payload));
        Assert.Equal(HttpStatusCode.OK, (await api.CreateClient().SendAsync(webhookReq2)).StatusCode);

        var paidEmails = api.EmailSender.Snapshot()
            .Where(m => m.ToEmail == email && m.Subject.Contains("Payment confirmed", StringComparison.Ordinal))
            .Where(m => m.Subject.Contains(order.OrderNumber, StringComparison.Ordinal))
            .ToList();
        Assert.Single(paidEmails);

        // Cancel order -> sends cancellation email
        var cancelRes = await client.PostAsync($"/api/v1/orders/{order.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelRes.StatusCode);

        Assert.Contains(api.EmailSender.Snapshot(), m =>
            m.ToEmail == email &&
            m.Subject.Contains(order.OrderNumber, StringComparison.Ordinal) &&
            m.Subject.Contains("cancelled", StringComparison.OrdinalIgnoreCase));
    }
}
