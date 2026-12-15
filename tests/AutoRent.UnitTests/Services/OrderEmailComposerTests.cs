using AutoRent.Application.DTOs.Orders;
using AutoRent.Application.Services;
using AutoRent.Domain.Entities;
using AutoRent.Domain.Enums;
using AutoRent.Infrastructure.Email;
using Microsoft.Extensions.Configuration;

namespace AutoRent.UnitTests.Services;

public sealed class OrderEmailComposerTests
{
    [Fact]
    public void OrderPlaced_includes_order_number_total_and_html_encodes_user_values()
    {
        var start = new DateTimeOffset(2027, 3, 10, 10, 0, 0, TimeSpan.Zero);
        var end = start.AddDays(3);
        var order = new OrderDetailDto(
            Id: 42,
            OrderNumber: "AR-2027-000042",
            Status: "New",
            PaymentStatus: "Unpaid",
            Subtotal: 450m,
            PickupFee: 50m,
            TotalAmount: 500m,
            Currency: "RON",
            PickupLocationId: 2,
            PickupLocationName: "Craiova International Airport",
            PickupLocationAddress: "Calea Bucuresti 325",
            BillingAddressSnapshot: "Ana <Test>",
            CreatedAt: start.AddDays(-1),
            CanCancel: true,
            Items:
            [
                new OrderItemDto(
                    Id: 1,
                    CarId: 7,
                    CarModelId: 1,
                    LicensePlate: "DJ-07-ARC",
                    Description: "Dacia Logan <2024>",
                    ImageUrl: null,
                    StartDate: start,
                    EndDate: end,
                    RentalDays: 3,
                    BasePricePerDay: 150m,
                    DailyRate: 150m,
                    ExtrasTotal: 0m,
                    LineTotal: 450m,
                    BookingReference: null,
                    ReservationStatus: null,
                    Features: [],
                    ExtraOptions: []),
            ]);

        var email = OrderEmailComposer.OrderPlaced("ana@example.com", "Ana <Popescu>", order);

        Assert.Equal("ana@example.com", email.ToEmail);
        Assert.Contains("AR-2027-000042", email.Subject, StringComparison.Ordinal);
        Assert.Contains("500.00 RON", email.PlainTextBody, StringComparison.Ordinal);
        Assert.Contains("Craiova International Airport", email.PlainTextBody, StringComparison.Ordinal);
        Assert.NotNull(email.HtmlBody);
        Assert.DoesNotContain("<Popescu>", email.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("&lt;Popescu&gt;", email.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("&lt;2024&gt;", email.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void PaymentConfirmed_HandedOver_and_Cancelled_populate_expected_subjects_and_refs()
    {
        var start = new DateTimeOffset(2027, 4, 1, 9, 0, 0, TimeSpan.Zero);
        var order = new Order
        {
            OrderNumber = "AR-2027-000777",
            TotalAmount = 720m,
            Currency = "RON",
            PickupLocation = new PickupLocation { Name = "AutoRent office", Address = "Str. Unirii 1" },
            Items =
            [
                new OrderItem
                {
                    Id = 1,
                    CarDescriptionSnapshot = "VW Golf 8 (DJ-11-ARC)",
                    StartDate = start,
                    EndDate = start.AddDays(3),
                    Reservation = new Reservation { BookingReference = "BK-777AAA" },
                },
            ],
        };

        var paid = OrderEmailComposer.PaymentConfirmed("m@example.com", "Mihai", order);
        Assert.Contains("Payment confirmed", paid.Subject, StringComparison.Ordinal);
        Assert.Contains("BK-777AAA", paid.PlainTextBody, StringComparison.Ordinal);
        Assert.Contains("720.00 RON", paid.PlainTextBody, StringComparison.Ordinal);

        var handed = OrderEmailComposer.OrderHandedOver("m@example.com", "Mihai", order);
        Assert.Contains("Keys handed over", handed.Subject, StringComparison.Ordinal);

        var cancelled = OrderEmailComposer.OrderCancelled("m@example.com", "Mihai", order);
        Assert.Contains("cancelled", cancelled.Subject, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EmailOptions_reads_env_style_keys_and_detects_configured_state()
    {
        var unconfigured = EmailOptions.FromConfiguration(new ConfigurationBuilder().Build());
        Assert.False(unconfigured.IsConfigured);
        Assert.Equal(2525, unconfigured.Port);

        var testHost = "smtp.example.test";
        var testUser = $"user-{Guid.NewGuid():N}";
        var testCredential = $"token-{Guid.NewGuid():N}";

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SMTP_HOST"] = testHost,
                ["SMTP_PORT"] = "2525",
                ["SMTP_USERNAME"] = testUser,
                ["SMTP_PASSWORD"] = testCredential,
                ["SMTP_FROM_EMAIL"] = "desk@autorent.local",
                ["SMTP_FROM_NAME"] = "AutoRent Desk",
                ["SMTP_ENABLE_SSL"] = "true",
            })
            .Build();

        var configured = EmailOptions.FromConfiguration(config);
        Assert.True(configured.IsConfigured);
        Assert.Equal(testHost, configured.Host);
        Assert.Equal(2525, configured.Port);
        Assert.Equal(testUser, configured.Username);
        Assert.Equal(testCredential, configured.Password);
        Assert.Equal("desk@autorent.local", configured.FromEmail);
        Assert.Equal("AutoRent Desk", configured.FromName);
        Assert.True(configured.EnableSsl);
    }
}
