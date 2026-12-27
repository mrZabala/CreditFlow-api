using CreditFlow.Common.Enums;
using CreditFlow.DataAccess;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Http.Json;
using System.Net.Mail;

namespace CreditFlow.BussinesLogic.Workers
{
    public class NotificationDispatcherWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<NotificationDispatcherWorker> _logger;

        public NotificationDispatcherWorker(
            IServiceScopeFactory scopeFactory,
            IConfiguration configuration,
            ILogger<NotificationDispatcherWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _configuration = configuration;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var intervalSeconds = _configuration.GetValue<int>("Workers:NotificationDispatcherIntervalSeconds", 60);
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(15, intervalSeconds)));

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await DispatchBatchAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error ejecutando NotificationDispatcherWorker.");
                }

                await timer.WaitForNextTickAsync(stoppingToken);
            }
        }

        private async Task DispatchBatchAsync(CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CreditFlowDbContext>();
            context.AllowCrossTenantOperations = true;

            var pending = await context.NotificationLogs.IgnoreQueryFilters()
                .Where(n => !n.IsDeleted && (n.Status == "Queued" || n.Status == "Pending"))
                .OrderBy(n => n.CreationDate)
                .Take(25)
                .ToListAsync(ct);

            if (pending.Count == 0) return;

            var smtpHost = _configuration["Smtp:Host"];
            var smtpPort = _configuration.GetValue<int>("Smtp:Port", 587);
            var smtpUser = _configuration["Smtp:User"];
            var smtpPass = _configuration["Smtp:Password"];
            var smtpFrom = _configuration["Smtp:From"] ?? smtpUser;
            var waWebhook = _configuration["Notifications:WhatsAppWebhookUrl"];
            var smsWebhook = _configuration["Notifications:SmsWebhookUrl"];

            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };

            foreach (var item in pending)
            {
                try
                {
                    if (item.Channel == CollectionChannel.Email)
                    {
                        if (string.IsNullOrWhiteSpace(smtpHost) || string.IsNullOrWhiteSpace(smtpFrom))
                        {
                            // Sin SMTP configurado: dejar en Queued sin marcar error fatal
                            continue;
                        }

                        using var client = new SmtpClient(smtpHost, smtpPort)
                        {
                            EnableSsl = _configuration.GetValue<bool>("Smtp:EnableSsl", true),
                            Credentials = !string.IsNullOrWhiteSpace(smtpUser)
                                ? new NetworkCredential(smtpUser, smtpPass)
                                : CredentialCache.DefaultNetworkCredentials
                        };
                        using var msg = new MailMessage(smtpFrom, item.Recipient, item.Subject, item.Message)
                        {
                            IsBodyHtml = false
                        };
                        await client.SendMailAsync(msg, ct);
                        item.Status = "Sent";
                        item.SentAt = DateTime.UtcNow;
                        item.ErrorMessage = null;
                    }
                    else if (item.Channel == CollectionChannel.WhatsApp && !string.IsNullOrWhiteSpace(waWebhook))
                    {
                        var resp = await http.PostAsJsonAsync(waWebhook, new
                        {
                            to = item.Recipient,
                            subject = item.Subject,
                            message = item.Message,
                            tenantId = item.TenantId
                        }, ct);
                        resp.EnsureSuccessStatusCode();
                        item.Status = "Sent";
                        item.SentAt = DateTime.UtcNow;
                        item.ErrorMessage = null;
                    }
                    else if (item.Channel == CollectionChannel.SMS && !string.IsNullOrWhiteSpace(smsWebhook))
                    {
                        var resp = await http.PostAsJsonAsync(smsWebhook, new
                        {
                            to = item.Recipient,
                            message = item.Message,
                            tenantId = item.TenantId
                        }, ct);
                        resp.EnsureSuccessStatusCode();
                        item.Status = "Sent";
                        item.SentAt = DateTime.UtcNow;
                        item.ErrorMessage = null;
                    }
                }
                catch (Exception ex)
                {
                    item.Status = "Failed";
                    item.ErrorMessage = ex.Message.Length > 450 ? ex.Message[..450] : ex.Message;
                    _logger.LogWarning(ex, "Fallo enviando notificación #{Id} por {Channel}", item.Id, item.Channel);
                }
            }

            await context.SaveChangesAsync(ct);
        }
    }
}
