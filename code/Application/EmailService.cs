namespace FootballSystem.Application;
using FootballSystem.UI;


using System.Threading.Tasks;

public class EmailService
{
    public async Task<bool> sendEmail(string email, string text)
    {
        ConsolePanes.log($"EmailService.sendEmail(email={email})");

        Console.WriteLine($"Sending an email to {email}...");
        await Task.Delay(1000);
        Console.WriteLine("====== EMAIL ======");
        Console.WriteLine(text);
        Console.WriteLine("===================");
        return true;
    }
}
