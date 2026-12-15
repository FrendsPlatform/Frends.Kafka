using System.Runtime.Versioning;
using Confluent.Kafka;
using Frends.Kafka.Consume.Definitions;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace Frends.Kafka.Consume.Tests;

[TestFixture]
public class TestSchemaRegistry : TestBase
{
    private readonly string records = @"{
  ""intField"": 1,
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

    private readonly string schema = @"{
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

    protected override string TopicPrefix => "ConsumeAvroTest";

    protected override bool UseSchemaRegistry => true;

    [Test]
    public async Task Kafka_Consume_Avro_Test()
    {
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));
    }

    [Test]
    public void Kafka_Consume_Avro_InvalidTopic()
    {
        Input.Topic = "invalidTopic";
        var ex = ClassicAssert.Throws<Confluent.Kafka.ConsumeException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.NotNull(ex);
        ClassicAssert.AreEqual("Subscribed topic not available: invalidTopic: Broker: Unknown topic or partition", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Avro_MessageCount_Random()
    {
        var rndCount = new Random().Next(0, 6);
        Input.MessageCount = rndCount;

        for (int i = 0; i < rndCount; i++)
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.AreEqual(rndCount, result.Data.Count);
        ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));
    }

    [Test]
    [NUnit.Framework.Ignore("Manual test.")]
    public async Task Kafka_Consume_Avro_MessageCount_DontReadAll()
    {
        var rndCount = new Random().Next(0, 6);
        Input.MessageCount = rndCount;
        var extras = new Random().Next(0, 3);

        for (int i = 0; i < rndCount + extras; i++)
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.AreEqual(rndCount, result.Data.Count);
        ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));

        var result2 = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result2.Success);
        ClassicAssert.AreEqual(extras, result2.Data.Count);
        ClassicAssert.IsTrue(result2.Data[0].Value.ToString().Contains("record"));
    }

    [Test]
    public async Task Kafka_Consume_Avro_MessageCount_Unlimited()
    {
        var rndCount = new Random().Next(1, 6);
        Input.MessageCount = 0;

        for (int i = 0; i < rndCount; i++)
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);

        // We can't know the exact count, but it should be at least rndCount.
        ClassicAssert.IsTrue(result.Data.Count >= rndCount);
        ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));
    }

    [Test]
    public async Task Kafka_Consume_Avro_Timeout_Unlimited()
    {
        Input.Timeout = 0;
        var rndCount = new Random().Next(0, 6);
        Input.MessageCount = rndCount;

        for (int i = 0; i < rndCount; i++)
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.AreEqual(rndCount, result.Data.Count);
        ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));
    }

    [Test]
    public async Task Kafka_Consume_Avro_SecurityProtocol_SaslSsl()
    {
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
        Input.SecurityProtocol = SecurityProtocols.SaslSsl;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));
    }

    // This test won't fail but doesn't return anything either because cloud likes SaslSsl.
    [Test]
    public async Task Kafka_Consume_Avro_SecurityProtocol_Plaintext()
    {
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
        Input.SecurityProtocol = SecurityProtocols.Plaintext;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    // This test won't fail but doesn't return anything either because cloud likes SaslSsl.
    [Test]
    public async Task Kafka_Consume_Avro_SecurityProtocol_SSL()
    {
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
        Input.SecurityProtocol = SecurityProtocols.Ssl;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    [Test]
    public async Task Kafka_Consume_Avro_Partition()
    {
        var parameterLooper = new[] { -1, 2 };

        foreach (var item in parameterLooper)
        {
            Input.Partition = item;
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_Ack()
    {
        var parameterLooper = new[] { Ack.All, Ack.None, Ack.Leader };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Options.Acks = item;
            Options.ThrowErrorOnFailure = false;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_AutoCommitIntervalMs()
    {
        var parameterLooper = new[] { 0, 1000 };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Options.AutoCommitIntervalMs = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_AutoOffsetReset()
    {
        var parameterLooper = new[] { AutoOffsetResets.Latest, AutoOffsetResets.Earliest };

        foreach (var item in parameterLooper)
        {
            Options.AutoOffsetReset = item;
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            if (item != AutoOffsetResets.Latest)
                ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_BrokerAddressFamilys()
    {
        var parameterLooper = new[] { BrokerAddressFamilys.V6, BrokerAddressFamilys.V4, BrokerAddressFamilys.Any };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Options.BrokerAddressFamily = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");

            if (item != BrokerAddressFamilys.V6)
                ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_CheckCrcs()
    {
        var parameterLooper = new[] { true, false };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Options.CheckCrcs = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
        }
    }

    [Test]
    public void Kafka_Consume_Avro_ConnectionsMaxIdleMs()
    {
        var parameterLooper = new[] { 0, 1000 };

        foreach (var item in parameterLooper)
        {
            Options.ConnectionsMaxIdleMs = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_Debug()
    {
        var parameterLooper = new[] { string.Empty, null, "consumer,cgrp,topic,fetch", "all" };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Options.Debug = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_EnableAutoCommit()
    {
        var parameterLooper = new[] { true, false };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Options.EnableAutoCommit = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_EnableAutoOffsetStore()
    {
        var parameterLooper = new[] { true, false };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Options.EnableAutoOffsetStore = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_EncodeMessageKey()
    {
        var parameterLooper = new[] { true, false };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Options.EncodeMessageKey = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_FetchErrorBackoffMs()
    {
        var parameterLooper = new[] { 0, 1000 };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Options.FetchErrorBackoffMs = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_FetchMaxBytes()
    {
        Options.FetchMaxBytes = 52428800;
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));
    }

    [Test]
    public async Task Kafka_Consume_Avro_FetchMaxBytes_0()
    {
        Options.FetchMaxBytes = 0;
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);

        var ex = ClassicAssert.Throws<InvalidOperationException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.AreEqual("`fetch.max.bytes` must be >= `message.max.bytes`", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Avro_FetchMaxBytes_MessageMaxBytes_0()
    {
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
        Options.FetchMaxBytes = 0;
        Options.MessageMaxBytes = 0;

        var ex = ClassicAssert.Throws<ArgumentException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.AreEqual("Configuration property \"message.max.bytes\" value 0 is outside allowed range 1000..1000000000\n", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Avro_MaxInFlight()
    {
        Options.MaxInFlight = 1000000;
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));
    }

    [Test]
    public async Task Kafka_Consume_Avro_MaxInFlight_0()
    {
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
        Options.MaxInFlight = 0;

        var ex = ClassicAssert.Throws<ArgumentException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.AreEqual("Configuration property \"max.in.flight.requests.per.connection\" value 0 is outside allowed range 1..1000000\n", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Avro_QueuedMaxMessagesKbytes()
    {
        Options.QueuedMaxMessagesKbytes = 65536;
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));
    }

    [Test]
    public async Task Kafka_Consume_Avro_QueuedMaxMessagesKbytes_0()
    {
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
        Options.QueuedMaxMessagesKbytes = 0;

        var ex = ClassicAssert.Throws<ArgumentException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.AreEqual("Configuration property \"queued.max.messages.kbytes\" value 0 is outside allowed range 1..2097151\n", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Avro_QueuedMinMessages()
    {
        Options.QueuedMinMessages = 65536;
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));
    }

    [Test]
    public async Task Kafka_Consume_Avro_QueuedMinMessages_0()
    {
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
        Options.QueuedMinMessages = 0;

        var ex = ClassicAssert.Throws<ArgumentException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.AreEqual("Configuration property \"queued.min.messages\" value 0 is outside allowed range 1..10000000\n", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Avro_FetchMinBytes()
    {
        Options.FetchMinBytes = 1;
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));
    }

    [Test]
    public async Task Kafka_Consume_Avro_FetchMinBytes_0()
    {
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
        Options.FetchMinBytes = 0;

        var ex = ClassicAssert.Throws<InvalidOperationException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.AreEqual("Configuration property \"fetch.min.bytes\" value is outside allowed range 1..100000000", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Avro_FetchWaitMaxMs()
    {
        var parameterLooper = new[] { 0, 500 };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Options.FetchWaitMaxMs = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"parameterLooper = {item}");
        }
    }

    [Test]
    public void Kafka_Consume_Avro_FetchWaitMaxMs_NoMessage()
    {
        Options.FetchWaitMaxMs = 500;
        Options.GroupId = $"no-message-{Guid.NewGuid()}";
        Options.AutoOffsetReset = AutoOffsetResets.Latest;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.AreEqual(0, result.Data.Count);
    }

    [Test]
    public async Task Kafka_Consume_Avro_GroupId()
    {
        var parameterLooper = new[] { "csharp-group-1", "foo" };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Options.GroupId = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_GroupId_Foo()
    {
        Options.GroupId = "foo";
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    [Test]
    public async Task Kafka_Consume_Avro_GroupId_StringEmpty()
    {
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
        Options.GroupId = string.Empty;

        var ex = ClassicAssert.Throws<ArgumentException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.AreEqual("'group.id' configuration parameter is required and was not specified.", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Avro_GroupId_Null()
    {
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
        Options.GroupId = null;

        var ex = ClassicAssert.Throws<ArgumentException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.AreEqual("'group.id' configuration parameter is required and was not specified.", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Avro_GroupInstanceId()
    {
        var parameterLooper = new[] { string.Empty, null, "foo", "csharp-group-1" };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Options.GroupInstanceId = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"parameterLooper = {item}");
        }
    }

    [Test]
    public void Kafka_Consume_Avro_HeartbeatIntervalMs()
    {
        Options.HeartbeatIntervalMs = 3000;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    [Test]
    public void Kafka_Consume_Avro_HeartbeatIntervalMs_0()
    {
        Options.HeartbeatIntervalMs = 0;

        var ex = ClassicAssert.Throws<ArgumentException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.AreEqual("Configuration property \"heartbeat.interval.ms\" value 0 is outside allowed range 1..3600000\n", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Avro_IsolationLevels()
    {
        var parameterLooper = new[] { IsolationLevels.ReadCommitted, IsolationLevels.ReadUncommitted };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Options.IsolationLevel = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"parameterLooper = {item}");
        }
    }

    [Test]
    public void Kafka_Consume_Avro_ReconnectBackoffMaxMs()
    {
        Options.ReconnectBackoffMaxMs = 10000;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    [Test]
    public void Kafka_Consume_Avro_ReconnectBackoffMaxMs_0()
    {
        Options.ReconnectBackoffMaxMs = 0;

        var ex = ClassicAssert.Throws<InvalidOperationException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.AreEqual("`reconnect.backoff.max.ms` must be >= `reconnect.backoff.ms`", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Avro_ReconnectBackoffMs()
    {
        var parameterLooper = new[] { 0, 100 };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Options.ReconnectBackoffMs = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_SaslMechanisms_Plain()
    {
        Sasl.SaslMechanism = SaslMechanisms.Plain;
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));
    }

    // Can't be tested with real data. Linux librdkafka has no GSSAPI provider.
    [Test]
    [Platform(Include = "Win")]
    public void Kafka_Consume_Avro_SaslMechanisms_Gssapi()
    {
        Sasl.SaslMechanism = SaslMechanisms.Gssapi;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    // Can't be tested with real data.
    [Test]
    public void Kafka_Consume_Avro_SaslMechanisms_ScramSha512()
    {
        Sasl.SaslMechanism = SaslMechanisms.ScramSha512;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    // Can't be tested with real data.
    [Test]
    public void Kafka_Consume_Avro_SaslMechanisms_ScramSha256()
    {
        Sasl.SaslMechanism = SaslMechanisms.ScramSha256;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    // Can't be tested with real data.
    [Test]
    public void Kafka_Consume_Avro_SaslMechanisms_OAuthBearer()
    {
        Sasl.SaslMechanism = SaslMechanisms.OAuthBearer;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    // There's no error if invalid creds.
    [Test]
    public void Kafka_Consume_Avro_SaslUsername_Invalid()
    {
        Sasl.SaslUsername = "foo";

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    // There's no error if invalid creds.
    [Test]
    public void Kafka_Consume_Avro_SaslPassword_Invalid()
    {
        Sasl.SaslPassword = "foo";

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    [Test]
    public async Task Kafka_Consume_Avro_SaslOauthbearerMethods()
    {
        var parameterLooper = new[] { SaslOauthbearerMethods.Default, SaslOauthbearerMethods.Oidc };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Sasl.SaslOauthbearerMethod = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_SaslOauthbearerClientId_Oidc()
    {
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
        Sasl.SaslOauthbearerMethod = SaslOauthbearerMethods.Oidc;
        Sasl.SaslOauthbearerClientId = "foo";

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));
    }

    [Test]
    public async Task Kafka_Consume_Avro_SaslOauthbearerClientSecret_Oidc()
    {
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
        Sasl.SaslOauthbearerMethod = SaslOauthbearerMethods.Oidc;
        Sasl.SaslOauthbearerClientSecret = "foo";

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));
    }

    [Test]
    public async Task Kafka_Consume_Avro_Oidc_Secret_ID_Null()
    {
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
        Sasl.SaslOauthbearerMethod = SaslOauthbearerMethods.Oidc;
        Sasl.SaslOauthbearerClientSecret = null;
        Sasl.SaslOauthbearerClientId = null;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));
    }

    [Test]
    public async Task Kafka_Consume_Avro_Oidc_SaslOauthbearerTokenEndpointUrl()
    {
        var parameterLooper = new[] { null, "localhost", string.Empty };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Sasl.SaslOauthbearerMethod = SaslOauthbearerMethods.Oidc;
            Sasl.SaslOauthbearerTokenEndpointUrl = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_Oidc_SaslOauthbearerExtensions()
    {
        var parameterLooper = new[] { null, "supportFeatureX=true,organizationId=sales-emea", string.Empty };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Sasl.SaslOauthbearerMethod = SaslOauthbearerMethods.Oidc;
            Sasl.SaslOauthbearerExtensions = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_Oidc_SaslOauthbearerScope()
    {
        var parameterLooper = new[] { null, "ExampleScope", string.Empty };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Sasl.SaslOauthbearerMethod = SaslOauthbearerMethods.Oidc;
            Sasl.SaslOauthbearerScope = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_Oidc_SaslOauthbearerConfig()
    {
        var parameterLooper = new[] { null, "principal=admin extension_traceId=123", string.Empty };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Sasl.SaslOauthbearerMethod = SaslOauthbearerMethods.Oidc;
            Sasl.SaslOauthbearerConfig = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_Socket_SocketKeepaliveEnable()
    {
        var parameterLooper = new[] { true, false };

        foreach (var item in parameterLooper)
        {
            Socket.SocketKeepaliveEnable = item;
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success);
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"looper: {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_Socket_SocketNagleDisable()
    {
        var parameterLooper = new[] { true, false };

        foreach (var item in parameterLooper)
        {
            Socket.SocketNagleDisable = item;
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success);
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"looper: {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_Socket_SocketTimeoutMs()
    {
        var parameterLooper = new[] { 10, 60000 };

        foreach (var item in parameterLooper)
        {
            Socket.SocketTimeoutMs = item;
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"looper: {item}");

            // A 10 ms socket timeout is below the network latency to the cloud broker, so delivery is not guaranteed.
            if (item > 10)
                ClassicAssert.IsTrue(result.Data.Any(x => x.Value.ToString().Contains("record")), $"looper: {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_Socket_SocketConnectionSetupTimeoutMs()
    {
        await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
        Socket.SocketConnectionSetupTimeoutMs = 1000;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"));
    }

    [Test]
    public async Task Kafka_Consume_Avro_Socket_SocketMaxFails()
    {
        var parameterLooper = new[] { 0, 1 };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);
            Socket.SocketMaxFails = item;
            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success);
            ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"looper: {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Avro_Socket_SocketReceiveBufferBytes()
    {
        var parameterLooper = new[] { 0, 1, 2 };

        foreach (var item in parameterLooper)
        {
            Socket.SocketReceiveBufferBytes = item;
            await ProduceTestMessage(isBasic: false, msgKey: null, msg: null, records: records, schema: schema);

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success);

            // Tiny receive buffers prevent the broker connection from delivering messages.
            if (item == 0)
                ClassicAssert.IsTrue(result.Data[0].Value.ToString().Contains("record"), $"looper: {item}");
        }
    }
}
