using System.Text;
using Application.DTOs;
using Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Infrastructure.Services;

public class RabbitMQEmailConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;
    private IConnection? _connection;
    private IModel? _channel;

    public RabbitMQEmailConsumer(IServiceProvider serviceProvider, IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _configuration = configuration;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Ortam değişkeninden (Docker .env) oku, yoksa yerel "localhost" kullan
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMQ:HostName"] ?? "localhost",
            UserName = _configuration["RabbitMQ:UserName"] ?? "guest",
            Password = _configuration["RabbitMQ:Password"] ?? "guest"
        };

        // Docker'da RabbitMQ'nun tamamen açılmasını beklemek için Retry döngüsü
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                _channel.QueueDeclare(queue: "email_queue", durable: true, exclusive: false, autoDelete: false, arguments: null);
                Console.WriteLine("--> RabbitMQ bağlantısı başarıyla kuruldu ve kuyruk dinleniyor.");
                break; // Bağlantı başarılıysa döngüden çık
            }
            catch (Exception)
            {
                Console.WriteLine("--> RabbitMQ henüz hazır değil, 5 saniye sonra tekrar denenecek...");
                await Task.Delay(5000, stoppingToken);
            }
        }

        if (_channel == null) return;

        var consumer = new EventingBasicConsumer(_channel);
        
        consumer.Received += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            var emailDto = JsonConvert.DeserializeObject<EmailNotificationDto>(message);

            if (emailDto != null)
            {
                using (var scope = _serviceProvider.CreateScope())
                {
                    var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
                    
                    try
                    {
                        await emailService.SendEmailAsync(emailDto.ToEmail, emailDto.Subject, emailDto.Body);
                        _channel.BasicAck(ea.DeliveryTag, false);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Mail gönderim hatası: {ex.Message}");
                    }
                }
            }
        };

        _channel.BasicConsume(queue: "email_queue", autoAck: false, consumer: consumer);

        // Servisin kapanmaması ve arka planda dinlemeye devam etmesi için:
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
        }
    }

    public override void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
        base.Dispose();
    }
}