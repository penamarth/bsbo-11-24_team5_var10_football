namespace FootballSystem.Banking;
using FootballSystem.UI;


using System.Threading.Tasks;

public class SberbankApiAdapter : IBankAdapter
{
    public async Task<bool> refund(string receiver, string description, double amount)
    {
        ConsolePanes.log($"SberbankApiAdapter.refund(receiver={receiver}, amount={amount:F2})");
        await Task.Delay(1000);
        return true;
    }

    public async Task<string?> startPurchase(string description, double amount)
    {
        ConsolePanes.log($"SberbankApiAdapter.startPurchase(description={description}, amount={amount:F2})");
        await Task.Delay(1000);
        return "https://bank.purchase.link/random-purchase-id";
    }

    public async Task<string> confirmPurchase(string url)
    {
        ConsolePanes.log($"SberbankApiAdapter.confirmPurchase(url={url})");
        await Task.Delay(1000);
        return "success";
    }
}
