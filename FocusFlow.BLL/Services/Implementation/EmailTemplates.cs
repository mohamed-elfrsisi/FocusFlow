using System.Net;

namespace FocusFlow.BLL.Services.Implementation;

public static class EmailTemplates
{
    /// <summary>Content-ID used for the inline logo attached by <see cref="EmailService"/>.</summary>
    public const string LogoContentId = "focusflow-logo";

    private const string Font = "'Inter','Segoe UI',Arial,Helvetica,sans-serif";

    /// <summary>
    /// Builds the email HTML that asks the user to verify their email address.
    /// </summary>
    public static string Verification(string fullName, string link)
    {
        try
        {
            var safeName = WebUtility.HtmlEncode(fullName);

            return Layout(
                "Verify your email address",
                "Confirm your email to activate your FocusFlow account.",
                $$"""
                <p style="margin:0 0 16px;font-family:{{Font}};font-size:15px;line-height:24px;color:#1F2033;font-weight:600;">Hi {{safeName}},</p>
                <p style="margin:0 0 16px;font-family:{{Font}};font-size:15px;line-height:24px;color:#3A3B52;">Welcome to FocusFlow — your space to study together and stay focused. You're one step away from getting started; please confirm your email address to activate your account.</p>
                {{Button("Verify my email", link)}}
                {{Notice("This verification link expires in 24 hours and can only be used once.")}}
                {{FallbackLink(link)}}
                """);
        }
        catch (FocusFlow.BLL.Exception.AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Builds the email HTML that asks the user to choose a new password.
    /// </summary>
    public static string ResetPassword(string fullName, string link)
    {
        try
        {
            var safeName = WebUtility.HtmlEncode(fullName);

            return Layout(
                "Reset your password",
                "Reset the password for your FocusFlow account.",
                $$"""
                <p style="margin:0 0 16px;font-family:{{Font}};font-size:15px;line-height:24px;color:#1F2033;font-weight:600;">Hi {{safeName}},</p>
                <p style="margin:0 0 16px;font-family:{{Font}};font-size:15px;line-height:24px;color:#3A3B52;">We received a request to reset the password for your FocusFlow account. Click the button below to choose a new password.</p>
                {{Button("Choose a new password", link)}}
                {{Notice("This link expires in 1 hour. If you didn't request a password reset, no action is needed — your password will remain unchanged.")}}
                {{FallbackLink(link)}}
                """);
        }
        catch (FocusFlow.BLL.Exception.AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Builds the email HTML that tells a team member a focus session has started.
    /// </summary>
    public static string SessionStarted(string fullName, string starterName, string teamName, string link)
    {
        try
        {
            var safeName = WebUtility.HtmlEncode(fullName);
            var safeStarter = WebUtility.HtmlEncode(starterName);
            var safeTeam = WebUtility.HtmlEncode(teamName);

            return Layout(
                "A team focus session has started",
                $"{starterName} started a focus session in {teamName}.",
                $$"""
                <p style="margin:0 0 16px;font-family:{{Font}};font-size:15px;line-height:24px;color:#1F2033;font-weight:600;">Hi {{safeName}},</p>
                <p style="margin:0 0 20px;font-family:{{Font}};font-size:15px;line-height:24px;color:#3A3B52;"><strong style="color:#1F2033;">{{safeStarter}}</strong> just started a focus session in <strong style="color:#1F2033;">{{safeTeam}}</strong>. Join your team and stay focused together.</p>
                {{SessionDetails(safeTeam, safeStarter)}}
                {{Button("Enter session", link)}}
                {{Notice("You're receiving this because you're a member of this team and email notifications are enabled.")}}
                """);
        }
        catch (FocusFlow.BLL.Exception.AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    private static string Button(string label, string href) => $$"""
        <table role="presentation" cellpadding="0" cellspacing="0" border="0" class="btn" style="margin:28px 0;">
          <tr>
            <td align="center" bgcolor="#5B5BD6" style="border-radius:10px;background-color:#5B5BD6;background-image:linear-gradient(135deg,#5B5BD6,#8A5CF6);">
              <a href="{{WebUtility.HtmlEncode(href)}}" target="_blank" rel="noopener" style="display:inline-block;padding:14px 28px;font-family:{{Font}};font-size:15px;font-weight:700;line-height:20px;color:#FFFFFF;text-decoration:none;border-radius:10px;">{{WebUtility.HtmlEncode(label)}}</a>
            </td>
          </tr>
        </table>
        """;

    private static string Notice(string text) => $$"""
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin:0 0 24px;">
          <tr>
            <td style="background-color:#EEEEFC;border-left:4px solid #5B5BD6;border-radius:8px;padding:14px 16px;font-family:{{Font}};font-size:13px;line-height:20px;color:#4747B8;">
              {{WebUtility.HtmlEncode(text)}}
            </td>
          </tr>
        </table>
        """;

    private static string SessionDetails(string safeTeam, string safeStarter) => $$"""
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin:0 0 4px;background-color:#F7F7FB;border:1px solid #E4E4EE;border-radius:10px;">
          <tr>
            <td style="padding:14px 16px 6px;font-family:{{Font}};font-size:13px;line-height:20px;color:#6B6C85;">Team</td>
            <td align="right" style="padding:14px 16px 6px;font-family:{{Font}};font-size:13px;line-height:20px;font-weight:600;color:#1F2033;">{{safeTeam}}</td>
          </tr>
          <tr>
            <td style="padding:0 16px 14px;font-family:{{Font}};font-size:13px;line-height:20px;color:#6B6C85;">Started by</td>
            <td align="right" style="padding:0 16px 14px;font-family:{{Font}};font-size:13px;line-height:20px;font-weight:600;color:#1F2033;">{{safeStarter}}</td>
          </tr>
        </table>
        """;

    private static string FallbackLink(string link) => $$"""
        <p style="margin:24px 0 6px;font-family:{{Font}};font-size:12px;line-height:18px;color:#6B6C85;">If the button above doesn't work, copy and paste this link into your browser:</p>
        <p style="margin:0;font-family:{{Font}};font-size:12px;line-height:18px;word-break:break-all;"><a href="{{WebUtility.HtmlEncode(link)}}" target="_blank" rel="noopener" style="color:#5B5BD6;text-decoration:underline;">{{WebUtility.HtmlEncode(link)}}</a></p>
        """;

    private static string BrandMark() =>
        $$"""<td width="40" height="40" align="center" valign="middle" style="width:40px;height:40px;"><img src="cid:{{LogoContentId}}" width="40" height="40" alt="FocusFlow" style="display:block;width:40px;height:40px;border:0;outline:none;text-decoration:none;border-radius:11px;"></td>""";

    private static string Layout(string title, string previewText, string body)
    {
        return $$"""
        <!doctype html>
        <html lang="en" xmlns="http://www.w3.org/1999/xhtml" xmlns:v="urn:schemas-microsoft-com:vml" xmlns:o="urn:schemas-microsoft-com:office:office">
        <head>
          <meta charset="utf-8">
          <meta name="viewport" content="width=device-width, initial-scale=1">
          <meta http-equiv="X-UA-Compatible" content="IE=edge">
          <meta name="x-apple-disable-message-reformatting">
          <meta name="color-scheme" content="light only">
          <meta name="supported-color-schemes" content="light only">
          <title>{{WebUtility.HtmlEncode(title)}}</title>
          <!--[if mso]>
          <noscript><xml><o:OfficeDocumentSettings><o:PixelsPerInch>96</o:PixelsPerInch></o:OfficeDocumentSettings></xml></noscript>
          <![endif]-->
          <style>
            html,body{margin:0;padding:0;width:100%;background-color:#F7F7FB;}
            body{-webkit-text-size-adjust:100%;-ms-text-size-adjust:100%;}
            table{border-collapse:collapse;}
            img{border:0;outline:none;text-decoration:none;-ms-interpolation-mode:bicubic;}
            a{color:#5B5BD6;}
            @media only screen and (max-width:620px){
              .wrapper{padding:20px 12px !important;}
              .header{padding:26px 22px 0 !important;}
              .content{padding:20px 22px 32px !important;}
              .footer{padding:22px 22px !important;}
              .title{font-size:22px !important;line-height:30px !important;}
              .btn a{display:block !important;width:100% !important;box-sizing:border-box !important;}
            }
          </style>
        </head>
        <body style="margin:0;padding:0;background-color:#F7F7FB;">
          <div style="display:none;max-height:0;overflow:hidden;opacity:0;color:transparent;font-size:1px;line-height:1px;">{{WebUtility.HtmlEncode(previewText)}}</div>
          <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:#F7F7FB;">
            <tr>
              <td align="center" class="wrapper" style="padding:40px 16px;">
                <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="max-width:600px;width:100%;background-color:#FFFFFF;border:1px solid #E4E4EE;border-radius:16px;overflow:hidden;">
                  <tr>
                    <td style="height:5px;background-color:#5B5BD6;background-image:linear-gradient(90deg,#5B5BD6,#8A5CF6);font-size:0;line-height:0;">&nbsp;</td>
                  </tr>
                  <tr>
                    <td class="header" style="padding:32px 40px 0;">
                      <table role="presentation" cellpadding="0" cellspacing="0" border="0">
                        <tr>
                          {{BrandMark()}}
                          <td style="padding-left:12px;font-family:{{Font}};font-size:20px;font-weight:700;letter-spacing:-0.2px;color:#1F2033;">Focus<span style="color:#5B5BD6;">Flow</span></td>
                        </tr>
                      </table>
                    </td>
                  </tr>
                  <tr>
                    <td class="content" style="padding:24px 40px 40px;">
                      <h1 class="title" style="margin:0 0 18px;font-family:{{Font}};font-size:24px;line-height:32px;font-weight:700;color:#1F2033;">{{WebUtility.HtmlEncode(title)}}</h1>
                      {{body}}
                    </td>
                  </tr>
                  <tr>
                    <td class="footer" style="padding:24px 40px;background-color:#FAFAFD;border-top:1px solid #E4E4EE;">
                      <p style="margin:0 0 4px;font-family:{{Font}};font-size:13px;line-height:20px;font-weight:700;color:#1F2033;">FocusFlow</p>
                      <p style="margin:0 0 14px;font-family:{{Font}};font-size:12px;line-height:18px;color:#6B6C85;">Study together. Stay focused.</p>
                      <p style="margin:0 0 14px;font-family:{{Font}};font-size:12px;line-height:18px;color:#6B6C85;">You're receiving this email because you have a FocusFlow account. If you didn't expect this message, you can safely ignore it.</p>
                      <p style="margin:0;font-family:{{Font}};font-size:12px;line-height:18px;color:#9AA0AE;">&copy; {{System.DateTime.UtcNow.Year}} FocusFlow. All rights reserved.</p>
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
