using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;
using NissensSync.Core.Models;

namespace NissensSync.Worker.Services;

public class EmailNotificationService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailNotificationService> _logger;

    public EmailNotificationService(IConfiguration config, ILogger<EmailNotificationService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendSyncSummaryAsync(SyncState state, int totalAltas, int totalBajas, CancellationToken ct = default)
    {
        try
        {
            var smtpHost = _config["Email:SmtpHost"];
            var smtpPort = int.Parse(_config["Email:SmtpPort"] ?? "587");
            var smtpUser = _config["Email:SmtpUser"];
            var smtpPassword = _config["Email:SmtpPassword"];
            var fromAddress = _config["Email:FromAddress"];
            var fromName = _config["Email:FromName"] ?? "NissensSync";
            var toAddress = _config["Email:ToAddress"];

            if (string.IsNullOrWhiteSpace(smtpHost) || string.IsNullOrWhiteSpace(toAddress))
            {
                _logger.LogWarning("Configuración de email incompleta, se omite el envío de notificación.");
                return;
            }

            var estado = state.Success ? "✅ ÉXITO" : "❌ FALLO";
            var asunto = $"NissensSync - {estado} - {state.ExecutedAt:yyyy-MM-dd HH:mm}";

            var cuerpo = $"""
                Resumen de sincronización NissensSync → RecambioFácil

                Fecha/hora: {state.ExecutedAt:yyyy-MM-dd HH:mm:ss} UTC
                Resultado: {estado}
                Artículos procesados: {state.ItemsSynced}
                  - Altas/modificaciones: {totalAltas}
                  - Bajas (stock=0): {totalBajas}

                {(state.Success ? "" : $"Error: {state.ErrorMessage}")}
                """;

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(fromName, fromAddress));
            message.To.Add(MailboxAddress.Parse(toAddress));
            message.Subject = asunto;
            message.Body = new TextPart("plain") { Text = cuerpo };

            using var client = new SmtpClient();
            await client.ConnectAsync(smtpHost, smtpPort, SecureSocketOptions.StartTls, ct);
            await client.AuthenticateAsync(smtpUser, smtpPassword, ct);
            await client.SendAsync(message, ct);
            await client.DisconnectAsync(true, ct);

            _logger.LogInformation("Notificación de sync enviada a {ToAddress}", toAddress);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar la notificación por email (no crítico, el sync continúa)");
        }
    }
}