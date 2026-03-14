using DeterministicContextBudgeting.Domain;

namespace DeterministicContextBudgeting.App;

public sealed class EcommerceSupportScenario
{
    public required string ScenarioName { get; init; }

    public required string SystemInstructions { get; init; }

    public required string UserTask { get; init; }

    public required IReadOnlyCollection<ContextBlock> ContextBlocks { get; init; }

    public static EcommerceSupportScenario Create() =>
        new()
        {
            ScenarioName = "E-commerce Refund and Resolution Assistant",
            SystemInstructions = """
You are a customer support assistant for an e-commerce business.
Use only information provided in the context blocks.
If the customer is not eligible for an immediate refund, explain the next compliant step.
Keep the answer professional and short.
Return final answer only. Do not include hidden reasoning or <think> tags.
""",
            UserTask = """
Customer asks for a refund because the package arrived late and damaged.
Decide:
1) whether to approve refund now
2) the next operational action
3) what missing evidence is still needed
Format:
- Decision:
- Next Action:
- Missing Evidence:
""",
            ContextBlocks = BuildContextBlocks()
        };

    private static IReadOnlyCollection<ContextBlock> BuildContextBlocks() =>
        new List<ContextBlock>
        {
            new(
                blockId: "CUSTOMER_MESSAGE",
                source: "support-ticket",
                content: """
Customer says the blender jar arrived cracked and delivery was 4 days late.
Customer requests full refund and asks if return shipping is required.
Order ID: ORD-884120.
""",
                priority: 100,
                observedAtUtc: new DateTimeOffset(2026, 3, 13, 13, 18, 0, TimeSpan.Zero),
                isRequired: true),

            new(
                blockId: "ORDER_RECORD",
                source: "order-system",
                content: """
Order ORD-884120 purchased on 2026-03-01.
Item: KitchenPro Blender X2, price $149.00.
Delivered on 2026-03-10, original ETA was 2026-03-06.
""",
                priority: 98,
                observedAtUtc: new DateTimeOffset(2026, 3, 13, 13, 17, 0, TimeSpan.Zero),
                isRequired: true),

            new(
                blockId: "REFUND_POLICY",
                source: "policy-service",
                content: """
Damaged-on-arrival items are eligible for full refund or replacement.
Photo evidence is recommended but can be waived for first-time damage claims under $200.
Late-delivery compensation is 10% store credit when delay exceeds 2 days.
""",
                priority: 95,
                observedAtUtc: new DateTimeOffset(2026, 2, 21, 9, 0, 0, TimeSpan.Zero),
                isRequired: true),

            new(
                blockId: "CUSTOMER_HISTORY",
                source: "crm",
                content: """
Customer has 7 previous orders, no fraud flags, no prior damage claims.
Average satisfaction score: 4.8/5.
""",
                priority: 80,
                observedAtUtc: new DateTimeOffset(2026, 3, 13, 13, 16, 0, TimeSpan.Zero)),

            new(
                blockId: "SHIPMENT_EVENT_LOG",
                source: "carrier-events",
                content: """
Shipment had weather delay at regional hub for 48 hours.
Final-mile delivery scan confirms package handed to resident.
No explicit external damage noted in carrier scan.
""",
                priority: 74,
                observedAtUtc: new DateTimeOffset(2026, 3, 10, 18, 35, 0, TimeSpan.Zero)),

            new(
                blockId: "INVENTORY_STATUS",
                source: "inventory-system",
                content: """
Blender X2 is currently in stock in two nearby fulfillment centers.
Replacement dispatch can occur same business day.
""",
                priority: 62,
                observedAtUtc: new DateTimeOffset(2026, 3, 13, 13, 12, 0, TimeSpan.Zero)),

            new(
                blockId: "SLA_PLAYBOOK",
                source: "support-runbook",
                content: """
For damaged goods with strong customer history:
- prioritize one-touch resolution
- avoid requesting unnecessary return shipment for low-cost damaged parts
- close ticket with explicit refund timeline
""",
                priority: 66,
                observedAtUtc: new DateTimeOffset(2026, 1, 12, 10, 0, 0, TimeSpan.Zero))
        };
}
