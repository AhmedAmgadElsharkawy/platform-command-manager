
using System.Text;
using CommandService.EventProcessing;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace CommandService.AsyncDataServices;

public class MessageBusSubscriber : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly IEventProcessor _eventProcessor;
    private IConnection _connection;
    private IChannel _channel;
    private string _queueName;

    public MessageBusSubscriber(
        IConfiguration configuration,
        IEventProcessor eventProcessor)
    {
        _configuration = configuration;
        _eventProcessor = eventProcessor;

        InitializeRabbitMQ();
    }

    private void InitializeRabbitMQ()
    {
        var factory = new ConnectionFactory()
        {
            HostName = _configuration["RabbitMQHost"],
            Port = int.Parse(_configuration["RabbitMQPort"])
        };

        _connection = factory.CreateConnectionAsync()
            .GetAwaiter().GetResult();

        _channel = _connection.CreateChannelAsync()
            .GetAwaiter().GetResult();

        _channel.ExchangeDeclareAsync(
            exchange: "trigger",
            type: ExchangeType.Fanout)
            .GetAwaiter().GetResult();

        var queue = _channel.QueueDeclareAsync()
            .GetAwaiter().GetResult();

        _queueName = queue.QueueName;

        _channel.QueueBindAsync(
            queue: _queueName,
            exchange: "trigger",
            routingKey: "")
            .GetAwaiter().GetResult();

        Console.WriteLine("--> Listening on the Message Bus...");

        _connection.ConnectionShutdownAsync += RabbitMQ_ConnectionShutdown;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        stoppingToken.ThrowIfCancellationRequested();

        var consumer = new AsyncEventingBasicConsumer(_channel);

        consumer.ReceivedAsync += (sender, ea) =>
        {
            Console.WriteLine("--> Event Received!");

            var body = ea.Body.ToArray();
            var notificationMessage = Encoding.UTF8.GetString(body);

            _eventProcessor.ProcessEvent(notificationMessage);

            return Task.CompletedTask;
        };

        _channel.BasicConsumeAsync(
            queue: _queueName,
            autoAck: true,
            consumer: consumer)
            .GetAwaiter().GetResult();

        return Task.CompletedTask;
    }

    private Task RabbitMQ_ConnectionShutdown(
        object sender,
        ShutdownEventArgs e)
    {
        Console.WriteLine("--> Connection Shutdown");
        return Task.CompletedTask;
    }

    public override void Dispose()
    {
        Console.WriteLine("--> MessageBus Disposed");

        _channel.Dispose();
        _connection.Dispose();

        base.Dispose();
    }
}
