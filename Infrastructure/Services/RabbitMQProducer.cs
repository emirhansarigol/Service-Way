using System.Text;
using Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using RabbitMQ.Client;

namespace Infrastructure.Services;

public class RabbitMQProducer : IMessageProducer
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMQProducer> _logger;

    public RabbitMQProducer(IConfiguration configuration, ILogger<RabbitMQProducer> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public void SendMessage<T>(T message, string queueName)
    {
        var messageId = Guid.NewGuid().ToString();
        var messageType = typeof(T).Name;
        var hostName = _configuration["RabbitMQ:HostName"] ?? "localhost";

        try
        {
            var factory = new ConnectionFactory
            {
                HostName = hostName,
                UserName = _configuration["RabbitMQ:UserName"] ?? "guest",
                Password = _configuration["RabbitMQ:Password"] ?? "guest"
            };

            using var connection = factory.CreateConnection();
            using var channel = connection.CreateModel();

            channel.QueueDeclare(queue: queueName, durable: true, exclusive: false, autoDelete: false, arguments: null);

            var json = JsonConvert.SerializeObject(message);
            var body = Encoding.UTF8.GetBytes(json);

            var properties = channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.MessageId = messageId;

            channel.BasicPublish(
                exchange: "",
                routingKey: queueName,
                basicProperties: properties,
                body: body);

            _logger.LogInformation(
                "RabbitMQ kuyruğuna mesaj gönderildi. Queue: {QueueName}, MessageId: {MessageId}, Type: {MessageType}, Size: {PayloadSizeBytes} bytes",
                queueName,
                messageId,
                messageType,
                body.Length);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "RabbitMQ kuyruğuna mesaj gönderilirken hata oluştu! Host: {RabbitMQHost}, Queue: {QueueName}, MessageId: {MessageId}, Type: {MessageType}",
                hostName,
                queueName,
                messageId,
                messageType);

            throw;
        }
    }
}