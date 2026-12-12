namespace FootballSystem.Application;

using System.Threading.Tasks;

public class TurnstileClient
{
    private readonly FTS server;
    public int turnstileId { get; }

    public TurnstileClient(FTS server, int turnstileId = 1)
    {
        this.server = server;
        this.turnstileId = turnstileId;
    }

    public Task startUseTicket() => server.startUseTicket();
}
