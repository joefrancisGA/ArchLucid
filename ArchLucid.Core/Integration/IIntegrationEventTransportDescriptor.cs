namespace ArchLucid.Core.Integration;

/// <summary>Optional diagnostic category reported by the active transport, not an endpoint or recipient.</summary>
public interface IIntegrationEventTransportDescriptor
{
    IntegrationEventTransport Transport { get; }
}

public enum IntegrationEventTransport
{
    Unknown,
    AzureServiceBus,
}
