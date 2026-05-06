using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QDocument = QuestPDF.Fluent.Document;

namespace BookMyCab.Application.Services;

public class PdfService : IPdfService
{
    public byte[] GenerateInvoice(Booking booking)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        return QDocument.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(10));

                page.Header().Element(ComposeHeader);
                page.Content().Element(c => ComposeContent(c, booking));
                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("BookMyCab — Your Ride, Our Commitment | ");
                    text.Span("Generated: ").Bold();
                    text.Span(DateTime.Now.ToString("dd MMM yyyy HH:mm"));
                });
            });
        }).GeneratePdf();
    }

    private static void ComposeHeader(IContainer container)
    {
        container.Row(row =>
        {
            row.RelativeItem().Column(col =>
            {
                col.Item().Text("BookMyCab").FontSize(24).Bold().FontColor(Colors.Blue.Darken2);
                col.Item().Text("Trip Invoice").FontSize(14).FontColor(Colors.Grey.Darken1);
            });
            row.ConstantItem(150).AlignRight().Column(col =>
            {
                col.Item().Text("INVOICE").FontSize(18).Bold();
                col.Item().Text(DateTime.Now.ToString("dd MMM yyyy")).FontColor(Colors.Grey.Darken1);
            });
        });
    }

    private static void ComposeContent(IContainer container, Booking booking)
    {
        container.Column(col =>
        {
            col.Spacing(10);

            col.Item().LineHorizontal(1).LineColor(Colors.Blue.Darken2);

            col.Item().Row(row =>
            {
                row.RelativeItem().Column(c =>
                {
                    c.Item().Text("Booking Details").Bold().FontSize(12);
                    c.Item().Text($"Booking #: {booking.BookingNumber}");
                    c.Item().Text($"Date: {booking.ScheduledAt:dd MMM yyyy HH:mm}");
                    c.Item().Text($"Type: {booking.BookingType}");
                    c.Item().Text($"Status: {booking.Status}");
                });
                row.RelativeItem().Column(c =>
                {
                    c.Item().Text("Customer").Bold().FontSize(12);
                    c.Item().Text(booking.Customer?.FullName ?? "N/A");
                    c.Item().Text(booking.Customer?.Email ?? "");
                    c.Item().Text(booking.Customer?.Phone ?? "");
                });
            });

            col.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten2);

            col.Item().Column(c =>
            {
                c.Item().Text("Trip Details").Bold().FontSize(12);
                c.Item().Text($"Pickup: {booking.PickupAddress}");
                c.Item().Text($"Drop: {booking.DropAddress ?? "N/A"}");
                c.Item().Text($"Cab Type: {booking.CabType?.Name ?? "N/A"}");
                if (booking.ActualDistanceKm.HasValue)
                    c.Item().Text($"Distance: {booking.ActualDistanceKm:F1} km");
                if (booking.StartedAt.HasValue)
                    c.Item().Text($"Started: {booking.StartedAt:dd MMM yyyy HH:mm}");
                if (booking.CompletedAt.HasValue)
                    c.Item().Text($"Completed: {booking.CompletedAt:dd MMM yyyy HH:mm}");
            });

            col.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten2);

            col.Item().Table(table =>
            {
                table.ColumnsDefinition(cols =>
                {
                    cols.RelativeColumn(3);
                    cols.RelativeColumn(1);
                });

                table.Header(h =>
                {
                    h.Cell().Background(Colors.Blue.Darken2).Padding(5)
                        .Text("Description").FontColor(Colors.White).Bold();
                    h.Cell().Background(Colors.Blue.Darken2).Padding(5).AlignRight()
                        .Text("Amount").FontColor(Colors.White).Bold();
                });

                table.Cell().Padding(5).Text("Estimated Fare");
                table.Cell().Padding(5).AlignRight().Text($"₹{booking.EstimatedFare:F2}");

                if (booking.DiscountAmount.HasValue && booking.DiscountAmount > 0)
                {
                    table.Cell().Padding(5).Text("Discount");
                    table.Cell().Padding(5).AlignRight()
                        .Text($"-₹{booking.DiscountAmount:F2}").FontColor(Colors.Green.Darken1);
                }

                if (booking.TaxAmount.HasValue && booking.TaxAmount > 0)
                {
                    table.Cell().Padding(5).Text("GST (5%)");
                    table.Cell().Padding(5).AlignRight()
                        .Text($"+₹{booking.TaxAmount:F2}").FontColor(Colors.Grey.Darken2);
                }

                table.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Total").Bold();
                table.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight()
                    .Text($"₹{(booking.FinalFare ?? booking.EstimatedFare):F2}").Bold().FontSize(12);
            });

            if (booking.Payment != null)
            {
                col.Item().Row(row =>
                {
                    row.RelativeItem().Text($"Payment Method: {booking.Payment.Method}");
                    row.RelativeItem().AlignRight()
                        .Text($"Payment Status: {booking.Payment.Status}").Bold();
                });
            }

            col.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
            col.Item().AlignCenter().Text("Thank you for choosing BookMyCab!")
                .FontSize(12).Bold().FontColor(Colors.Blue.Darken2);
        });
    }
}
