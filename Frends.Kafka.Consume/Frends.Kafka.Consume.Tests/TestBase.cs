using System.Net.Http.Headers;
using System.Text;
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using dotenv.net;
using Frends.Kafka.Consume.Definitions;
using NUnit.Framework;

namespace Frends.Kafka.Consume.Tests;

/*
    Using cloud Confluent Kafka. Set your own configs in .env file.

    Basic testing with docker:
    Run command 'docker-compose up -d' in .\Frends.Kafka.Consume.Tests

    Read message(s) from topic:
    docker exec --interactive --tty "container's name" kafka-console-consumer --bootstrap-server localhost:9092 --topic ConsumeTopic --from-beginning
*/
public abstract class TestBase
{
    // Environment is loaded and read only once for all derived test classes.
    static TestBase()
    {
        DotEnv.Load();
        BootstrapServers = Environment.GetEnvironmentVariable("ConfluentKafka_BootstrapServers");
        ApiKey = Environment.GetEnvironmentVariable("ConfluentKafka_APIKey");
        ApiKeySecret = Environment.GetEnvironmentVariable("ConfluentKafka_APIKeySecret");
        SchemaRegistryUrl = Environment.GetEnvironmentVariable("ConfluentKafka_SchemaRegistryURL");
        SchemaRegistryApiKey = Environment.GetEnvironmentVariable("ConfluentKafka_SchemaRegistryAPIKey");
        SchemaRegistryApiKeySecret = Environment.GetEnvironmentVariable("ConfluentKafka_SchemaRegistryAPIKeySecret");
    }

    protected static string? BootstrapServers { get; }

    protected static string? ApiKey { get; }

    protected static string? ApiKeySecret { get; }

    protected static string? SchemaRegistryUrl { get; }

    protected static string? SchemaRegistryApiKey { get; }

    protected static string? SchemaRegistryApiKeySecret { get; }

    protected string Message { get; } = $"Hello {DateTime.Now}";

    protected Input Input { get; set; } = new();

    protected Options Options { get; set; } = new();

    protected Sasl Sasl { get; set; } = new();

    protected Socket Socket { get; set; } = new();

    protected Ssl Ssl { get; set; } = new();

    protected SchemaRegistry SchemaRegistry { get; set; } = new();

    protected abstract string TopicPrefix { get; }

    protected abstract bool UseSchemaRegistry { get; }

    // Every test gets its own topic and consumer group, so tests can't see each other's messages or offsets.
    protected string Topic { get; private set; } = string.Empty;

    private string GroupId { get; set; } = string.Empty;

    [SetUp]
    public async Task Setup()
    {
        var id = Guid.NewGuid().ToString("N")[..12];
        Topic = $"{TopicPrefix}-{id}";
        GroupId = $"csharp-group-{id}";
        await CreateTopic(Topic);

        Input = new Input()
        {
            Host = BootstrapServers,
            Topic = Topic,
            SecurityProtocol = SecurityProtocols.SaslSsl,
            MessageCount = 1,
            Timeout = 10000,
            Partition = -1,
        };

        Options = new Options()
        {
            Acks = Ack.None,
            MaxInFlight = 1000000,
            MessageMaxBytes = 1000000,
            ConnectionsMaxIdleMs = 10000,
            AutoCommitIntervalMs = 5000,
            AutoOffsetReset = AutoOffsetResets.Earliest,
            BrokerAddressFamily = BrokerAddressFamilys.Any,
            EnableAutoCommit = true,
            EnableAutoOffsetStore = true,
            CheckCrcs = false,
            FetchErrorBackoffMs = 500,
            FetchMaxBytes = 52428800,
            FetchMinBytes = 1,
            FetchWaitMaxMs = 500,
            GroupId = GroupId,
            GroupInstanceId = null,
            HeartbeatIntervalMs = 3000,
            IsolationLevel = IsolationLevels.ReadUncommitted,
            QueuedMaxMessagesKbytes = 65536,
            QueuedMinMessages = 1,
            ReconnectBackoffMaxMs = 10000,
            ReconnectBackoffMs = 100,
            SessionTimeoutMs = 10000,
            MaxPollIntervalMs = 20000,
            Debug = "all",
            EncodeMessageKey = true,
        };

        SchemaRegistry = new SchemaRegistry()
        {
            UseSchemaRegistry = UseSchemaRegistry,
            BasicAuthCredentialsSource = AuthCredentialsSources.UserInfo,
            BasicAuthUserInfo = $"{SchemaRegistryApiKey}:{SchemaRegistryApiKeySecret}",
            MaxCachedSchemas = 1000,
            RequestTimeoutMs = 30000,
            SchemaRegistryUrl = SchemaRegistryUrl,
            SslCaLocation = null,
            SslKeystoreLocation = null,
            SslKeystorePassword = null,
        };

        Socket = new Socket()
        {
            SocketTimeoutMs = 60000,
            SocketConnectionSetupTimeoutMs = 30000,
            SocketKeepaliveEnable = false,
            SocketMaxFails = 1,
            SocketNagleDisable = false,
            SocketReceiveBufferBytes = 0,
        };

        // SASL is required for cloud tests.
        Sasl = new Sasl()
        {
            UseSasl = true,
            SaslMechanism = SaslMechanisms.Plain,
            SaslUsername = ApiKey,
            SaslPassword = ApiKeySecret,
        };

        Ssl = new Ssl()
        {
            UseSsl = false,
            SslEndpointIdentificationAlgorithm = SslEndpointIdentificationAlgorithms.None,
            EnableSslCertificateVerification = true,
            SslCaCertificateStores = "root",
            SslCaLocation = "root",
            SslCaPem = null,
            SslCertificateLocation = null,
            SslCertificatePem = null,
            SslCipherSuites = null,
            SslCrlLocation = null,
            SslCurvesList = null,
            SslEngineLocation = null,
            SslKeyLocation = null,
            SslKeyPassword = null,
            SslKeyPem = null,
            SslKeystoreLocation = null,
            SslKeystorePassword = null,
            SslSigalgsList = null,
        };
    }

    [TearDown]
    public async Task TearDown()
    {
        if (UseSchemaRegistry)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(SchemaRegistryUrl))
                {
                    using var client = new HttpClient();
                    var credentials = Convert.ToBase64String(
                        Encoding.UTF8.GetBytes($"{SchemaRegistryApiKey}:{SchemaRegistryApiKeySecret}"));
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credentials);

                    var subject = Uri.EscapeDataString($"{Topic}-value");
                    using var response = await client.DeleteAsync($"{SchemaRegistryUrl.TrimEnd('/')}/subjects/{subject}?permanent=true");
                    response.EnsureSuccessStatusCode();
                }
            }
            catch (Exception)
            {
                // Best-effort cleanup.
            }
        }

        try
        {
            using var admin = new AdminClientBuilder(AdminConfig()).Build();
            await admin.DeleteTopicsAsync(
                [Topic],
                new DeleteTopicsOptions { RequestTimeout = TimeSpan.FromSeconds(30) });
        }
        catch (Exception)
        {
            // Best-effort cleanup.
        }
    }

    protected async Task ProduceTestMessage(bool isBasic, string? msgKey, string? msg, string? records, string? schema)
    {
        // Producer must not use the socket settings under test, otherwise broken values (e.g. 1 byte receive buffer) make ProduceAsync wait for minutes.
        var producerSocket = new Socket()
        {
            SocketTimeoutMs = 60000,
            SocketConnectionSetupTimeoutMs = 30000,
            SocketKeepaliveEnable = false,
            SocketMaxFails = 1,
            SocketNagleDisable = false,
            SocketReceiveBufferBytes = 0,
        };

        if (isBasic)
        {
            await MessageProducer.ProduceBasic(
                Input,
                Options,
                producerSocket,
                Sasl,
                Ssl,
                msgKey,
                msg,
                CancellationToken.None);
        }
        else
        {
            await MessageProducer.ProduceAvro(
                Input,
                Options,
                producerSocket,
                Sasl,
                Ssl,
                records,
                schema,
                msgKey,
                SchemaRegistry,
                CancellationToken.None);
        }
    }

    protected Connection Conn() => new()
    {
        Socket = Socket,
        Sasl = Sasl,
        Ssl = Ssl,
        SchemaRegistry = SchemaRegistry,
    };

    private static AdminClientConfig AdminConfig() => new()
    {
        BootstrapServers = BootstrapServers,
        SecurityProtocol = SecurityProtocol.SaslSsl,
        SaslMechanism = SaslMechanism.Plain,
        SaslUsername = ApiKey,
        SaslPassword = ApiKeySecret,
    };

    private static async Task CreateTopic(string name)
    {
        using var admin = new AdminClientBuilder(AdminConfig()).Build();
        await admin.CreateTopicsAsync(
            [
                new TopicSpecification
                {
                    Name = name,
                    NumPartitions = 3,
                    ReplicationFactor = -1,
                }
            ],
            new CreateTopicsOptions { RequestTimeout = TimeSpan.FromSeconds(60) });
    }
}
