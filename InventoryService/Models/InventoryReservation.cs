namespace InventoryService.Models
{
    public enum ReservationOutcome
    {
        Reserved = 1,
        Rejected = 2
    }

    // Idempotency ledger: one row per OrderId. A duplicate OrderPlaced message
    // for the same OrderId finds this row and republishes the stored outcome
    // instead of re-checking/re-decrementing stock (see
    // docs/phase-4-messaging-saga-cache.md, "Idempotency").
    public class InventoryReservation
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int GiftId { get; set; }
        public int Quantity { get; set; }
        public ReservationOutcome Outcome { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
