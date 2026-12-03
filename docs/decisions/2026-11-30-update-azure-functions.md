# Keep Azure Functions integration in sync with the transport

## Context

Azure Functions integration allows hosting an NServiceBus endpoint that uses Azure Service Bus transport in Azure Functions, e.g., in order to use pay-per-use billing. Azure Functions integration is implemented in two repositories:
- https://github.com/Particular/NServiceBus.AzureFunctions
- https://github.com/Particular/NServiceBus.AzureFunctions.Worker.ServiceBus

The [InProcess hosting option](https://github.com/Particular/NServiceBus.AzureFunctions.InProcess.ServiceBus) has been retired.

The Release issue template ensures that whenever Azure Service Bus transport is released, Azure Functions integration is considered. An approval test in the Functions repository ensures that all transport settings are mapped to integration settings (unless explicitly opted out).

## Decision

As a principle there should be feature parity between the transport and the Azure Functions integration. This principle is implemented in the approval test mentioned above. The feature parity, however, does not have to be implemented immediately when the transport changes. Those who release the transport have to decide if the Functions integration changes

- should be included in scope and implemented immediately
- could be delayed

If the decision is to delay the implementation of the feature parity, an issue in the Functions repository needs to be created that describes the missing feature so that it can be picked up later

## Consequences

The Functions integration may lag behind the transport in terms of features

## Alternative approaches

### Enforce feature parity

The alternative is to always enforce feature parity. This means that each new feature in the transport has to be implemented in Functions integration immediately. The advantage of this alternative is the fact that users have the same experience regardless how they use the Azure Service Bus transport. The disadvantage is that some less popular features would cost much more in terms of development effort without clear return-on-investment.
