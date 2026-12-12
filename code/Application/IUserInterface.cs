namespace FootballSystem.Application;

public interface IUserInterface
{
    string readText(string prompt, string fallback);
    int readInt(string prompt, int fallback);
    double readDouble(string prompt, double fallback);
    int readTimestamp(string prompt, int fallback);
    int? requestScan();
    void pause();
    void waitForEnter();
}
