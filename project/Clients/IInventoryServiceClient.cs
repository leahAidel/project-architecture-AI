namespace project.Clients
{
    public interface IInventoryServiceClient
    {
        // Throws ArgumentException/InvalidOperationException on a validation
        // failure (mapped to 400 by CardController). Returns normally if
        // InventoryService confirms availability, or if it can't be reached
        // (fail-open — the monolith's own check below remains authoritative).
        Task ValidateAvailability(int giftId, int quantity);
    }
}
