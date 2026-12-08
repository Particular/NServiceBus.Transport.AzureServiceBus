namespace NServiceBus.Transport.AzureServiceBus.Tests.Receiving;

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Xml;
using AdvancedExtensibility;
using Azure.Messaging.ServiceBus;
using NServiceBus.Transport.AzureServiceBus.Configuration;
using NUnit.Framework;

[TestFixture]
public class ServiceBusReceivedMessageExtensionsTests
{
    [TestCase(0)]
    [TestCase(1)]
    [TestCase(4097)]
    public void Should_decode_legacy_byte_array_body(int length)
    {
        var bytes = new byte[length];
        for (var i = 0; i < bytes.Length; i++)
        {
            bytes[i] = (byte)(i % 256);
        }

        var message = LegacyMessage(SerializeLegacy(typeof(byte[]), bytes));

        Assert.That(message.GetBody().ToArray(), Is.EqualTo(bytes));
    }

    [Test]
    public void Should_reject_legacy_body_with_unexpected_root()
    {
        var message = LegacyMessage(SerializeLegacy(typeof(string), "not a byte array"));

        Assert.Throws<SerializationException>(() => message.GetBody());
    }

    [Test]
    public void Should_reject_null_legacy_byte_array_body()
    {
        var message = LegacyMessage(SerializeLegacy(typeof(byte[]), null));

        Assert.Throws<ArgumentNullException>(() => message.GetBody());
    }

    [Test]
    public void Should_reject_legacy_body_with_top_level_reference()
    {
        const string serializationNamespace = "http://schemas.microsoft.com/2003/10/Serialization/";
        using var stream = new MemoryStream();
        using var writer = XmlDictionaryWriter.CreateBinaryWriter(stream);
        writer.WriteStartElement("base64Binary", serializationNamespace);
        writer.WriteAttributeString("Ref", serializationNamespace, "1");
        writer.WriteEndElement();
        writer.Flush();

        var message = LegacyMessage(new BinaryData(stream.ToArray()));

        Assert.Throws<SerializationException>(() => message.GetBody());
    }

    [Test]
    public void Should_not_decode_body_without_legacy_encoding()
    {
        var body = SerializeLegacy(typeof(byte[]), new byte[] { 1, 2, 3 });
        var message = ServiceBusModelFactory.ServiceBusReceivedMessage(body: body);

        Assert.That(message.GetBody().ToArray(), Is.EqualTo(body.ToArray()));
    }

    [Test]
    public void Should_extract_headers()
    {
        var message = ServiceBusModelFactory.ServiceBusReceivedMessage(messageId: "SomeId",
            contentType: "SomeContentType",
            properties: new Dictionary<string, object>
            {
                ["NServiceBus.Transport.Encoding"] = "SomeEncoding",
                ["Property1"] = "SomeProperty1"
            }, replyTo: "SomeReplyTo", correlationId: "SomeCorrelationId");

        var headers = message.GetNServiceBusHeaders();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(headers.ContainsKey(TransportMessageHeaders.TransportEncoding), Is.False);
            Assert.That(headers["Property1"], Is.EqualTo("SomeProperty1"));
            Assert.That(headers[Headers.ReplyToAddress], Is.EqualTo("SomeReplyTo"));
            Assert.That(headers[Headers.CorrelationId], Is.EqualTo("SomeCorrelationId"));
            Assert.That(headers[Headers.ContentType], Is.EqualTo("SomeContentType"));
        }
    }

    [Test]
    public void Should_use_broker_message_id_when_present()
    {
        var message = ServiceBusModelFactory.ServiceBusReceivedMessage(messageId: "SomeId");

        var messageId = message.GetMessageId();

        Assert.That(messageId, Is.EqualTo("SomeId"));
    }

    [Test]
    public void Should_use_nservicebus_message_id_header_when_broker_message_id_is_missing()
    {
        var message = ServiceBusModelFactory.ServiceBusReceivedMessage(properties: new Dictionary<string, object> { [Headers.MessageId] = "NServiceBusId" });

        var messageId = message.GetMessageId();

        Assert.That(messageId, Is.EqualTo("NServiceBusId"));
    }

    [Test]
    public void Should_use_nservicebus_message_id_header_as_string_when_broker_message_id_is_missing()
    {
        var newGuid = Guid.NewGuid();
        var message = ServiceBusModelFactory.ServiceBusReceivedMessage(properties: new Dictionary<string, object> { [Headers.MessageId] = newGuid });

        var messageId = message.GetMessageId();

        Assert.That(messageId, Is.EqualTo(newGuid.ToString()));
    }

    [Test]
    public void Should_derive_message_id_from_enqueued_time_and_sequence_number_if_not_set()
    {
        var enqueuedTime = DateTimeOffset.UtcNow;
        const long sequenceNumber = 42;
        var message = ServiceBusModelFactory.ServiceBusReceivedMessage(enqueuedTime: enqueuedTime, sequenceNumber: sequenceNumber);

        var messageId = message.GetMessageId();

        Assert.That(messageId, Is.EqualTo(GuidHelper.CreateVersion8(enqueuedTime, sequenceNumber).ToString()));
    }

    [Test]
    public void Should_derive_message_id_from_enqueued_time_and_sequence_number_if_blank_space()
    {
        var enqueuedTime = DateTimeOffset.UtcNow;
        const long sequenceNumber = 42;
        var message = ServiceBusModelFactory.ServiceBusReceivedMessage(messageId: "   ", enqueuedTime: enqueuedTime, sequenceNumber: sequenceNumber);

        var messageId = message.GetMessageId();

        Assert.That(messageId, Is.EqualTo(GuidHelper.CreateVersion8(enqueuedTime, sequenceNumber).ToString()));
    }

    static ServiceBusReceivedMessage LegacyMessage(BinaryData body) =>
        ServiceBusModelFactory.ServiceBusReceivedMessage(body: body, properties: new Dictionary<string, object>
        {
            [TransportMessageHeaders.TransportEncoding] = "wcf/byte-array"
        });

    static BinaryData SerializeLegacy(Type type, object value)
    {
        using var stream = new MemoryStream();
        using var writer = XmlDictionaryWriter.CreateBinaryWriter(stream);
        new DataContractSerializer(type).WriteObject(writer, value);
        writer.Flush();
        return new BinaryData(stream.ToArray());
    }
}