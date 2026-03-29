# BurgerKing.LoyaltyEventProcessor

## Overview
BurgerKing.LoyaltyEventProcessor is a backend technical test solution built with .NET 8 Azure Functions (isolated worker). It receives loyalty events over HTTP, validates and deduplicates them, classifies event types through configuration in Azure Table Storage, publishes events to Azure Service Bus, routes processing by country through subscriptions, and persists processing state in Azure Table Storage.

## Requirements Covered
- HTTP endpoint for inbound events is implemented through the ReceiveLoyaltyEvent function.
- Payload validation is applied before any downstream processing.
- Country routing is handled through Service Bus subscription filters for SE, NO, and DK.
- Processing is separated between ProfileUpdate and CustomerEvent categories.
- Duplicate prevention is implemented using eventId lookup in ProcessedEvents.
- Failure handling is implemented with try/catch in processors and failed payload persistence.
- Failed messages are stored in the FailedEvents table for investigation and replay workflows.
- Structured logging is used across receive, classification, publish, and processing steps.

## Solution Architecture
The solution consists of three main layers:

1. Ingestion layer (HTTP Function)
- ReceiveLoyaltyEvent accepts inbound JSON events.
- ValidationService validates mandatory fields and country.
- DeduplicationService checks ProcessedEvents to prevent duplicate processing.
- EventTypeMappingService resolves message category from EventTypeMappings.
- ServiceBusEventPublisher publishes to the loyalty-events-topic with message metadata.

2. Messaging and routing layer (Azure Service Bus)
- A single topic is used for event fan-out.
- Country-specific subscriptions route traffic to dedicated functions.
- The country value is provided as message metadata and evaluated by subscription filters configured in Azure.

3. Processing layer (Service Bus Functions + shared service)
- Three country-specific trigger functions receive messages from se-events, no-events, and dk-events.
- Common processing logic is centralized in LoyaltyEventProcessorService.
- Category-driven paths call either HandleProfileUpdateAsync or HandleCustomerEventAsync.
- CustomerProfileService persists latest customer snapshots.
- FailedEventService stores failures in FailedEvents.

```mermaid
flowchart LR
    A[HTTP Client] --> B[ReceiveLoyaltyEvent Function]
    B --> C[ValidationService]
    C --> D[DeduplicationService\nProcessedEvents]
    D --> E[EventTypeMappingService\nEventTypeMappings]
    E --> F[ServiceBusEventPublisher]
    F --> G[Service Bus Topic\nloyalty-events-topic]

    G --> H[Subscription se-events]
    G --> I[Subscription no-events]
    G --> J[Subscription dk-events]

    H --> K[ProcessSeLoyaltyEvent]
    I --> L[ProcessNoLoyaltyEvent]
    J --> M[ProcessDkLoyaltyEvent]

    K --> N[LoyaltyEventProcessorService]
    L --> N
    M --> N

    N --> O[ProfileUpdate Path]
    N --> P[CustomerEvent Path]

    O --> Q[CustomerProfileService\nCustomerProfile]
    P --> Q

    K -. failure .-> R[FailedEventService\nFailedEvents]
    L -. failure .-> R
    M -. failure .-> R
```

## Azure Components Used
- Azure Function App
  - Hosts HTTP and Service Bus triggered functions.
- Azure Service Bus namespace
  - Contains topic loyalty-events-topic and subscriptions se-events, no-events, dk-events.
- Azure Storage Account
  - Provides Azure Table Storage tables used by the solution.
- Azure Table Storage tables
  - ProcessedEvents, FailedEvents, CustomerProfile, EventTypeMappings.
- Application Insights
  - Collects logs, traces, and operational telemetry from the Function App.

## Processing Flow
1. A client sends an HTTP POST request to ReceiveLoyaltyEvent.
2. The payload is deserialized and validated.
3. The eventId is checked in ProcessedEvents to detect duplicates.
4. EventTypeMappings is queried to resolve messageCategory from eventType.
5. The event is published to loyalty-events-topic with metadata including country and messageCategory.
6. Azure Service Bus subscription filters route the message to the correct country subscription.
7. The country-specific function trigger receives the message.
8. Shared logic in LoyaltyEventProcessorService handles ProfileUpdate or CustomerEvent.
9. CustomerProfile is upserted when profile or relevant customer event updates are processed.
10. If processing fails, details are persisted to FailedEvents and the function rethrows.

```mermaid
sequenceDiagram
    participant Client
    participant HTTP as ReceiveLoyaltyEvent
    participant Map as EventTypeMappings
    participant Topic as loyalty-events-topic
    participant Sub as Country Subscription
    participant Fn as Country Function
    participant Proc as LoyaltyEventProcessorService
    participant Profile as CustomerProfile Table
    participant Failed as FailedEvents Table

    Client->>HTTP: POST loyalty event
    HTTP->>HTTP: Validate payload
    HTTP->>HTTP: Check duplicate (ProcessedEvents)
    HTTP->>Map: Resolve messageCategory by eventType
    Map-->>HTTP: CustomerEvent or ProfileUpdate
    HTTP->>Topic: Publish message with country + messageCategory
    Topic->>Sub: Route by country filter
    Sub->>Fn: Deliver message
    Fn->>Proc: HandleAsync(loyaltyEvent, category)
    alt category = ProfileUpdate
        Proc->>Profile: Upsert latest profile snapshot
    else category = CustomerEvent
        Proc->>Proc: Simulate downstream customer processing
        Proc->>Profile: Upsert profile when relevant
    end
    Fn-->>Fn: Log success
    opt exception
        Fn->>Failed: Save failed message details
        Fn-->>Fn: Rethrow for runtime retry behavior
    end
```

## Event Classification Approach
Event classification is configuration-driven through the EventTypeMappings table. The implementation avoids hardcoded category mapping in code.

How it works:
- PartitionKey is mapping.
- RowKey is eventType.
- MessageCategory defines whether the message is treated as ProfileUpdate or CustomerEvent.
- IsActive controls whether a mapping entry is used.
- If a mapping is not found or inactive, the default category is CustomerEvent.

Example mappings:
- LOYALTY_POINTS_ADDED -> CustomerEvent
- CUSTOMER_PROFILE_UPDATED -> ProfileUpdate

## Duplicate Handling
Duplicate detection is implemented with the ProcessedEvents table:
- eventId is used as the lookup key.
- If an eventId already exists, the request is treated as duplicate and not republished.
- Non-duplicate events are saved to ProcessedEvents before publish.

This design prevents repeated processing from duplicate inbound submissions.

## Failed Message Handling
Failed message handling is implemented in the Service Bus processor functions:
- Processing is wrapped in try/catch.
- On exception, eventId, payload, and error details are persisted to FailedEvents.
- The exception is rethrown so Azure Functions runtime behavior can apply retries according to host/runtime configuration.

Retry note:
- The code supports retry-compatible behavior through rethrowing exceptions.
- Explicit custom retry policies and replay tooling are not fully implemented in this project.

## Logging and Monitoring
The solution uses structured logging to trace key actions:
- Request reception
- Validation and duplicate decisions
- Resolved message category
- Publish success
- Country-specific processing
- Category-specific handling
- Customer profile upsert operations
- Failures and persisted error details

Application Insights can be used to:
- Track end-to-end event flow
- Monitor failure rates and processing latency
- Query logs by eventId, customerId, country, and category

## Data Storage Design
### ProcessedEvents
Purpose:
- Deduplication store to prevent repeated processing.

Key usage:
- PartitionKey: events
- RowKey: eventId
- Stores metadata such as country, eventType, received timestamp.

### FailedEvents
Purpose:
- Failure audit store for troubleshooting and replay support.

Key usage:
- PartitionKey: failed
- RowKey: generated unique ID
- Stores original payload, eventId, error message, failed timestamp.

### CustomerProfile
Purpose:
- Latest customer state snapshot.

Key usage:
- PartitionKey: customer
- RowKey: customerId
- Stores CustomerId, Email, Country, Points, LastUpdatedUtc.

### EventTypeMappings
Purpose:
- Configuration-based mapping from eventType to processing category.

Key usage:
- PartitionKey: mapping
- RowKey: eventType
- Stores EventType, MessageCategory, IsActive.

## Assumptions Made
- The technical case provided one explicit event type example, so additional event types were modeled as assumptions for classification examples.
- Event classification is configuration-driven through EventTypeMappings and not hardcoded.
- CustomerProfile is designed as a latest-state snapshot table, not a full history log.
- Country routing is implemented through Azure Service Bus subscription filters.
- Profile updates and customer events share a common loyalty event envelope.

## How to Run Locally
1. Ensure prerequisites are installed:
- .NET 8 SDK
- Azure Functions Core Tools v4

2. Configure local settings in local.settings.json:
- StorageConnection
- ServiceBusConnection

3. Build the project:

```bash
dotnet build
```

4. Start the Azure Functions host:

```bash
func start
```

5. Send HTTP requests to the ReceiveLoyaltyEvent endpoint exposed by the local host.

## How to Test
Use HTTP POST requests against the local endpoint and verify behavior through logs and table data.

Example request shape:

```json
{
  "eventId": "evt-1001",
  "customerId": "cust-2001",
  "email": "user@example.com",
  "country": "SE",
  "eventType": "LOYALTY_POINTS_ADDED",
  "points": 50,
  "timestamp": "2026-03-29T12:00:00Z"
}
```

Test scenarios:

1. Valid SE event
- country: SE
- Expected: accepted, published, routed to se-events, processed successfully.

2. Valid NO event
- country: NO
- Expected: accepted, published, routed to no-events, processed successfully.

3. Valid DK event
- country: DK
- Expected: accepted, published, routed to dk-events, processed successfully.

4. Invalid country
- country: FI
- Expected: validation error from HTTP function.

5. Missing eventId
- Remove eventId
- Expected: validation error from HTTP function.

6. Profile update event
- eventType mapped to ProfileUpdate in EventTypeMappings
- Expected: profile update path runs and CustomerProfile is upserted.

7. Duplicate event test
- Submit same eventId twice
- Expected: second request detected as duplicate and ignored for publish.

## Deployment Approach
A high-level Azure deployment approach:

1. Provision infrastructure
- Function App
- Service Bus namespace with topic loyalty-events-topic
- Subscriptions: se-events, no-events, dk-events
- Storage account with required tables
- Application Insights

2. Configure Function App settings
- StorageConnection
- ServiceBusConnection

3. Configure Service Bus subscription filters in Azure
- se-events filter: country = 'SE'
- no-events filter: country = 'NO'
- dk-events filter: country = 'DK'

4. Deploy function code
- Deploy via CI/CD or Azure Functions publish flow.

5. Seed EventTypeMappings
- Add active mappings for relevant event types and categories.

## Possible Improvements
- Add explicit retry policies and poison message strategy at function/host level.
- Build DLQ replay tooling for controlled operational recovery.
- Add Infrastructure as Code with Bicep or Terraform.
- Add authentication and authorization for the HTTP endpoint.
- Expand automated testing with unit, integration, and contract tests.
- Add stronger schema validation and versioning for event payloads.

## Conclusion
This solution provides a clean and configurable Azure-based loyalty event processing backend. It combines HTTP ingestion, validation, deduplication, configurable event classification, country-based routing, category-specific processing, customer profile snapshot persistence, and failure persistence. The architecture is simple, extensible, and aligned with cloud-native messaging patterns while keeping operational behavior observable through structured logging and Application Insights.
