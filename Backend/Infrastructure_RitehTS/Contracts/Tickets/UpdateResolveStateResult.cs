namespace Infrastructure_RitehTS.Contracts.Tickets;

public enum UpdateResolveStateError
{
    None,
    TicketNotFound,
    NothingToUpdate,
    DetailsNeedOneServiceman
}

public sealed record UpdateResolveStateResult(TicketDto? Ticket, UpdateResolveStateError Error)
{
    public static UpdateResolveStateResult Success(TicketDto ticket) => new(ticket, UpdateResolveStateError.None);
    public static UpdateResolveStateResult Fail(UpdateResolveStateError error) => new(null, error);
}
