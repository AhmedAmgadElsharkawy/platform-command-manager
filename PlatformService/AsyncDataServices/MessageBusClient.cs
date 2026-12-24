
using System.Text;
using System.Text.Json;
using PlatformService.Dtos;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace PlatformService.AsyncDataServices;

public class MessageBusClient : IMessageBusClient, IDisposable
{
    private readonly IConnection _connection;
    private readonly IChannel _channel;

    public MessageBusClient(IConfiguration configuration)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMQHost"]
                ?? throw new InvalidOperationException("RabbitMQHost is missing"),
            Port = int.Parse(configuration["RabbitMQPort"]
                ?? throw new InvalidOperationException("RabbitMQPort is missing"))
        };

        try
        {
            _connection = factory.CreateConnectionAsync()
                .GetAwaiter().GetResult();

            _channel = _connection.CreateChannelAsync()
                .GetAwaiter().GetResult();

            _channel.ExchangeDeclareAsync(
                exchange: "trigger",
                type: ExchangeType.Fanout)
                .GetAwaiter().GetResult();

            _connection.ConnectionShutdownAsync += RabbitMQ_ConnectionShutdown;

            Console.WriteLine("--> Connected to MessageBus");
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"--> Could not connect to the Message Bus: {ex.Message}");

            throw;
        }
    }

    public void PublishNewPlatform(PlatformPublishedDto platformPublishedDto)
    {
        var message = JsonSerializer.Serialize(platformPublishedDto);

        if (_connection.IsOpen)
        {
            Console.WriteLine("--> RabbitMQ Connection Open, sending message...");
            SendMessage(message);
        }
        else
        {
            Console.WriteLine("--> RabbitMQ connection is closed, not sending");
        }
    }

    private void SendMessage(string message)
    {
        var body = Encoding.UTF8.GetBytes(message);

        _channel.BasicPublishAsync(
            exchange: "trigger",
            routingKey: "",
            body: body)
            .GetAwaiter().GetResult();

        Console.WriteLine($"--> We have sent {message}");
    }

    public void Dispose()
    {
        Console.WriteLine("--> MessageBus Disposed");

        _channel.Dispose();
        _connection.Dispose();
    }

    private Task RabbitMQ_ConnectionShutdown(
        object sender,
        ShutdownEventArgs e)
    {
        Console.WriteLine("--> RabbitMQ Connection Shutdown");
        return Task.CompletedTask;
    }
}
