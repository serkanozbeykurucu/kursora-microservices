using System.Net;
using System.Text;
using Kursora.EventBus.Messages.Events;

namespace Kursora.Notification.Application.Email;

public static class NotificationEmailComposer
{
    private const string BrandForest = "#1A4D3E";
    private const string BrandChalk = "#F6F7F4";
    private const string BrandInk = "#121412";
    private const string BrandMuted = "#5A635C";
    private const string BrandBorder = "#D5D9D0";
    private const string BrandMark = "#C8F531";
    private const string BrandCard = "#FFFFFF";
    private const string BrandDanger = "#B42318";

    public static string Welcome(string fullName)
    {
        var content = new StringBuilder();
        content.Append(Paragraph($"Hi {Escape(fullName)},"));
        content.Append(Paragraph("Welcome to Kursora — your place to learn from instructors who ship real skills."));
        content.Append(Paragraph("Browse the catalog, pick a course, and start learning today."));
        content.Append(PrimaryNote("Tip: open Kursora and search for a topic you want to master."));

        return Wrap(
            preheader: "Welcome to Kursora. Start exploring courses today.",
            eyebrow: "Welcome",
            heading: "You are in",
            contentHtml: content.ToString());
    }

    public static string OrderCompleted(OrderCompleted message)
    {
        var content = new StringBuilder();
        content.Append(Paragraph($"Hi {Escape(message.UserFullName)},"));
        content.Append(Paragraph("Thanks for your purchase. Your order is confirmed and your courses are ready."));
        content.Append(DetailRow("Order", Escape(message.OrderNumber)));
        content.Append(BuildOrderItemsTable(message));
        content.Append(TotalRow($"{message.TotalAmount:0.00} PLN"));
        content.Append(PrimaryNote("Open My courses in Kursora to start learning."));

        return Wrap(
            preheader: $"Order {message.OrderNumber} is confirmed.",
            eyebrow: "Order confirmed",
            heading: "You are ready to learn",
            contentHtml: content.ToString());
    }

    public static string PaymentFailed(OrderPaymentFailed message)
    {
        var content = new StringBuilder();
        content.Append(Paragraph("We could not complete payment for your order. Your cart was kept so you can try again."));
        content.Append(DetailRow("Order", Escape(message.OrderNumber)));
        content.Append(DetailRow("Reason", Escape(message.Reason), isDanger: true));
        content.Append(PrimaryNote("Return to checkout in Kursora and try another card."));

        return Wrap(
            preheader: $"Payment failed for order {message.OrderNumber}.",
            eyebrow: "Payment failed",
            heading: "Checkout did not go through",
            contentHtml: content.ToString());
    }

    public static string CoursePublished(CoursePublished message)
    {
        var content = new StringBuilder();
        content.Append(Paragraph($"Hi {Escape(message.InstructorName)},"));
        content.Append(Paragraph("Great news — your course is live and visible to students on Kursora."));
        content.Append(DetailRow("Course", Escape(message.Title)));
        content.Append(PrimaryNote("Share the course page so learners can enroll."));

        return Wrap(
            preheader: $"Your course \"{message.Title}\" is live.",
            eyebrow: "Course published",
            heading: "Your course is live",
            contentHtml: content.ToString());
    }

    private static string Wrap(string preheader, string eyebrow, string heading, string contentHtml)
    {
        return $"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
              <meta charset="utf-8" />
              <meta name="viewport" content="width=device-width, initial-scale=1" />
              <title>Kursora</title>
            </head>
            <body style="margin:0;padding:0;background:{BrandChalk};color:{BrandInk};font-family:Segoe UI,Roboto,Helvetica,Arial,sans-serif;">
              <div style="display:none;max-height:0;overflow:hidden;opacity:0;">{Escape(preheader)}</div>
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:{BrandChalk};padding:32px 16px;">
                <tr>
                  <td align="center">
                    <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px;background:{BrandCard};border:1px solid {BrandBorder};border-radius:16px;overflow:hidden;">
                      <tr>
                        <td style="background:{BrandForest};padding:22px 28px;">
                          <table role="presentation" width="100%" cellpadding="0" cellspacing="0">
                            <tr>
                              <td style="font-size:22px;font-weight:700;letter-spacing:-0.02em;color:{BrandChalk};">Kursora</td>
                              <td align="right" style="font-size:12px;font-weight:600;color:{BrandMark};text-transform:uppercase;letter-spacing:0.08em;">{Escape(eyebrow)}</td>
                            </tr>
                          </table>
                        </td>
                      </tr>
                      <tr>
                        <td style="height:4px;background:{BrandMark};font-size:0;line-height:0;">&nbsp;</td>
                      </tr>
                      <tr>
                        <td style="padding:28px;">
                          <h1 style="margin:0 0 18px;font-size:24px;line-height:1.25;font-weight:700;color:{BrandInk};">{Escape(heading)}</h1>
                          {contentHtml}
                        </td>
                      </tr>
                      <tr>
                        <td style="padding:18px 28px 24px;border-top:1px solid {BrandBorder};background:#FBFCF9;">
                          <p style="margin:0;font-size:12px;line-height:1.5;color:{BrandMuted};">This message was sent by Kursora. Learn something new today.</p>
                        </td>
                      </tr>
                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;
    }

    private static string BuildOrderItemsTable(OrderCompleted message)
    {
        var rows = new StringBuilder();
        foreach (var orderItem in message.Items)
        {
            rows.Append(
                $"""
                <tr>
                  <td style="padding:12px 0;border-bottom:1px solid {BrandBorder};font-size:14px;color:{BrandInk};">{Escape(orderItem.Title)}</td>
                  <td align="right" style="padding:12px 0;border-bottom:1px solid {BrandBorder};font-size:14px;font-weight:600;color:{BrandInk};white-space:nowrap;">{orderItem.Price:0.00} PLN</td>
                </tr>
                """);
        }

        return $"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin:8px 0 16px;">
              <tr>
                <td colspan="2" style="padding:0 0 8px;font-size:12px;font-weight:700;letter-spacing:0.06em;text-transform:uppercase;color:{BrandMuted};">Courses</td>
              </tr>
              {rows}
            </table>
            """;
    }

    private static string Paragraph(string text)
    {
        return $"<p style=\"margin:0 0 14px;font-size:15px;line-height:1.6;color:{BrandInk};\">{text}</p>";
    }

    private static string DetailRow(string label, string value, bool isDanger = false)
    {
        var valueColor = isDanger ? BrandDanger : BrandInk;
        return $"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin:0 0 10px;">
              <tr>
                <td style="padding:10px 12px;background:{BrandChalk};border:1px solid {BrandBorder};border-radius:10px;">
                  <div style="font-size:11px;font-weight:700;letter-spacing:0.06em;text-transform:uppercase;color:{BrandMuted};margin-bottom:4px;">{Escape(label)}</div>
                  <div style="font-size:15px;font-weight:600;color:{valueColor};">{value}</div>
                </td>
              </tr>
            </table>
            """;
    }

    private static string TotalRow(string totalText)
    {
        return $"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin:4px 0 18px;">
              <tr>
                <td style="padding:14px 16px;background:{BrandForest};border-radius:10px;">
                  <table role="presentation" width="100%" cellpadding="0" cellspacing="0">
                    <tr>
                      <td style="font-size:13px;font-weight:600;color:{BrandChalk};">Total</td>
                      <td align="right" style="font-size:18px;font-weight:700;color:{BrandMark};">{Escape(totalText)}</td>
                    </tr>
                  </table>
                </td>
              </tr>
            </table>
            """;
    }

    private static string PrimaryNote(string text)
    {
        return $"""
            <p style="margin:18px 0 0;padding:12px 14px;background:{BrandChalk};border-left:4px solid {BrandMark};border-radius:0 8px 8px 0;font-size:14px;line-height:1.5;color:{BrandMuted};">{Escape(text)}</p>
            """;
    }

    private static string Escape(string value)
    {
        return WebUtility.HtmlEncode(value);
    }
}
