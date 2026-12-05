using System.Net.Mail;

using ArchLucid.Core.Notifications.Email;
using ArchLucid.Persistence.Notifications.Email;

namespace ArchLucid.Persistence.Tests.Notifications.Email;

[Trait("Category", "Unit")]
[Trait("Suite", "Persistence")]
public sealed class SmtpEmailProviderMimeTests
{
    [Fact]
    public void Multipart_message_places_plain_text_before_preferred_html()
    {
        string mime = WriteMimeWithLocalPickup("Plain version");

        Assert.Contains("Content-Type: multipart/alternative", mime, StringComparison.OrdinalIgnoreCase);
        int plain = mime.IndexOf("Content-Type: text/plain", StringComparison.OrdinalIgnoreCase);
        int html = mime.IndexOf("Content-Type: text/html", StringComparison.OrdinalIgnoreCase);
        Assert.True(plain >= 0 && html > plain, "The plain fallback must precede the preferred HTML part.");
    }

    [Fact]
    public void Html_only_message_remains_single_part()
    {
        string mime = WriteMimeWithLocalPickup(null);

        Assert.Contains("Content-Type: text/html", mime, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Content-Type: multipart/alternative", mime, StringComparison.OrdinalIgnoreCase);
    }

    private static string WriteMimeWithLocalPickup(string? textBody)
    {
        string pickupPath = Directory.CreateTempSubdirectory("archlucid-smtp-").FullName;

        try
        {
            EmailMessage message = new()
            {
                To = "test@example.invalid",
                Subject = "Local MIME fixture",
                HtmlBody = "<p>HTML version</p>",
                TextBody = textBody,
                IdempotencyKey = "local-mime",
            };
            using MailMessage mail = new("test@example.invalid", message.To) { Subject = message.Subject };
            SmtpEmailProvider.SetMessageBody(mail, message);

#pragma warning disable CA1416, SYSLIB0014 // The production provider uses the same MIME writer; pickup never uses a network.
            using SmtpClient smtp = new()
            {
                DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
                PickupDirectoryLocation = pickupPath,
            };
            smtp.Send(mail);
#pragma warning restore CA1416, SYSLIB0014

            return File.ReadAllText(Assert.Single(Directory.GetFiles(pickupPath)));
        }
        finally
        {
            Directory.Delete(pickupPath, recursive: true);
        }
    }
}
