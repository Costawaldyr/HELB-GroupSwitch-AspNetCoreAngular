namespace GroupSwitch.Data.Repositories.Interfaces
{
    public interface IUserAccessTransaction : IAsyncDisposable
    {
        Task CommitAsync(CancellationToken cancellationToken = default);
    }
}
