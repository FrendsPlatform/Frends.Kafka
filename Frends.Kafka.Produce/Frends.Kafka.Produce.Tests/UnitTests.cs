using System.Text;
using Avro;
using Avro.Generic;
using Confluent.Kafka;
using Confluent.Kafka.SyncOverAsync;
using Confluent.SchemaRegistry;
using Confluent.SchemaRegistry.Serdes;
using Frends.Kafka.Produce.Definitions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using Schema = Avro.Schema;

namespace Frends.Kafka.Produce.Tests;

[TestFixture]
public class UnitTests
{
    /*
        Update 05/2024:
            Using cloud Confluent Kafka. Set your own configs or see 'Basic testing with docker'.

        Basic testing with docker:
            docker-compose up -d
            Read message(s) from topic:
            docker exec --interactive --tty broker kafka-console-consumer --bootstrap-server localhost:9092 --topic TestTopic --from-beginning
            Use Host = localhost:9092 and UseSasl = false
    */

    private readonly string message = $"Hello {DateTime.Now} {Guid.NewGuid()}";
    private readonly string topic = "ProduceBasicTestTopic";
    private readonly string bootstrapServers = Environment.GetEnvironmentVariable("ConfluentKafka_BootstrapServers");
    private readonly string apiKey = Environment.GetEnvironmentVariable("ConfluentKafka_APIKey");
    private readonly string apiKeySecret = Environment.GetEnvironmentVariable("ConfluentKafka_APIKeySecret");

    private readonly string schemaRegistryURL =
        Environment.GetEnvironmentVariable("ConfluentKafka_SchemaRegistryURL");

    private readonly string schemaRegistryAPIKey =
        Environment.GetEnvironmentVariable("ConfluentKafka_SchemaRegistryAPIKey");

    private readonly string schemaRegistryAPIKeySecret =
        Environment.GetEnvironmentVariable("ConfluentKafka_SchemaRegistryAPIKeySecret");

    private IConsumer<string, string> basicConsumer;

    private Input input = new();
    private Options options = new();
    private Sasl sasl = new();
    private Socket socket = new();
    private Ssl ssl = new();
    private SchemaRegistry schemaRegistry = new();

    [SetUp]
    public void Init()
    {
        input = new Input()
        {
            Message = message,
            Host = bootstrapServers,
            Topic = topic,
            CompressionType = CompressionTypes.None,
            Key = null,
            Partition = -1,
            SecurityProtocol = SecurityProtocols.SaslSsl,
        };

        options = new Options()
        {
            MessageTimeoutMs = 20000,
            Acks = Ack.None,
            EnableIdempotence = false,
            LingerMs = 1000,
            MaxInFlight = 1000000,
            MessageMaxBytes = 1000000,
            MessageSendMaxRetries = 2147483647,
            Partitioner = Partitioners.ConsistentRandom,
            QueueBufferingMaxKbytes = 1048576,
            QueueBufferingMaxMessages = 100000,
            TransactionalId = null,
            TransactionTimeoutMs = 60000,
            Debug = "all",
        };

        schemaRegistry = new SchemaRegistry()
        {
            UseSchemaRegistry = false,
            BasicAuthCredentialsSource = AuthCredentialsSources.UserInfo,
            BasicAuthUserInfo = $"{schemaRegistryAPIKey}:{schemaRegistryAPIKeySecret}",
            EnableSslCertificateVerification = false,
            MaxCachedSchemas = 1000,
            Records = @"{
  ""intField"": 123,
  ""longField"": 1234567890,
  ""floatField"": 1.23,
  ""doubleField"": 1.23456789,
  ""booleanField"": true,
  ""stringField"": ""Hello, World!"",
  ""nullField"": null,
  ""bytesField"": ""dGVzdDE="",
  ""enumField"": ""RED"",
  ""arrayField"": [""item1"", ""item2"", ""item3""],
  ""mapField"": {
    ""key1"": 1,
    ""key2"": 2,
    ""key3"": 3
  },
  ""fixedField"": ""YWJjZA=="",
  ""unionField"": ""Hello, Union!"",
  ""recordField"": {
    ""nestedField"": ""Hello, Nested!""
  }
}
",
            SchemaJson = @"{
  ""fields"": [
    {
      ""name"": ""intField"",
      ""type"": ""int""
    },
    {
      ""name"": ""longField"",
      ""type"": ""long""
    },
    {
      ""name"": ""floatField"",
      ""type"": ""float""
    },
    {
      ""name"": ""doubleField"",
      ""type"": ""double""
    },
    {
      ""name"": ""booleanField"",
      ""type"": ""boolean""
    },
    {
      ""name"": ""stringField"",
      ""type"": ""string""
    },
    {
      ""name"": ""nullField"",
      ""type"": ""null""
    },
    {
      ""name"": ""bytesField"",
      ""type"": ""bytes""
    },
    {
      ""name"": ""enumField"",
      ""type"": {
        ""name"": ""Colors"",
        ""symbols"": [
          ""RED"",
          ""GREEN"",
          ""BLUE""
        ],
        ""type"": ""enum""
      }
    },
    {
      ""name"": ""arrayField"",
      ""type"": {
        ""items"": ""string"",
        ""type"": ""array""
      }
    },
    {
      ""name"": ""mapField"",
      ""type"": {
        ""type"": ""map"",
        ""values"": ""int""
      }
    },
    {
      ""name"": ""fixedField"",
      ""type"": {
        ""name"": ""FourBytes"",
        ""size"": 4,
        ""type"": ""fixed""
      }
    },
    {
      ""name"": ""unionField"",
      ""type"": [
        ""null"",
        ""string""
      ]
    },
    {
      ""name"": ""recordField"",
      ""type"": {
        ""fields"": [
          {
            ""name"": ""nestedField"",
            ""type"": ""string""
          }
        ],
        ""name"": ""NestedRecord"",
        ""type"": ""record""
      }
    }
  ],
  ""name"": ""sampleRecord"",
  ""namespace"": ""com.mycorp.mynamespace"",
  ""type"": ""record""
}",
            RequestTimeoutMs = 30000,
            SchemaRegistryUrl = schemaRegistryURL,
            SslCaLocation = null,
            SslKeystoreLocation = null,
            SslKeystorePassword = null,
        };

        socket = new Socket()
        {
            SocketTimeoutMs = 60000,
            SocketConnectionSetupTimeoutMs = 30000,
            SocketKeepaliveEnable = false,
            SocketMaxFails = 1,
            SocketNagleDisable = false,
            SocketReceiveBufferBytes = 0,
        };

        // SASL is required for cloud tests.
        sasl = new Sasl()
        {
            UseSasl = true,
            SaslMechanism = SaslMechanisms.Plain,
            SaslUsername = apiKey,
            SaslPassword = apiKeySecret,
        };

        ssl = new Ssl()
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
    public void Cleanup()
    {
        if (basicConsumer == null) return;

        basicConsumer.Close();
        basicConsumer.Dispose();
        basicConsumer = null;
    }

    [Test]
    public async Task Kafka_Produce_Default_Test()
    {
        var correlationId = PrepareBasicConsumer();
        input.Key = correlationId;
        var result = await Kafka.Produce(input, BuildConnection(), options, default);
        ClassicAssert.That(result.Success);
        ClassicAssert.IsNotNull(result.Data);
        ClassicAssert.AreEqual(input.Message, ConsumeBasic(correlationId).Message.Value);
    }

    [Test]
    public async Task Kafka_Produce_CompressionTypes()
    {
        var values = new[]
        {
            CompressionTypes.Gzip, CompressionTypes.Lz4, CompressionTypes.None, CompressionTypes.Snappy,
            CompressionTypes.Zstd,
        };

        PrepareBasicConsumer();
        foreach (var item in values)
        {
            var correlationId = Guid.NewGuid().ToString("N");
            input.Key = correlationId;
            input.CompressionType = item;
            var result = await Kafka.Produce(input, BuildConnection(), options, default);
            ClassicAssert.That(result.Success);
            ClassicAssert.IsNotNull(result.Data);
            ClassicAssert.AreEqual(input.Message, ConsumeBasic(correlationId).Message.Value);
        }
    }

    [Test]
    public async Task Kafka_Produce_Empty_Message()
    {
        var correlationId = PrepareBasicConsumer();
        input.Key = correlationId;
        input.Message = string.Empty;
        var result = await Kafka.Produce(input, BuildConnection(), options, default);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsNotNull(result.Data);
        ClassicAssert.AreEqual(string.Empty, ConsumeBasic(correlationId).Message.Value);
    }

    [Test]
    public async Task Kafka_Produce_Partition_Test()
    {
        var values = new[] { -1, 2 };

        PrepareBasicConsumer();
        foreach (var item in values)
        {
            var correlationId = Guid.NewGuid().ToString("N");
            input.Key = correlationId;
            input.Partition = item;
            var result = await Kafka.Produce(input, BuildConnection(), options, default);
            ClassicAssert.That(result.Success);
            ClassicAssert.IsNotNull(result.Data);
            ClassicAssert.AreEqual(input.Message, ConsumeBasic(correlationId).Message.Value);
        }
    }

    [Test]
    public async Task Kafka_Produce_Partition_Key()
    {
        var correlationId = PrepareBasicConsumer();
        input.Key = $"SomeKey-{correlationId}";
        var result = await Kafka.Produce(input, BuildConnection(), options, default);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsNotNull(result.Data);
        ClassicAssert.AreEqual(input.Message, ConsumeBasic(input.Key).Message.Value);
    }

    [Test]
    [Ignore("Can't test with cloud.")]
    public async Task Kafka_Produce_SecurityProtocols_Plaintext_Test()
    {
        var correlationId = PrepareBasicConsumer();
        input.Key = correlationId;
        input.SecurityProtocol = SecurityProtocols.Plaintext;
        var result = await Kafka.Produce(input, BuildConnection(), options, default);
        ClassicAssert.That(result.Success);
        ClassicAssert.IsNotNull(result.Data);
        ClassicAssert.AreEqual(input.Message, ConsumeBasic(correlationId).Message.Value);
    }

    [Test]
    [Ignore("Can't test with cloud.")]
    public async Task Kafka_Produce_SecurityProtocols_SSL_Test()
    {
        var correlationId = PrepareBasicConsumer();
        input.Key = correlationId;
        input.SecurityProtocol = SecurityProtocols.Ssl;
        var result = await Kafka.Produce(input, BuildConnection(), options, default);
        ClassicAssert.That(result.Success);
        ClassicAssert.IsNotNull(result.Data);
        ClassicAssert.AreEqual(input.Message, ConsumeBasic(correlationId).Message.Value);
    }

    [Test]
    public void Kafka_ErrorHandling_Test()
    {
        options.MessageTimeoutMs = 1;
        var ex = ClassicAssert.ThrowsAsync<InvalidOperationException>(() =>
            Kafka.Produce(input, BuildConnection(), options, default));
    }

    [Test]
    public async Task Kafka_Produce_Avro_Valid()
    {
        input.Topic = "ProduceAvroTestTopic";
        schemaRegistry.UseSchemaRegistry = true;

        var result = await Kafka.Produce(input, BuildConnection(), options, default);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsNotNull(result.Data);

        var consumedRecord = ConsumeAvro().Message.Value;
        ClassicAssert.AreEqual(123, consumedRecord["intField"]);
        ClassicAssert.AreEqual(1234567890, consumedRecord["longField"]);
        ClassicAssert.AreEqual(1.23f, consumedRecord["floatField"]);
        ClassicAssert.AreEqual(1.23456789, consumedRecord["doubleField"]);
        ClassicAssert.AreEqual(true, consumedRecord["booleanField"]);
        ClassicAssert.AreEqual("Hello, World!", consumedRecord["stringField"]);
        ClassicAssert.AreEqual(null, consumedRecord["nullField"]);
        ClassicAssert.AreEqual("RED", ((GenericEnum)consumedRecord["enumField"]).Value);
        CollectionAssert.AreEqual(
            new List<string> { "item1", "item2", "item3" },
            ((object[])consumedRecord["arrayField"]).Cast<string>().ToList());
        ClassicAssert.AreEqual("Hello, Union!", consumedRecord["unionField"]);
        ClassicAssert.AreEqual("Hello, Nested!", ((GenericRecord)consumedRecord["recordField"])["nestedField"]);

        var actualBytes = (byte[])consumedRecord["bytesField"];
        var actualBase64 = Encoding.ASCII.GetString(actualBytes);
        var actualString = Encoding.ASCII.GetString(Convert.FromBase64String(actualBase64));
        ClassicAssert.AreEqual("test1", actualString);

        var expectedBytes = Encoding.ASCII.GetBytes("abcd");
        var actualBytes2 = ((GenericFixed)consumedRecord["fixedField"]).Value;
        CollectionAssert.AreEqual(expectedBytes, actualBytes2);

        var expectedMap = new Dictionary<string, int> { { "key1", 1 }, { "key2", 2 }, { "key3", 3 } };
        var actualMap =
            ((Dictionary<string, object>)consumedRecord["mapField"]).ToDictionary(
                kvp => kvp.Key,
                kvp => Convert.ToInt32(kvp.Value));
        CollectionAssert.AreEqual(expectedMap, actualMap);
    }

    [Test]
    public void Kafka_Produce_Avro_InValid_intFieldShouldNotBeString()
    {
        input.Topic = "TaskTestSchemaTopic";

        schemaRegistry.UseSchemaRegistry = true;
        schemaRegistry.Records = @"{
  ""intField"": ""asd"",
  ""longField"": 1234567890,
  ""floatField"": 1.23,
  ""doubleField"": 1.23456789,
  ""booleanField"": true,
  ""stringField"": ""Hello, World!"",
  ""nullField"": null,
  ""bytesField"": ""dGVzdDE="",
  ""enumField"": ""RED"",
  ""arrayField"": [""item1"", ""item2"", ""item3""],
  ""mapField"": {
    ""key1"": 1,
    ""key2"": 2,
    ""key3"": 3
  },
  ""fixedField"": ""YWJjZA=="",
  ""unionField"": ""Hello, Union!"",
  ""recordField"": {
    ""nestedField"": ""Hello, Nested!""
  }
}
";
        schemaRegistry.SchemaJson = @"{
  ""fields"": [
    {
      ""name"": ""intField"",
      ""type"": ""int""
    },
    {
      ""name"": ""longField"",
      ""type"": ""long""
    },
    {
      ""name"": ""floatField"",
      ""type"": ""float""
    },
    {
      ""name"": ""doubleField"",
      ""type"": ""double""
    },
    {
      ""name"": ""booleanField"",
      ""type"": ""boolean""
    },
    {
      ""name"": ""stringField"",
      ""type"": ""string""
    },
    {
      ""name"": ""nullField"",
      ""type"": ""null""
    },
    {
      ""name"": ""bytesField"",
      ""type"": ""bytes""
    },
    {
      ""name"": ""enumField"",
      ""type"": {
        ""name"": ""Colors"",
        ""symbols"": [
          ""RED"",
          ""GREEN"",
          ""BLUE""
        ],
        ""type"": ""enum""
      }
    },
    {
      ""name"": ""arrayField"",
      ""type"": {
        ""items"": ""string"",
        ""type"": ""array""
      }
    },
    {
      ""name"": ""mapField"",
      ""type"": {
        ""type"": ""map"",
        ""values"": ""int""
      }
    },
    {
      ""name"": ""fixedField"",
      ""type"": {
        ""name"": ""FourBytes"",
        ""size"": 4,
        ""type"": ""fixed""
      }
    },
    {
      ""name"": ""unionField"",
      ""type"": [
        ""null"",
        ""string""
      ]
    },
    {
      ""name"": ""recordField"",
      ""type"": {
        ""fields"": [
          {
            ""name"": ""nestedField"",
            ""type"": ""string""
          }
        ],
        ""name"": ""NestedRecord"",
        ""type"": ""record""
      }
    }
  ],
  ""name"": ""sampleRecord"",
  ""namespace"": ""com.mycorp.mynamespace"",
  ""type"": ""record""
}";
        ClassicAssert.ThrowsAsync<FormatException>(() =>
            Kafka.Produce(input, BuildConnection(), options, default));
    }

    [Test]
    public void AddFields_UnionFieldMissing_SetsNullValue()
    {
        var schema = (RecordSchema)Schema.Parse(@"{
  ""name"": ""sampleRecord"",
  ""namespace"": ""com.mycorp.mynamespace"",
  ""type"": ""record"",
  ""fields"": [ 
      {  ""name"": ""unionField"",
      ""type"": [
        ""null"",
        ""string""
      ]}
  ],
}");
        var jObject = new JObject();
        var genericRecord = new GenericRecord(schema);
        Kafka.AddFields(schema, jObject, genericRecord);
        ClassicAssert.AreEqual(null, genericRecord["unionField"]);
    }

    [Test]
    public void AddFields_UnionFieldMissing_SetsDefaultValue()
    {
        var schema = (RecordSchema)Schema.Parse(@"{
  ""name"": ""sampleRecord"",
  ""namespace"": ""com.mycorp.mynamespace"",
  ""type"": ""record"",
  ""fields"": [ 
      {  ""name"": ""unionField"",
      ""default"": ""Hello, Union!"",
      ""type"": [
        ""null"",
        ""string""
      ]}
  ],
}");
        var jObject = new JObject();
        var genericRecord = new GenericRecord(schema);
        Kafka.AddFields(schema, jObject, genericRecord);
        ClassicAssert.AreEqual("Hello, Union!", genericRecord["unionField"].ToString());
    }

    [Test]
    public void GetProducerConfig()
    {
        var result = Kafka.GetProducerConfig(input, options, socket, sasl, ssl);
        ClassicAssert.AreEqual(input.Host ?? string.Empty, result.BootstrapServers);
        ClassicAssert.AreEqual(SecurityProtocol.SaslSsl, result.SecurityProtocol);
        ClassicAssert.AreEqual(sasl.SaslUsername, result.SaslUsername);
        ClassicAssert.AreEqual(sasl.SaslPassword, result.SaslPassword);
        ClassicAssert.AreEqual(SaslMechanism.Plain, result.SaslMechanism);

        // Debug
        options.Debug = "all";
        result = Kafka.GetProducerConfig(input, options, socket, sasl, ssl);
        ClassicAssert.AreEqual("all", result.Debug);

        // Sasl
        sasl.SaslOauthbearerMethod = SaslOauthbearerMethods.Oidc;
        sasl.SaslOauthbearerClientId = "client-id";
        result = Kafka.GetProducerConfig(input, options, socket, sasl, ssl);
        ClassicAssert.AreEqual(SaslOauthbearerMethod.Oidc, result.SaslOauthbearerMethod);
        ClassicAssert.AreEqual(sasl.SaslOauthbearerClientId, result.SaslOauthbearerClientId);

        // UseSsl
        ssl.UseSsl = true;
        ssl.SslKeyPassword = "cert123";
        result = Kafka.GetProducerConfig(input, options, socket, sasl, ssl);
        ClassicAssert.AreEqual(true, result.EnableSslCertificateVerification);
        ClassicAssert.AreEqual("cert123", result.SslKeyPassword);
    }

    private string PrepareBasicConsumer()
    {
        if (basicConsumer == null)
        {
            var config = GetConsumeConfig();
            config.GroupId = $"csharp-group-{Guid.NewGuid()}";
            basicConsumer = new ConsumerBuilder<string, string>(config).Build();

            using var admin = new AdminClientBuilder(new AdminClientConfig
            {
                BootstrapServers = bootstrapServers,
                SaslUsername = apiKey,
                SaslPassword = apiKeySecret,
                SecurityProtocol = SecurityProtocol.SaslSsl,
                SaslMechanism = SaslMechanism.Plain,
            }).Build();
            var topicPartitions = admin.GetMetadata(input.Topic, TimeSpan.FromSeconds(10))
                .Topics.Single(topicMetadata => topicMetadata.Topic == input.Topic)
                .Partitions.Select(partition => new TopicPartition(input.Topic, partition.PartitionId))
                .ToArray();
            if (topicPartitions.Length == 0)
                throw new InvalidOperationException($"Topic '{input.Topic}' has no partitions.");

            var startingOffsets = topicPartitions.Select(topicPartition =>
                new TopicPartitionOffset(
                    topicPartition,
                    QueryHighWatermark(basicConsumer, topicPartition)));
            basicConsumer.Assign(startingOffsets);
        }

        return Guid.NewGuid().ToString("N");
    }

    private long QueryHighWatermark(IConsumer<string, string> consumer, TopicPartition topicPartition)
    {
        const int maxAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return consumer.QueryWatermarkOffsets(topicPartition, TimeSpan.FromSeconds(30)).High;
            }
            catch (KafkaException ex) when (ex.Error.Code == ErrorCode.Local_TimedOut && attempt < maxAttempts)
            {
            }
        }
    }

    private ConsumeResult<string, string> ConsumeBasic(string correlationId)
    {
        var consumer = basicConsumer ?? throw new InvalidOperationException("The basic consumer has not been initialized.");
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (DateTime.UtcNow < deadline)
        {
            var cr = consumer.Consume(TimeSpan.FromSeconds(5));
            if (cr?.Message != null && cr.Message.Key == correlationId) return cr;
        }

        throw new TimeoutException($"Message with key '{correlationId}' was not found in topic '{input.Topic}'.");
    }

    private ConsumeResult<string, GenericRecord> ConsumeAvro()
    {
        var schemaRegistryConfig = new SchemaRegistryConfig()
        {
            Url = schemaRegistry.SchemaRegistryUrl,
            BasicAuthCredentialsSource = (AuthCredentialsSource?)schemaRegistry.BasicAuthCredentialsSource,
            EnableSslCertificateVerification = schemaRegistry.EnableSslCertificateVerification,
            BasicAuthUserInfo = schemaRegistry.BasicAuthUserInfo,
        };

        using var cachedSchemaRegistryClient = new CachedSchemaRegistryClient(schemaRegistryConfig);
        using var consumer = new ConsumerBuilder<string, GenericRecord>(GetConsumeConfig())
            .SetValueDeserializer(new AvroDeserializer<GenericRecord>(cachedSchemaRegistryClient).AsSyncOverAsync())
            .Build();
        {
            consumer.Subscribe(input.Topic);

            // consumes messages from the subscribed topic and prints them to the console
            var cr = consumer.Consume();
            var consumedRecord = cr.Message.Value;
            consumer.Close();
            return cr;
        }
    }

    private ConsumerConfig GetConsumeConfig()
    {
        return new ConsumerConfig()
        {
            GroupId = "csharp-group-1",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            SaslUsername = apiKey,
            SaslPassword = apiKeySecret,
            BootstrapServers = bootstrapServers,
            SecurityProtocol = SecurityProtocol.SaslSsl,
            SaslMechanism = SaslMechanism.Plain,
        };
    }

    private Connection BuildConnection() => new()
    {
        Socket = socket,
        Sasl = sasl,
        Ssl = ssl,
        SchemaRegistry = schemaRegistry,
    };
}
