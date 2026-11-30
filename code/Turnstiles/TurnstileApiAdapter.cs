namespace FootballSystem.Turnstiles;
using FootballSystem.UI;


using System.Threading.Tasks;

public class TurnstileApiAdapter : ITurnstileAdapter
{
    public bool unlock(int turnstileId)
    {
        ConsolePanes.log($"TurnstileApiAdapter.unlock(turnstileId={turnstileId})");
        Task.Delay(300).GetAwaiter().GetResult();
        return true;
    }

    public bool @lock(int turnstileId)
    {
        ConsolePanes.log($"TurnstileApiAdapter.lock(turnstileId={turnstileId})");
        Task.Delay(300).GetAwaiter().GetResult();
        return true;
    }

    public string getStatus(int turnstileId)
    {
        ConsolePanes.log($"TurnstileApiAdapter.getStatus(turnstileId={turnstileId})");
        Task.Delay(300).GetAwaiter().GetResult();
        return "waiting";
    }
}
