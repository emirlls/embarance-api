<h1 style="margin:0 0 16px;font-size:24px;line-height:30px;font-weight:700;color:#1b2a33;">{{ L "Email:PasswordReset:Title" }}</h1>
<p style="margin:0 0 28px;font-size:16px;line-height:24px;color:#4a5a64;">{{ L "Email:PasswordReset:Body" }}</p>
<table role="presentation" cellpadding="0" cellspacing="0" border="0" style="margin:0 0 28px;">
  <tr>
    <td align="center" bgcolor="#0f4c5c" style="border-radius:8px;">
      <a href="{{ model.link | html.escape }}" target="_blank" style="display:inline-block;padding:13px 28px;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:16px;font-weight:600;color:#ffffff;text-decoration:none;border-radius:8px;">{{ L "Email:PasswordReset:Button" }}</a>
    </td>
  </tr>
</table>
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin:0 0 24px;">
  <tr>
    <td style="background-color:#fbefc4;border-left:4px solid #f2c94c;border-radius:6px;padding:12px 16px;font-size:14px;line-height:21px;color:#4a5a64;">
      {{ L "Email:PasswordReset:Validity" model.valid_hours }}
    </td>
  </tr>
</table>
<p style="margin:0;font-size:14px;line-height:21px;color:#7b8a93;">{{ L "Email:PasswordReset:NotYou" }}</p>
