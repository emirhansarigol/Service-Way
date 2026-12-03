using System.Diagnostics;
using System.Text;
using Application.DTOs;
using Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Infrastructure.Services;

public class RabbitMQEmailConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMQEmailConsumer> _logger;
    private IConnection? _connection;
    private IModel? _channel;

    public RabbitMQEmailConsumer(
        IServiceProvider serviceProvider,
        IConfiguration configuration,
        ILogger<RabbitMQEmailConsumer> logger)
    {
        _serviceProvider = serviceProvider;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var hostName = _configuration["RabbitMQ:HostName"] ?? "localhost";

        var factory = new ConnectionFactory
        {
            HostName = hostName,
            UserName = _configuration["RabbitMQ:UserName"] ?? "guest",
            Password = _configuration["RabbitMQ:Password"] ?? "guest"
        };

        int retryCount = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                retryCount++;
                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                _channel.QueueDeclare(queue: "email_queue", durable: true, exclusive: false, autoDelete: false, arguments: null);

                _logger.LogInformation(
                    "RabbitMQ bağlantısı kuruldu ve {QueueName} kuyruğu dinlenmeye başlandı. Host: {RabbitMQHost}, Deneme: {RetryCount}",
                    "email_queue",
                    hostName,
                    retryCount);

                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "RabbitMQ henüz hazır değil ({RabbitMQHost}). 5 saniye sonra tekrar denenecek... Deneme: {RetryCount}",
                    hostName,
                    retryCount);

                await Task.Delay(5000, stoppingToken);
            }
        }

        if (_channel == null) return;

        var consumer = new EventingBasicConsumer(_channel);

        consumer.Received += async (model, ea) =>
        {
            var messageId = ea.BasicProperties?.MessageId ?? Guid.NewGuid().ToString();

            using (_logger.BeginScope(new Dictionary<string, object>
            {
                ["MessageId"] = messageId,
                ["DeliveryTag"] = ea.DeliveryTag,
                ["QueueName"] = "email_queue"
            }))
            {
                var stopwatch = Stopwatch.StartNew();

                try
                {
                    var body = ea.Body.ToArray();
                    var message = Encoding.UTF8.GetString(body);
                    var emailDto = JsonConvert.DeserializeObject<EmailNotificationDto>(message);

                    if (emailDto == null)
                    {
                        _logger.LogWarning("Kuyruktan gelen mesaj EmailNotificationDto formatına çevrilemedi (null). Mesaj reddediliyor.");
                        _channel.BasicNack(ea.DeliveryTag, multiple: false, requeue: false);
                        return;
                    }

                    _logger.LogInformation(
                        "E-posta gönderim işlemi başlatıldı. Alıcı: {Recipient}, Konu: {Subject}",
                        emailDto.ToEmail,
                        emailDto.Subject);

                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
                        await emailService.SendEmailAsync(emailDto.ToEmail, emailDto.Subject, emailDto.Body);
                    }

                    _channel.BasicAck(ea.DeliveryTag, multiple: false);
                    stopwatch.Stop();

                    _logger.LogInformation(
                        "E-posta başarıyla gönderildi ve kuyruktan onaylandı (ACK). Alıcı: {Recipient}, Süre: {ElapsedMs} ms",
                        emailDto.ToEmail,
                        stopwatch.ElapsedMilliseconds);
                }
                catch (Exception ex)
                {
                    stopwatch.Stop();

                    _logger.LogError(
                        ex,
                        "E-posta işlenirken hata oluştu! Süre: {ElapsedMs} ms",
                        stopwatch.ElapsedMilliseconds);

                    // Not: Burada BasicNack(requeue: false) yapmazsak mesaj "Unacked" kalır.
                    // Şimdilik sonsuz döngüye girmemesi için mesajı kuyruktan düşürüyoruz.
                    _channel.BasicNack(ea.DeliveryTag, multiple: false, requeue: false);
                }
            }
        };

        _channel.BasicConsume(queue: "email_queue", autoAck: false, consumer: consumer);

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
        }
    }

    public override void Dispose()
    {
        _logger.LogInformation("RabbitMQEmailConsumer kapatılıyor, bağlantılar temizleniyor.");
        _channel?.Close();
        _connection?.Close();
        base.Dispose();
    }
}