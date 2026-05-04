namespace Database_Final.Server.Security;

public sealed record CurrentUser(int UserId, int BusinessId, string Email);

public interface ICurrentUserAccessor
{
    CurrentUser GetRequiredCurrentUser();
}
