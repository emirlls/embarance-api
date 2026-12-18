{{ if model.is_new_account }}
<h1 style="margin:0 0 16px;font-size:24px;line-height:30px;font-weight:700;color:#1b2a33;">{{ L "Email:MemberWelcome:NewAccountTitle" }}</h1>
{{ else }}
<h1 style="margin:0 0 16px;font-size:24px;line-height:30px;font-weight:700;color:#1b2a33;">{{ L "Email:MemberWelcome:Title" }}</h1>
{{ end }}
<!-- The introduction is localized with the names already HTML-encoded by the mailer. -->
<p style="margin:0 0 20px;font-size:16px;line-height:24px;color:#4a5a64;">{{ model.introduction }}</p>
{{ if model.is_new_account }}
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin:0 0 24px;">
  <tr>
    <td style="background-color:#e3eef0;border-left:4px solid #0f4c5c;border-radius:6px;padding:12px 16px;font-size:14px;line-height:21px;color:#4a5a64;">
      {{ L "Email:MemberWelcome:UserName" }} <strong style="color:#1b2a33;">{{ model.user_name | html.escape }}</strong><br>
      {{ L "Email:MemberWelcome:Password" }} <a href="{{ model.forgot_password_link | html.escape }}" target="_blank" style="color:#0f4c5c;">{{ L "Email:MemberWelcome:ChoosePassword" }}</a>
    </td>
  </tr>
</table>
{{ else }}
<p style="margin:0 0 24px;font-size:15px;line-height:23px;color:#4a5a64;">{{ L "Email:MemberWelcome:PickOrganization" }}</p>
{{ end }}
<table role="presentation" cellpadding="0" cellspacing="0" border="0" style="margin:0 0 8px;">
  <tr>
    <td align="center" bgcolor="#0f4c5c" style="border-radius:8px;">
      <a href="{{ model.sign_in_link | html.escape }}" target="_blank" style="display:inline-block;padding:13px 28px;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:16px;font-weight:600;color:#ffffff;text-decoration:none;border-radius:8px;">{{ L "Email:MemberWelcome:Button" }}</a>
    </td>
  </tr>
</table>
