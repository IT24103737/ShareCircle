using System.Net;

namespace ShareCircle.Application.Templates;

public static class EmailTemplates
{
    public static string PasswordRecovery(string firstName, string code, int expirationMinutes)
    {
        var safeName = WebUtility.HtmlEncode(firstName);
        var safeCode = WebUtility.HtmlEncode(code);

        return $"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
                <meta charset="UTF-8">
                <meta name="viewport" content="width=device-width, initial-scale=1.0">
                <title>Reset your ShareCircle password</title>
            </head>
            <body style="margin:0;padding:24px;background:#f1f5f9;font-family:Arial,sans-serif;color:#0f172a;">
                <div style="max-width:520px;margin:auto;padding:24px;background:#ffffff;border-radius:12px;">
                    <h1 style="color:#047857;">ShareCircle</h1>
                    <h2>Reset your password</h2>
                    <p>Hi {safeName},</p>
                    <p>Use this one-time code to reset your ShareCircle password.</p>
                    <p style="padding:16px;background:#ecfdf5;word-break:break-all;"><code>{safeCode}</code></p>
                    <p>The code expires in {expirationMinutes} minutes. Keep it private.</p>
                    <p>If you did not request a password reset, you can ignore this email.</p>
                </div>
            </body>
            </html>
            """;
    }

    public static string EmailVerification(
        string firstName,
        string code,
        int expirationMinutes)
    {
        var safeName = WebUtility.HtmlEncode(firstName);
        var safeCode = WebUtility.HtmlEncode(code);

        return $"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
                <meta charset="UTF-8">
                <meta name="viewport"
                      content="width=device-width, initial-scale=1.0">
                <title>Verify your ShareCircle account</title>
            </head>

            <body style="margin:0;padding:24px;background:#f1f5f9;
                         font-family:Arial,sans-serif;color:#0f172a;">

                <table role="presentation" width="100%"
                       cellspacing="0" cellpadding="0">

                    <tr>
                        <td align="center">

                            <table role="presentation" width="100%"
                                   cellspacing="0" cellpadding="0"
                                   style="max-width:520px;background:#ffffff;
                                          border-radius:16px;overflow:hidden;">

                                <tr>
                                    <td style="background:#0f172a;
                                               padding:32px;text-align:center;">

                                        <h1 style="color:#34d399;margin:0;">
                                            ShareCircle
                                        </h1>

                                        <p style="color:#cbd5e1;
                                                  margin:10px 0 0;">
                                            Share More. Waste Less.
                                        </p>

                                    </td>
                                </tr>

                                <tr>
                                    <td style="padding:32px;">

                                        <h2 style="margin-top:0;">
                                            Verify your email
                                        </h2>

                                        <p>Hi {safeName},</p>

                                        <p style="line-height:1.7;">
                                            Welcome to ShareCircle!
                                            Use the verification code below
                                            to confirm your email address.
                                        </p>

                                        <div style="background:#ecfdf5;
                                                    border:1px solid #a7f3d0;
                                                    border-radius:12px;
                                                    padding:24px;
                                                    margin:24px 0;
                                                    text-align:center;">

                                            <span style="font-size:36px;
                                                         font-weight:bold;
                                                         letter-spacing:8px;
                                                         color:#047857;">
                                                {safeCode}
                                            </span>

                                        </div>

                                        <p style="line-height:1.7;">
                                            This code expires in
                                            <strong>
                                                {expirationMinutes} minutes.
                                            </strong>
                                        </p>

                                        <p style="color:#64748b;
                                                  font-size:14px;
                                                  line-height:1.7;">
                                            Never share this verification code
                                            with anyone. If you did not create
                                            a ShareCircle account, you can
                                            safely ignore this email.
                                        </p>

                                        <p>
                                            Thank you,<br>
                                            The ShareCircle Team
                                        </p>

                                    </td>
                                </tr>

                                <tr>
                                    <td style="background:#f8fafc;
                                               padding:20px;
                                               text-align:center;
                                               color:#64748b;
                                               font-size:12px;">

                                        ShareCircle &copy; {DateTime.UtcNow.Year}
                                        <br>
                                        Building a more sustainable community.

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
}
