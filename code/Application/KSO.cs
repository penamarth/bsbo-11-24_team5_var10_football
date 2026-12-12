namespace FootballSystem.Application;

using System.Threading.Tasks;

public class KSO
{
    private readonly FTS server;

    public KSO(FTS server)
    {
        this.server = server;
    }

    public Task startPurchase() => server.startPurchase();
    public Task startRefund() => server.startRefund();
    public void runAnalytics() => server.runAnalytics();
}
