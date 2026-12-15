using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using AutoRent.Application.Common;
using AutoRent.Application.DTOs.Admin;
using AutoRent.Application.DTOs.Catalog;
using AutoRent.Application.DTOs.Orders;
using AutoRent.Application.DTOs.Payments;
using AutoRent.Application.DTOs.Reviews;
using AutoRent.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using static AutoRent.IntegrationTests.Infrastructure.ApiClientExtensions;

namespace AutoRent.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class ReviewsEndpointsTests(ApiFixture api)
{
    [Fact]
    public async Task Customer_without_completed_rental_cannot_review_and_completed_customer_can_review_once_with_admin_moderation()
    {
        // Pick a model and car that will not collide with seeded rentals
        await using var db = await api.CreateDbContextAsync();
        var targetCar = await db.Cars.AsNoTracking()
            .Where(c => c.CarModel.Name == "Sandero Stepway")
            .OrderBy(c => c.Id)
            .FirstAsync();
        var pickup = await db.PickupLocations.AsNoTracking().FirstAsync();

        var strangerClient = api.CreateClient();
        var strangerAuth = await strangerClient.RegisterAsync(UniqueEmail("rev-stranger"));
        strangerClient.WithToken(strangerAuth.AccessToken);

        // Stranger without Completed reservation is rejected (403 review.not_eligible)
        var forbidden = await strangerClient.PostAsJsonAsync(
            $"/api/v1/car-models/{targetCar.CarModelId}/reviews",
            new { rating = 5, comment = "Never rented it" });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal("review.not_eligible", await forbidden.ReadProblemCodeAsync());

        // Customer completes a full rental lifecycle: cart -> checkout -> Stripe webhook -> Admin Shipped -> Admin Delivered
        var reviewerClient = api.CreateClient();
        var reviewerAuth = await reviewerClient.RegisterAsync(UniqueEmail("rev-owner"));
        reviewerClient.WithToken(reviewerAuth.AccessToken);

        var start = DateTimeOffset.UtcNow.AddDays(180);
        var end = start.AddDays(2);
        var addRes = await reviewerClient.PostAsJsonAsync("/api/v1/cart/items", new
        {
            carId = targetCar.Id,
            startDate = start,
            endDate = end,
            extraOptionIds = Array.Empty<long>(),
        });
        Assert.Equal(HttpStatusCode.Created, addRes.StatusCode);

        var orderRes = await reviewerClient.PostAsJsonAsync("/api/v1/checkout/orders", new
        {
            pickupLocationId = pickup.Id,
            billingAddress = new
            {
                fullName = "Reviewer User",
                addressLine = "Str. Unirii 10",
                city = "Craiova",
                county = "Dolj",
                postalCode = "200585",
                country = "Romania",
                phone = "+40 744 000 111",
            },
            saveAddressToProfile = false,
        });
        Assert.Equal(HttpStatusCode.Created, orderRes.StatusCode);
        var order = (await orderRes.Content.ReadFromJsonAsync<OrderDetailDto>())!;

        var payInit = await reviewerClient.PostAsJsonAsync("/api/v1/payments/checkout", new { orderId = order.Id });
        Assert.Equal(HttpStatusCode.OK, payInit.StatusCode);
        var checkout = (await payInit.Content.ReadFromJsonAsync<StartPaymentCheckoutResponse>())!;

        var amountCents = (long)decimal.Round(order.TotalAmount * 100m, 0, MidpointRounding.AwayFromZero);
        var payload = $$"""
            {
              "id": "evt_rev_{{Guid.NewGuid():N}}",
              "object": "event",
              "api_version": "2024-06-20",
              "type": "checkout.session.completed",
              "data": {
                "object": {
                  "id": "{{checkout.StripeSessionId}}",
                  "object": "checkout.session",
                  "payment_intent": "pi_rev_{{Guid.NewGuid():N}}",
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
        var webhookReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/payments/webhook")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json"),
        };
        webhookReq.Headers.Add("Stripe-Signature", api.PaymentGateway.BuildValidStripeSignature(payload));
        var webhookRes = await api.CreateClient().SendAsync(webhookReq);
        Assert.Equal(HttpStatusCode.OK, webhookRes.StatusCode);

        var paidOrder = await reviewerClient.GetFromJsonAsync<OrderDetailDto>($"/api/v1/orders/{order.Id}");
        Assert.Equal("Paid", paidOrder!.PaymentStatus);

        // Before handover/return, reviewer is still not eligible (reservation is Confirmed, not Completed)
        var beforeCompletion = await reviewerClient.GetFromJsonAsync<ModelReviewsDto>(
            $"/api/v1/car-models/{targetCar.CarModelId}/reviews");
        Assert.False(beforeCompletion!.CanReview);

        // Admin hands over (Shipped) and completes return (Delivered -> Reservation Completed)
        var adminClient = api.CreateClient();
        var adminAuth = await adminClient.LoginAsync(AdminEmail, api.AdminPassword);
        adminClient.WithToken(adminAuth.AccessToken);

        var shipRes = await adminClient.PatchAsJsonAsync($"/api/v1/admin/orders/{order.Id}/status", new { status = "Shipped" });
        Assert.Equal(HttpStatusCode.OK, shipRes.StatusCode);
        var deliverRes = await adminClient.PatchAsJsonAsync($"/api/v1/admin/orders/{order.Id}/status", new { status = "Delivered" });
        Assert.Equal(HttpStatusCode.OK, deliverRes.StatusCode);

        // Now reviewer is eligible
        var eligibleState = await reviewerClient.GetFromJsonAsync<ModelReviewsDto>(
            $"/api/v1/car-models/{targetCar.CarModelId}/reviews");
        Assert.True(eligibleState!.CanReview);
        Assert.False(eligibleState.HasReviewed);

        // Submit review
        var createRes = await reviewerClient.PostAsJsonAsync(
            $"/api/v1/car-models/{targetCar.CarModelId}/reviews",
            new { rating = 5, comment = "Smooth drive across Oltenia." });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = (await createRes.Content.ReadFromJsonAsync<ReviewDto>())!;
        Assert.Equal(5, created.Rating);
        Assert.Equal("Smooth drive across Oltenia.", created.Comment);

        // Duplicate review by same user on same model is rejected
        var duplicateRes = await reviewerClient.PostAsJsonAsync(
            $"/api/v1/car-models/{targetCar.CarModelId}/reviews",
            new { rating = 4, comment = "Second attempt" });
        Assert.Equal(HttpStatusCode.Conflict, duplicateRes.StatusCode);
        Assert.Equal("review.already_exists", await duplicateRes.ReadProblemCodeAsync());

        // Public listing and model detail include the review
        var afterCreate = await reviewerClient.GetFromJsonAsync<ModelReviewsDto>(
            $"/api/v1/car-models/{targetCar.CarModelId}/reviews");
        Assert.Contains(afterCreate!.Items, r => r.Id == created.Id);
        Assert.False(afterCreate.CanReview);
        Assert.True(afterCreate.HasReviewed);

        var modelDetail = await api.CreateClient().GetFromJsonAsync<CarModelDetailDto>(
            $"/api/v1/car-models/{targetCar.CarModelId}");
        Assert.True(modelDetail!.ReviewCount >= 1);
        Assert.NotNull(modelDetail.AverageRating);

        // Non-admin cannot moderate reviews
        var nonAdminMod = await reviewerClient.PatchAsJsonAsync(
            $"/api/v1/admin/reviews/{created.Id}/visibility",
            new { isHidden = true });
        Assert.Equal(HttpStatusCode.Forbidden, nonAdminMod.StatusCode);

        // Admin hides the review -> excluded from public list, visible in admin hidden filter
        var hideRes = await adminClient.PatchAsJsonAsync(
            $"/api/v1/admin/reviews/{created.Id}/visibility",
            new { isHidden = true });
        Assert.Equal(HttpStatusCode.OK, hideRes.StatusCode);
        var hiddenDto = (await hideRes.Content.ReadFromJsonAsync<AdminReviewDto>())!;
        Assert.True(hiddenDto.IsHidden);

        var publicAfterHide = await api.CreateClient().GetFromJsonAsync<ModelReviewsDto>(
            $"/api/v1/car-models/{targetCar.CarModelId}/reviews");
        Assert.DoesNotContain(publicAfterHide!.Items, r => r.Id == created.Id);

        var adminHiddenList = await adminClient.GetFromJsonAsync<PagedResult<AdminReviewDto>>(
            "/api/v1/admin/reviews?isHidden=true");
        Assert.Contains(adminHiddenList!.Items, r => r.Id == created.Id);

        // Admin unhides -> restored publicly
        var unhideRes = await adminClient.PatchAsJsonAsync(
            $"/api/v1/admin/reviews/{created.Id}/visibility",
            new { isHidden = false });
        Assert.Equal(HttpStatusCode.OK, unhideRes.StatusCode);

        var publicAfterUnhide = await api.CreateClient().GetFromJsonAsync<ModelReviewsDto>(
            $"/api/v1/car-models/{targetCar.CarModelId}/reviews");
        Assert.Contains(publicAfterUnhide!.Items, r => r.Id == created.Id);
    }
}
