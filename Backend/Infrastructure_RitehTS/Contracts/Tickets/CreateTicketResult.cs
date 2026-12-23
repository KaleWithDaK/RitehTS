namespace Infrastructure_RitehTS.Contracts.Tickets;

public enum CreateTicketError
{
    None,
    CategoryNotFound,
    CategoryIsGroup,
    DepartementNotFound,
    LocationNotFound,
    ParentTicketNotFound,
    OnlyLeadsReportForOthers,
    ReporterNotFound
}

public sealed record CreateTicketResult(TicketDto? Ticket, CreateTicketError Error)
{
    public static CreateTicketResult Success(TicketDto ticket) => new(ticket, CreateTicketError.None);
    public static CreateTicketResult Fail(CreateTicketError error) => new(null, error);
}
