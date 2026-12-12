using FootballSystem.Application;
using FootballSystem.Events;
using FootballSystem.Banking;
using FootballSystem.Passes;

using System;
using System.Threading.Tasks;

namespace FootballSystem;

using FootballSystem.UI;


class Program
{
    static async Task Main(string[] args)
    {
        ConsolePanes.init();
        ConsolePanes.log("Program.Main()");

        EventRepository eventRepo = new();
        PassRepository passRepo = new();
        SberbankApiAdapter bank = new();
        EmailService email = new();

        FTS fts = new(passRepo, eventRepo, bank, email);
        await fts.run();
    }
}
