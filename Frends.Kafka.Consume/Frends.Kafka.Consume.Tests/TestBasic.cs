using Confluent.Kafka;
using Frends.Kafka.Consume.Definitions;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using Assert = NUnit.Framework.Assert;

namespace Frends.Kafka.Consume.Tests;

[TestFixture]
public class TestBasic : TestBase
{
    protected override string TopicPrefix => "ConsumeBasicTopic";

    protected override bool UseSchemaRegistry => false;

    [Test]
    public async Task Kafka_Consume_Basic_Test()
    {
        await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
    }

    [Test]
    public void Kafka_Consume_Basic_InvalidTopic()
    {
        Input.Topic = "invalidTopic";
        var ex = Assert.Throws<ConsumeException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.NotNull(ex);
        ClassicAssert.AreEqual("Subscribed topic not available: invalidTopic: Broker: Unknown topic or partition", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Basic_MessageCount_Random()
    {
        var rndCount = new Random().Next(1, 6);
        Input.MessageCount = rndCount;

        for (int i = 0; i < rndCount; i++)
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.AreEqual(rndCount, result.Data.Count);
        ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
    }

    [Test]
    [NUnit.Framework.Ignore("Manual test.")]
    public async Task Kafka_Consume_Basic_MessageCount_DontReadAll()
    {
        var rndCount = new Random().Next(1, 6);
        Input.MessageCount = rndCount;
        var extras = new Random().Next(1, 3);

        for (int i = 0; i < rndCount + extras; i++)
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.AreEqual(rndCount, result.Data.Count);
        ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));

        var result2 = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result2.Success);
        ClassicAssert.AreEqual(extras, result2.Data.Count);
        ClassicAssert.IsTrue(result2.Data.Any(x => x.Value.Contains(Message)));
    }

    [Test]
    public async Task Kafka_Consume_Basic_MessageCount_Unlimited()
    {
        var rndCount = new Random().Next(1, 6);
        Input.MessageCount = 0;

        for (int i = 0; i < rndCount; i++)
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));

        // We assert that we get at least the amount of messages we sent, because
        // we can't know how many messages are in the topic previously.
        ClassicAssert.IsTrue(result.Data.Count >= rndCount);
    }

    [Test]
    public async Task Kafka_Consume_Basic_Timeout_Unlimited()
    {
        Input.Timeout = 0;
        var rndCount = new Random().Next(1, 6);
        Input.MessageCount = rndCount;

        for (int i = 0; i < rndCount; i++)
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.AreEqual(rndCount, result.Data.Count);
        ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
    }

    [Test]
    public async Task Kafka_Consume_Basic_SecurityProtocol_SaslSsl()
    {
        await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
        Input.SecurityProtocol = SecurityProtocols.SaslSsl;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
    }

    // This test won't fail but doesn't return anything either because cloud likes SaslSsl.
    [Test]
    public async Task Kafka_Consume_Basic_SecurityProtocol_Plaintext()
    {
        await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
        Input.SecurityProtocol = SecurityProtocols.Plaintext;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    // This test won't fail but doesn't return anything either because cloud likes SaslSsl.
    [Test]
    public async Task Kafka_Consume_Basic_SecurityProtocol_SSL()
    {
        await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
        Input.SecurityProtocol = SecurityProtocols.Ssl;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    [Test]
    public async Task Kafka_Consume_Basic_Partition()
    {
        var parameterLooper = new[] { -1, 2 };

        foreach (var item in parameterLooper)
        {
            Input.Partition = item;
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_Ack()
    {
        var parameterLooper = new[] { Ack.All, Ack.None, Ack.Leader };

        // Read the whole backlog, because older messages may precede the produced one.
        Input.MessageCount = 0;
        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
            Options.Acks = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_AutoCommitIntervalMs()
    {
        var parameterLooper = new[] { 0, 1000 };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
            Options.AutoCommitIntervalMs = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_AutoOffsetReset()
    {
        var parameterLooper = new[] { AutoOffsetResets.Latest, AutoOffsetResets.Earliest };

        foreach (var item in parameterLooper)
        {
            Options.AutoOffsetReset = item;
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            if (item != AutoOffsetResets.Latest)
                ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_BrokerAddressFamilys()
    {
        var parameterLooper = new[] { BrokerAddressFamilys.V6, BrokerAddressFamilys.V4, BrokerAddressFamilys.Any };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
            Options.BrokerAddressFamily = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");

            if (item != BrokerAddressFamilys.V6)
                ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_CheckCrcs()
    {
        var parameterLooper = new[] { true, false };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
            Options.CheckCrcs = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
        }
    }

    [Test]
    public void Kafka_Consume_Basic_ConnectionsMaxIdleMs()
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
    public async Task Kafka_Consume_Basic_Debug()
    {
        var parameterLooper = new[] { string.Empty, null, "consumer,cgrp,topic,fetch", "all" };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
            Options.Debug = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_EnableAutoCommit()
    {
        var parameterLooper = new[] { true, false };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
            Options.EnableAutoCommit = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_EnableAutoOffsetStore()
    {
        var parameterLooper = new[] { true, false };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
            Options.EnableAutoOffsetStore = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_EncodeMessageKey()
    {
        var parameterLooper = new[] { true, false };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
            Options.EncodeMessageKey = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_FetchErrorBackoffMs()
    {
        var parameterLooper = new[] { 0, 1000 };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
            Options.FetchErrorBackoffMs = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_FetchMaxBytes()
    {
        Options.FetchMaxBytes = 52428800;
        await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
    }

    [Test]
    public async Task Kafka_Consume_Basic_FetchMaxBytes_0()
    {
        Options.FetchMaxBytes = 0;
        await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

        var ex = Assert.Throws<InvalidOperationException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.AreEqual("`fetch.max.bytes` must be >= `message.max.bytes`", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Basic_FetchMaxBytes_MessageMaxBytes_0()
    {
        await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
        Options.FetchMaxBytes = 0;
        Options.MessageMaxBytes = 0;

        var ex = Assert.Throws<ArgumentException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.AreEqual("Configuration property \"message.max.bytes\" value 0 is outside allowed range 1000..1000000000\n", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Basic_MaxInFlight()
    {
        Options.MaxInFlight = 1000000;
        await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
    }

    [Test]
    public async Task Kafka_Consume_Basic_MaxInFlight_0()
    {
        await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
        Options.MaxInFlight = 0;

        var ex = Assert.Throws<ArgumentException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.AreEqual("Configuration property \"max.in.flight.requests.per.connection\" value 0 is outside allowed range 1..1000000\n", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Basic_QueuedMaxMessagesKbytes()
    {
        Options.QueuedMaxMessagesKbytes = 65536;
        await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
    }

    [Test]
    public async Task Kafka_Consume_Basic_QueuedMaxMessagesKbytes_0()
    {
        await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
        Options.QueuedMaxMessagesKbytes = 0;

        var ex = Assert.Throws<ArgumentException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.AreEqual("Configuration property \"queued.max.messages.kbytes\" value 0 is outside allowed range 1..2097151\n", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Basic_QueuedMinMessages()
    {
        Options.QueuedMinMessages = 65536;
        await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
    }

    [Test]
    public async Task Kafka_Consume_Basic_QueuedMinMessages_0()
    {
        await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
        Options.QueuedMinMessages = 0;

        var ex = Assert.Throws<ArgumentException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.AreEqual("Configuration property \"queued.min.messages\" value 0 is outside allowed range 1..10000000\n", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Basic_FetchMinBytes()
    {
        Options.FetchMinBytes = 1;
        await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
    }

    [Test]
    public async Task Kafka_Consume_Basic_FetchMinBytes_0()
    {
        await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
        Options.FetchMinBytes = 0;

        var ex = Assert.Throws<InvalidOperationException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.AreEqual("Configuration property \"fetch.min.bytes\" value is outside allowed range 1..100000000", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Basic_FetchWaitMaxMs()
    {
        var parameterLooper = new[] { 0, 500 };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
            Options.FetchWaitMaxMs = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)), $"parameterLooper = {item}");
        }
    }

    [Test]
    public void Kafka_Consume_Basic_FetchWaitMaxMs_NoMessage()
    {
        Options.FetchWaitMaxMs = 500;
        Options.GroupId = $"no-message-{Guid.NewGuid()}";
        Options.AutoOffsetReset = AutoOffsetResets.Latest;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.AreEqual(0, result.Data.Count);
    }

    [Test]
    public async Task Kafka_Consume_Basic_GroupId()
    {
        var parameterLooper = new[] { "csharp-group-1", "foo" };

        foreach (var item in parameterLooper)
        {
            Options.GroupId = item;
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");

            if (item == "csharp-group-1")
                ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_GroupInstanceId()
    {
        var parameterLooper = new[] { string.Empty, null, "foo", "csharp-group-1" };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
            Options.GroupInstanceId = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)), $"parameterLooper = {item}");
        }
    }

    [Test]
    public void Kafka_Consume_Basic_HeartbeatIntervalMs()
    {
        Options.HeartbeatIntervalMs = 3000;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    [Test]
    public void Kafka_Consume_Basic_HeartbeatIntervalMs_0()
    {
        Options.HeartbeatIntervalMs = 0;

        var ex = Assert.Throws<ArgumentException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.AreEqual("Configuration property \"heartbeat.interval.ms\" value 0 is outside allowed range 1..3600000\n", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Basic_IsolationLevels()
    {
        var parameterLooper = new[] { IsolationLevels.ReadCommitted, IsolationLevels.ReadUncommitted };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
            Options.IsolationLevel = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)), $"parameterLooper = {item}");
        }
    }

    [Test]
    public void Kafka_Consume_Basic_ReconnectBackoffMaxMs()
    {
        Options.ReconnectBackoffMaxMs = 10000;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    [Test]
    public void Kafka_Consume_Basic_ReconnectBackoffMaxMs_0()
    {
        Options.ReconnectBackoffMaxMs = 0;

        var ex = Assert.Throws<InvalidOperationException>(() => Kafka.Consume(Input, Conn(), Options, CancellationToken.None));
        ClassicAssert.AreEqual("`reconnect.backoff.max.ms` must be >= `reconnect.backoff.ms`", ex?.Message);
    }

    [Test]
    public async Task Kafka_Consume_Basic_ReconnectBackoffMs()
    {
        var parameterLooper = new[] { 0, 100 };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
            Options.ReconnectBackoffMs = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_SaslMechanisms_Plain()
    {
        Sasl.SaslMechanism = SaslMechanisms.Plain;
        await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
    }

    // Can't be tested with real data. Linux librdkafka has no GSSAPI provider.
    [Test]
    [Platform(Include = "Win")]
    public void Kafka_Consume_Basic_SaslMechanisms_Gssapi()
    {
        Sasl.SaslMechanism = SaslMechanisms.Gssapi;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    // Can't be tested with real data.
    [Test]
    public void Kafka_Consume_Basic_SaslMechanisms_ScramSha512()
    {
        Sasl.SaslMechanism = SaslMechanisms.ScramSha512;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    // Can't be tested with real data.
    [Test]
    public void Kafka_Consume_Basic_SaslMechanisms_ScramSha256()
    {
        Sasl.SaslMechanism = SaslMechanisms.ScramSha256;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    // Can't be tested with real data.
    [Test]
    public void Kafka_Consume_Basic_SaslMechanisms_OAuthBearer()
    {
        Sasl.SaslMechanism = SaslMechanisms.OAuthBearer;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    // There's no error if invalid creds.
    [Test]
    public void Kafka_Consume_Basic_SaslUsername_Invalid()
    {
        Sasl.SaslUsername = "foo";

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    // There's no error if invalid creds.
    [Test]
    public void Kafka_Consume_Basic_SaslPassword_Invalid()
    {
        Sasl.SaslPassword = "foo";

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
    }

    [Test]
    public async Task Kafka_Consume_Basic_SaslOauthbearerMethods()
    {
        var parameterLooper = new[] { SaslOauthbearerMethods.Default, SaslOauthbearerMethods.Oidc };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
            Sasl.SaslOauthbearerMethod = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_SaslOauthbearerClientId_Oidc()
    {
        await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
        Sasl.SaslOauthbearerMethod = SaslOauthbearerMethods.Oidc;
        Sasl.SaslOauthbearerClientId = "foo";

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
    }

    [Test]
    public async Task Kafka_Consume_Basic_SaslOauthbearerClientSecret_Oidc()
    {
        await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
        Sasl.SaslOauthbearerMethod = SaslOauthbearerMethods.Oidc;
        Sasl.SaslOauthbearerClientSecret = "foo";

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
    }

    [Test]
    public async Task Kafka_Consume_Basic_Oidc_Secret_ID_Null()
    {
        await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
        Sasl.SaslOauthbearerMethod = SaslOauthbearerMethods.Oidc;
        Sasl.SaslOauthbearerClientSecret = null;
        Sasl.SaslOauthbearerClientId = null;

        var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
        ClassicAssert.IsTrue(result.Success);
        ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
    }

    [Test]
    public async Task Kafka_Consume_Basic_Oidc_SaslOauthbearerTokenEndpointUrl()
    {
        var parameterLooper = new[] { null, "localhost", string.Empty };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
            Sasl.SaslOauthbearerMethod = SaslOauthbearerMethods.Oidc;
            Sasl.SaslOauthbearerTokenEndpointUrl = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_Oidc_SaslOauthbearerExtensions()
    {
        var parameterLooper = new[] { null, "supportFeatureX=true,organizationId=sales-emea", string.Empty };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
            Sasl.SaslOauthbearerMethod = SaslOauthbearerMethods.Oidc;
            Sasl.SaslOauthbearerExtensions = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_Oidc_SaslOauthbearerScope()
    {
        var parameterLooper = new[] { null, "ExampleScope", string.Empty };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
            Sasl.SaslOauthbearerMethod = SaslOauthbearerMethods.Oidc;
            Sasl.SaslOauthbearerScope = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_Oidc_SaslOauthbearerConfig()
    {
        var parameterLooper = new[] { null, "principal=admin extension_traceId=123", string.Empty };

        foreach (var item in parameterLooper)
        {
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);
            Sasl.SaslOauthbearerMethod = SaslOauthbearerMethods.Oidc;
            Sasl.SaslOauthbearerConfig = item;

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success, $"parameterLooper = {item}");
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)), $"parameterLooper = {item}");
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_Socket_SocketKeepaliveEnable()
    {
        var parameterLooper = new[] { true, false };

        foreach (var item in parameterLooper)
        {
            Socket.SocketKeepaliveEnable = item;
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success);
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_Socket_SocketNagleDisable()
    {
        var parameterLooper = new[] { true, false };

        foreach (var item in parameterLooper)
        {
            Socket.SocketNagleDisable = item;
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success);
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_Socket_SocketTimeoutMs()
    {
        var parameterLooper = new[] { 10, 60000 };

        foreach (var item in parameterLooper)
        {
            Socket.SocketTimeoutMs = item;
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success);

            // A 10 ms socket timeout is below the network latency to the cloud broker, so delivery is not guaranteed.
            if (item > 10)
                ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_Socket_SocketConnectionSetupTimeoutMs()
    {
        var parameterLooper = new[] { 1000, 30000 };

        foreach (var item in parameterLooper)
        {
            Socket.SocketConnectionSetupTimeoutMs = item;
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success);
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_Socket_SocketMaxFails()
    {
        var parameterLooper = new[] { 0, 1, 2 };

        foreach (var item in parameterLooper)
        {
            Socket.SocketMaxFails = item;
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success);
            ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
        }
    }

    [Test]
    public async Task Kafka_Consume_Basic_Socket_SocketReceiveBufferBytes()
    {
        var parameterLooper = new[] { 0, 1, 2 };

        foreach (var item in parameterLooper)
        {
            Socket.SocketReceiveBufferBytes = item;
            await ProduceTestMessage(isBasic: true, msgKey: null, msg: Message, records: null, schema: null);

            var result = Kafka.Consume(Input, Conn(), Options, CancellationToken.None);
            ClassicAssert.IsTrue(result.Success);

            // Tiny receive buffers prevent the broker connection from delivering messages.
            if (item == 0)
                ClassicAssert.IsTrue(result.Data.Any(x => x.Value.Contains(Message)));
        }
    }
}
