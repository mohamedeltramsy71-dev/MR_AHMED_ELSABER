using LmsPlatform.Application.DTOs.Certificates;
using LmsPlatform.Application.Interfaces;
using QRCoder;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace LmsPlatform.Infrastructure.Services;

public class CertificatePdfGenerator : ICertificatePdfGenerator
{
    private const string Font = "Cairo";
    private const string Primary = "#1E3A8A";
    private const string Accent = "#93C5FD";

    private static readonly object Lock = new();
    private static bool _initialized;

    public byte[] Generate(CertificateData d)
    {
        EnsureInitialized();
        var qr = BuildQr(d.VerifyUrl);

        return Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(24);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(t => t.FontFamily(Font).FontSize(14).FontColor(Colors.Grey.Darken3));
                page.ContentFromRightToLeft();

                page.Content()
                    .Border(3).BorderColor(Primary)
                    .Padding(6)
                    .Border(1).BorderColor(Accent)
                    .Padding(24)
                    .Column(col =>
                    {
                        col.Spacing(6);

                        col.Item().AlignCenter().Text(d.PlatformName).FontSize(18).FontColor(Primary).Bold();
                        col.Item().AlignCenter().Text("شهادة إتمام").FontSize(44).FontColor(Primary).Bold();

                        col.Item().PaddingTop(8).AlignCenter().Text("تشهد المنصة بأن الطالب").FontSize(16);
                        col.Item().AlignCenter().Text(d.StudentName).FontSize(34).FontColor(Primary).Bold();

                        col.Item().PaddingTop(6).AlignCenter().Text("قد أتمّ بنجاح كورس").FontSize(16);
                        col.Item().AlignCenter().Text(d.CourseTitle).FontSize(26).Bold();

                        col.Item().PaddingTop(10).Row(row =>
                        {
                            // اليمين (RTL): التاريخ والرقم
                            row.RelativeItem().AlignRight().Column(c =>
                            {
                                c.Item().Text($"التاريخ: {d.IssuedAt:yyyy/MM/dd}");
                                c.Item().Text($"رقم الشهادة: {d.CertificateNumber}").FontSize(12);
                            });

                            // المنتصف: توقيع المدرس
                            row.RelativeItem().AlignCenter().Column(c =>
                            {
                                c.Item().Width(160).PaddingTop(28).LineHorizontal(1).LineColor(Colors.Grey.Darken2);
                                c.Item().AlignCenter().Text(d.TeacherName).Bold();
                                c.Item().AlignCenter().Text("المدرس").FontSize(11).FontColor(Colors.Grey.Darken1);
                            });

                            // اليسار: QR للتحقق
                            row.RelativeItem().AlignLeft().Column(c =>
                            {
                                c.Item().Width(90).Height(90).Image(qr).FitArea();
                                c.Item().Width(90).AlignCenter().Text("امسح للتحقق").FontSize(9);
                            });
                        });
                    });
            });
        }).GeneratePdf();
    }

    private static byte[] BuildQr(string url)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(data).GetGraphic(12);
    }

    private static void EnsureInitialized()
    {
        if (_initialized) return;

        lock (Lock)
        {
            if (_initialized) return;

            // ترخيص Community: راجع شروطه قبل الإنتاج
            QuestPDF.Settings.License = LicenseType.Community;

            var dir = Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts");
            foreach (var file in new[] { "Cairo-Regular.ttf", "Cairo-Bold.ttf" })
            {
                var path = Path.Combine(dir, file);
                if (!File.Exists(path))
                    throw new InvalidOperationException($"خط الشهادة غير موجود: {path}");

                using var stream = File.OpenRead(path);
                FontManager.RegisterFontFromStream(stream);
            }

            _initialized = true;
        }
    }
}