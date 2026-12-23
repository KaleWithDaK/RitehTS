using System.ComponentModel.DataAnnotations;
using Infrastructure_RitehTS.Contracts.Auth;
using Infrastructure_RitehTS.Contracts.Tickets;
using Ticket_RitehTS.Entities;

namespace UnitTests_RitehTS.Validation;

/// <summary>
/// The DataAnnotations on request DTOs are what [ApiController] turns into 400 responses.
/// </summary>
[TestClass]
public sealed class RequestValidationTests
{
    private static string[] InvalidMembers(object request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);
        return results.SelectMany(r => r.MemberNames).ToArray();
    }

    private static SignupRequest Signup(string email = "user@ritehts.local", string username = "user", string password = "Password1") =>
        new() { Email = email, Username = username, Password = password };

    private static string EmailOfLength(int length) => new string('a', length - "@ritehts.local".Length) + "@ritehts.local";

    [TestMethod]
    public void SignupRequest_ValidValues_HasNoErrors()
    {
        Assert.IsEmpty(InvalidMembers(Signup()));
    }

    [TestMethod]
    [DataRow(2, false, DisplayName = "2 characters is too short")]
    [DataRow(3, true, DisplayName = "3 characters is the minimum")]
    [DataRow(50, true, DisplayName = "50 characters is the maximum")]
    [DataRow(51, false, DisplayName = "51 characters is too long")]
    public void SignupRequest_UsernameLength_MustBeBetween3And50(int length, bool expectedValid)
    {
        var invalid = InvalidMembers(Signup(username: new string('u', length)));

        Assert.AreEqual(expectedValid, !invalid.Contains(nameof(SignupRequest.Username)));
    }

    [TestMethod]
    [DataRow(7, false, DisplayName = "7 characters is too short")]
    [DataRow(8, true, DisplayName = "8 characters is the minimum")]
    [DataRow(128, true, DisplayName = "128 characters is the maximum")]
    [DataRow(129, false, DisplayName = "129 characters is too long")]
    public void SignupRequest_PasswordLength_MustBeBetween8And128(int length, bool expectedValid)
    {
        var invalid = InvalidMembers(Signup(password: new string('p', length)));

        Assert.AreEqual(expectedValid, !invalid.Contains(nameof(SignupRequest.Password)));
    }

    [TestMethod]
    [DataRow("not-an-email", DisplayName = "No @ sign")]
    [DataRow("", DisplayName = "Empty")]
    public void SignupRequest_MalformedEmail_IsInvalid(string email)
    {
        CollectionAssert.Contains(InvalidMembers(Signup(email: email)), nameof(SignupRequest.Email));
    }

    [TestMethod]
    [DataRow(256, true, DisplayName = "256 characters is the maximum")]
    [DataRow(257, false, DisplayName = "257 characters is too long")]
    public void SignupRequest_EmailLength_MustBeAtMost256(int length, bool expectedValid)
    {
        var invalid = InvalidMembers(Signup(email: EmailOfLength(length)));

        Assert.AreEqual(expectedValid, !invalid.Contains(nameof(SignupRequest.Email)));
    }

    [TestMethod]
    public void LoginRequest_ValidValues_HasNoErrors()
    {
        Assert.IsEmpty(InvalidMembers(new LoginRequest { Email = "user@ritehts.local", Password = "x" }));
    }

    [TestMethod]
    public void LoginRequest_MissingPasswordAndMalformedEmail_ReportsBoth()
    {
        var invalid = InvalidMembers(new LoginRequest { Email = "user-at-ritehts", Password = "" });

        CollectionAssert.AreEquivalent(new[] { nameof(LoginRequest.Email), nameof(LoginRequest.Password) }, invalid);
    }

    [TestMethod]
    [DataRow(200, 10000, true, DisplayName = "Name 200 and body 10000 characters are the maximums")]
    [DataRow(201, 10, false, DisplayName = "Name of 201 characters is too long")]
    [DataRow(10, 10001, false, DisplayName = "Body of 10001 characters is too long")]
    [DataRow(0, 10, false, DisplayName = "Empty name is rejected")]
    [DataRow(10, 0, false, DisplayName = "Empty body is rejected")]
    public void CreateTicketRequest_Lengths_AreLimited(int nameLength, int bodyLength, bool expectedValid)
    {
        var request = new CreateTicketRequest
        {
            TicketName = new string('n', nameLength), TicketBody = new string('b', bodyLength), CategoryId = Guid.NewGuid()
        };

        Assert.AreEqual(expectedValid, InvalidMembers(request).Length == 0);
    }

    [TestMethod]
    [DataRow(true, false, true, DisplayName = "Category only")]
    [DataRow(false, true, true, DisplayName = "Departement only")]
    [DataRow(true, true, false, DisplayName = "Both are rejected")]
    [DataRow(false, false, false, DisplayName = "Neither is rejected")]
    public void CreateTicketRequest_NeedsEitherCategoryOrDepartement(bool category, bool departement, bool expectedValid)
    {
        var request = new CreateTicketRequest
        {
            TicketName = "Name", TicketBody = "Body",
            CategoryId = category ? Guid.NewGuid() : null, DepartementId = departement ? Guid.NewGuid() : null
        };

        Assert.AreEqual(expectedValid, InvalidMembers(request).Length == 0);
    }

    [TestMethod]
    [DataRow(1, 1, true, DisplayName = "Smallest page")]
    [DataRow(1, 100, true, DisplayName = "Largest page")]
    [DataRow(0, 20, false, DisplayName = "Pages start at 1")]
    [DataRow(1, 0, false, DisplayName = "Empty page is rejected")]
    [DataRow(1, 101, false, DisplayName = "More than 100 per page is rejected")]
    public void GetTicketsRequest_Paging_IsLimited(int page, int pageSize, bool expectedValid)
    {
        Assert.AreEqual(expectedValid, InvalidMembers(new GetTicketsRequest { Page = page, PageSize = pageSize }).Length == 0);
    }

    [TestMethod]
    public void AssignServicemanRequest_NobodyOrNoTime_IsRejected()
    {
        var invalid = InvalidMembers(new AssignServicemanRequest { ServicemanIds = [], Importance = Importance.Urgent, EstimatedHours = 0 });

        CollectionAssert.AreEquivalent(
            new[] { nameof(AssignServicemanRequest.ServicemanIds), nameof(AssignServicemanRequest.EstimatedHours) }, invalid);
    }

    [TestMethod]
    public void UpdateResolveStateRequest_NegativeHoursAndLongNote_AreRejected()
    {
        var invalid = InvalidMembers(new UpdateResolveStateRequest
        {
            State = ResolveState.Fixed, HoursSpent = -1, Note = new string('n', 2001)
        });

        CollectionAssert.AreEquivalent(
            new[] { nameof(UpdateResolveStateRequest.HoursSpent), nameof(UpdateResolveStateRequest.Note) }, invalid);
    }

    [TestMethod]
    public void AssignServicemanRequest_BothValuesPresent_HasNoErrors()
    {
        var request = new AssignServicemanRequest { ServicemanIds = [Guid.NewGuid()], Importance = Importance.NotUrgent };

        Assert.IsEmpty(InvalidMembers(request));
    }

    [TestMethod]
    public void AssignServicemanRequest_MissingValues_ReportsServicemanIdsAndImportance()
    {
        var invalid = InvalidMembers(new AssignServicemanRequest());

        CollectionAssert.AreEquivalent(
            new[] { nameof(AssignServicemanRequest.ServicemanIds), nameof(AssignServicemanRequest.Importance) }, invalid);
    }

    [TestMethod]
    public void UpdateResolveStateRequest_StateWithoutServicemanId_HasNoErrors()
    {
        Assert.IsEmpty(InvalidMembers(new UpdateResolveStateRequest { State = ResolveState.Fixed }));
    }

    [TestMethod]
    public void UpdateResolveStateRequest_MissingState_ReportsState()
    {
        var invalid = InvalidMembers(new UpdateResolveStateRequest { ServicemanId = Guid.NewGuid() });

        CollectionAssert.AreEqual(new[] { nameof(UpdateResolveStateRequest.State) }, invalid);
    }
}
