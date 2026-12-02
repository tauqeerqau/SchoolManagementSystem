namespace SchoolManagement.Application.Authentication;

public sealed record AdminRegistrationResponse(
    string UserId,
    string FirstName,
    string LastName,
    string Email);
