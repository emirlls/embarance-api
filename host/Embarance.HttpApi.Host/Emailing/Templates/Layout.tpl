<!DOCTYPE html>
<html lang="{{ L "Email:Language" }}">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <meta name="color-scheme" content="light">
  <meta name="supported-color-schemes" content="light">
  <title>Embarance</title>
</head>
<body style="margin:0;padding:0;background-color:#f6f7f5;-webkit-text-size-adjust:100%;">
  <!-- Mail clients handle <style> blocks unevenly, so everything is inline and laid out with tables. The colours are
       the web client's light theme: petrol #0f4c5c for actions, marker yellow #f2c94c, paper #f6f7f5. The mark is a
       table cell because most clients block SVG. -->
  <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:#f6f7f5;">
    <tr>
      <td align="center" style="padding:32px 16px;">
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="max-width:560px;">
          <tr>
            <td style="padding:0 4px 18px;">
              <table role="presentation" cellpadding="0" cellspacing="0" border="0">
                <tr>
                  <td width="32" height="32" align="center" valign="middle" bgcolor="#0a3540" style="width:32px;height:32px;border-radius:8px;border-bottom:3px solid #f2c94c;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:17px;font-weight:700;line-height:32px;color:#ffffff;">E</td>
                  <td style="padding-left:10px;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:20px;font-weight:700;color:#1b2a33;">Embarance</td>
                </tr>
              </table>
            </td>
          </tr>
          <tr>
            <td style="background-color:#ffffff;border:1px solid #dde2e0;border-top:4px solid #0f4c5c;border-radius:12px;padding:32px 32px 28px;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;color:#1b2a33;">
              {{ content }}
            </td>
          </tr>
          <tr>
            <td align="center" style="padding:18px 8px 0;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:12px;line-height:18px;color:#7b8a93;">
              {{ L "Email:Footer" }}
            </td>
          </tr>
        </table>
      </td>
    </tr>
  </table>
</body>
</html>
