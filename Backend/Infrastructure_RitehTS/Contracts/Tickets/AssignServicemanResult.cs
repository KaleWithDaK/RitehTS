namespace Infrastructure_RitehTS.Contracts.Tickets;

public enum AssignServicemanError
{
    None,
    TicketNotFound,
    TicketAlreadyResolved,
    ServicemanNotFound,
    ServicemanNotInYourDepartement,
    AlreadyAssigned
}

public sealed record AssignServicemanResult(TicketDto? Ticket, AssignServicemanError Error)
{
    public static AssignServicemanResult Success(TicketDto ticket) => new(ticket, AssignServicemanError.None);
    public static AssignServicemanResult Fail(AssignServicemanError error) => new(null, error);
}
