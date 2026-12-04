namespace Puente.Api.Services;

public static class EmailTemplates
{
    private const string SecurityNotice =
        "No compartas este código con nadie. El equipo de Puente nunca te lo pedirá por correo, "
        + "teléfono, WhatsApp ni redes sociales.";

    public static EmailContent VerificationCode(string code, int expiryMinutes)
    {
        return BuildCodeEmail(
            subject: "Tu código de verificación de Puente",
            preheader: $"Tu código de verificación vence en {expiryMinutes} minutos.",
            heading: "Verifica tu correo",
            intro: "Usa este código para activar tu cuenta y empezar a conectar con oportunidades.",
            code: code,
            expiryMinutes: expiryMinutes,
            closing: "Si no creaste una cuenta en Puente, puedes ignorar este mensaje.");
    }

    public static EmailContent PasswordResetCode(string code, int expiryMinutes)
    {
        return BuildCodeEmail(
            subject: "Tu código para restablecer la contraseña de Puente",
            preheader: $"Tu código para restablecer la contraseña vence en {expiryMinutes} minutos.",
            heading: "Restablece tu contraseña",
            intro: "Recibimos una solicitud para cambiar tu contraseña. Ingresa este código en Puente para continuar.",
            code: code,
            expiryMinutes: expiryMinutes,
            closing: "Si no solicitaste el cambio, ignora este mensaje; tu contraseña actual sigue funcionando.");
    }

    public static EmailContent StudentVerificationCode(string code, int expiryMinutes)
    {
        return BuildCodeEmail(
            subject: "Verifica tu condición de estudiante en Puente",
            preheader: $"Tu código de verificación de estudiante vence en {expiryMinutes} minutos.",
            heading: "Verifica tu condición de estudiante",
            intro: "Usa este código para confirmar que controlas tu correo institucional y completar la verificación de tu perfil.",
            code: code,
            expiryMinutes: expiryMinutes,
            closing: "Si no solicitaste esta verificación, puedes ignorar este mensaje.");
    }

    private static EmailContent BuildCodeEmail(
        string subject,
        string preheader,
        string heading,
        string intro,
        string code,
        int expiryMinutes,
        string closing)
    {
        var plainText =
            $"{heading}\n\n"
            + $"{intro}\n\n"
            + $"Tu código es {code}. Vence en {expiryMinutes} minutos y solo puede usarse una vez.\n\n"
            + $"{SecurityNotice}\n\n"
            + $"{closing}";

        var html = $"""
            <!doctype html>
            <html lang="es">
              <head>
                <meta charset="utf-8" />
                <meta name="viewport" content="width=device-width, initial-scale=1" />
                <title>{subject}</title>
              </head>
              <body style="margin:0;padding:0;background:#f7f5ef;">
                <div style="display:none;font-size:1px;line-height:1px;max-height:0;max-width:0;opacity:0;overflow:hidden;color:#f7f5ef;">
                  {preheader}
                </div>
                <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" bgcolor="#f7f5ef" style="background:#f7f5ef;">
                  <tr>
                    <td align="center" style="padding:32px 16px;">
                      <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="max-width:560px;width:100%;">
                        <tr>
                          <td style="padding:0 8px 18px;">
                            <table role="presentation" cellspacing="0" cellpadding="0" border="0">
                              <tr>
                                <td width="40" valign="middle">
                                  <div style="width:38px;height:38px;border-radius:12px;background:#0e7c66;color:#ffffff;font-family:Arial,Helvetica,sans-serif;font-size:21px;font-weight:700;line-height:38px;text-align:center;">P</div>
                                </td>
                                <td valign="middle" style="padding-left:12px;">
                                  <p style="margin:0;font-family:Arial,Helvetica,sans-serif;font-size:17px;font-weight:700;color:#102521;">Puente</p>
                                  <p style="margin:2px 0 0;font-family:Arial,Helvetica,sans-serif;font-size:10px;letter-spacing:2px;text-transform:uppercase;color:#667873;">Talento estudiantil</p>
                                </td>
                              </tr>
                            </table>
                          </td>
                        </tr>

                        <tr>
                          <td bgcolor="#ffffff" style="background:#ffffff;border:1px solid #e3ded2;border-radius:20px;padding:36px 32px;">
                            <p style="margin:0 0 10px;font-family:Arial,Helvetica,sans-serif;font-size:11px;letter-spacing:2px;text-transform:uppercase;color:#0e7c66;font-weight:700;">Seguridad</p>
                            <h1 style="margin:0 0 14px;font-family:Georgia,'Times New Roman',serif;font-size:27px;line-height:1.25;color:#102521;font-weight:700;">{heading}</h1>
                            <p style="margin:0 0 24px;font-family:Arial,Helvetica,sans-serif;font-size:15px;line-height:1.65;color:#2b3f3a;">{intro}</p>

                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" bgcolor="#d7efe8" style="background:#d7efe8;border:1px solid #b9e0d5;border-radius:14px;">
                              <tr>
                                <td style="padding:22px 16px;text-align:center;">
                                  <p style="margin:0 0 8px;font-family:Arial,Helvetica,sans-serif;font-size:10px;letter-spacing:2px;text-transform:uppercase;color:#0a5d4d;font-weight:700;">Tu código</p>
                                  <p style="margin:0;font-family:'Courier New',Courier,monospace;font-size:34px;line-height:1.2;letter-spacing:10px;font-weight:700;color:#102521;">{code}</p>
                                </td>
                              </tr>
                            </table>

                            <p style="margin:14px 0 0;font-family:Arial,Helvetica,sans-serif;font-size:13px;line-height:1.5;color:#667873;text-align:center;">Vence en {expiryMinutes} minutos y solo puede usarse una vez.</p>

                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" bgcolor="#fdf0d2" style="margin-top:26px;background:#fdf0d2;border-left:4px solid #f2b441;border-radius:0 12px 12px 0;">
                              <tr>
                                <td style="padding:16px 18px;">
                                  <p style="margin:0 0 6px;font-family:Arial,Helvetica,sans-serif;font-size:14px;line-height:1.4;font-weight:700;color:#102521;">No compartas este código con nadie.</p>
                                  <p style="margin:0;font-family:Arial,Helvetica,sans-serif;font-size:13px;line-height:1.6;color:#2b3f3a;">El equipo de Puente nunca te lo pedirá por correo, teléfono, WhatsApp ni redes sociales.</p>
                                </td>
                              </tr>
                            </table>

                            <p style="margin:26px 0 0;font-family:Arial,Helvetica,sans-serif;font-size:13px;line-height:1.6;color:#667873;">{closing}</p>
                          </td>
                        </tr>

                        <tr>
                          <td style="padding:20px 8px 0;text-align:center;">
                            <p style="margin:0 0 4px;font-family:Arial,Helvetica,sans-serif;font-size:12px;line-height:1.5;color:#667873;">Este correo se envió automáticamente; no respondas a este mensaje.</p>
                            <p style="margin:0;font-family:Arial,Helvetica,sans-serif;font-size:11px;line-height:1.5;color:#9aa8a3;">Puente · Proyecto de integración INACAP · Chile</p>
                          </td>
                        </tr>
                      </table>
                    </td>
                  </tr>
                </table>
              </body>
            </html>
            """;

        return new EmailContent(subject, plainText, html);
    }
}
