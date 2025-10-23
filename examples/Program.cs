using System;
using System.Linq;
using System.Threading.Tasks;

namespace Dag4.Net.Examples;

/// <summary>
/// Main entry point that dispatches to different example programs.
/// </summary>
public class Program
{
    public static async Task Main(string[] args)
    {
        // Check if first arg is a command
        if (args.Length > 0 && !args[0].StartsWith("DAG"))
        {
            var command = args[0].ToLower();

            switch (command)
            {
                case "send":
                case "tx":
                case "transaction":
                    // Pass remaining args for send command
                    var sendArgs = args.Skip(1).ToArray();
                    await SendTransaction.Main(sendArgs);
                    return;

                case "load":
                    // Load wallet
                    WalletManager.Main(new[] { "load" });
                    return;

                case "wallet":
                case "generate":
                    // Generate new wallet
                    WalletManager.Main(Array.Empty<string>());
                    return;

                case "help":
                case "--help":
                case "-h":
                    ShowHelp();
                    return;

                default:
                    Console.WriteLine($"Unknown command: {command}");
                    Console.WriteLine("Run 'dotnet run help' for usage information.\n");
                    return;
            }
        }

        // Default: generate wallet
        WalletManager.Main(args);
    }

    private static void ShowHelp()
    {
        Console.WriteLine("=== Dag4.Net Examples ===\n");
        Console.WriteLine("Usage:");
        Console.WriteLine("  dotnet run [command] [args]\n");
        Console.WriteLine("Commands:");
        Console.WriteLine("  (none)               Generate a new wallet");
        Console.WriteLine("  load                 Load existing wallet from dag-wallet.json");
        Console.WriteLine("  send                 Send a transaction (interactive)");
        Console.WriteLine("  send <to> <amount>   Send a transaction to address\n");
        Console.WriteLine("Examples:");
        Console.WriteLine("  dotnet run                          # Generate new wallet");
        Console.WriteLine("  dotnet run load                     # Load wallet");
        Console.WriteLine("  dotnet run send                     # Send transaction (interactive)");
        Console.WriteLine("  dotnet run send DAG88... 10.5       # Send 10.5 DAG\n");
    }
}
