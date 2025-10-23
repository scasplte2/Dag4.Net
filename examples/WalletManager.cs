using System;
using System.IO;
using System.Text.Json;
using System.Security.Cryptography;
using Dag4.Net;

namespace Dag4.Net.Examples;

/// <summary>
/// Wallet information structure for persistence.
/// </summary>
public class WalletInfo
{
    public string Address { get; set; } = "";
    public string PublicKey { get; set; } = "";
    public string PrivateKey { get; set; } = "";
    public string Network { get; set; } = "integrationnet";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Manages wallet generation, storage, and loading.
/// </summary>
public class WalletManager
{
    private const string WalletFileName = "dag-wallet.json";

    public static void Main(string[] args)
    {
        Console.WriteLine("=== Dag4.Net Wallet Manager ===\n");

        if (args.Length > 0 && args[0] == "load")
        {
            LoadWallet();
        }
        else
        {
            GenerateAndSaveWallet();
        }
    }

    // Non-static entry point for use by dispatcher
    public static void Execute(string[] args) => Main(args);

    public static WalletInfo GenerateAndSaveWallet()
    {
        // Generate a new random 32-byte private key
        var privateKey = new byte[32];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(privateKey);
        }

        var privateKeyHex = Convert.ToHexString(privateKey).ToLowerInvariant();

        // Create wallet from private key
        var wallet = DagAddress.FromPrivateKeyHex(privateKeyHex);
        var walletInfo = new WalletInfo
        {
            Address = wallet.ToDagAddress(),
            PublicKey = wallet.ToPublicKeyHex(),
            PrivateKey = privateKeyHex
        };

        // Save to file
        var json = JsonSerializer.Serialize(walletInfo, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        File.WriteAllText(WalletFileName, json);

        // Display wallet information
        Console.WriteLine("✅ New wallet generated and saved!\n");
        Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        Console.WriteLine($"File:        {Path.GetFullPath(WalletFileName)}");
        Console.WriteLine($"Address:     {walletInfo.Address}");
        Console.WriteLine($"Public Key:  {walletInfo.PublicKey}");
        Console.WriteLine($"Created:     {walletInfo.CreatedAt:yyyy-MM-dd HH:mm:ss} UTC");
        Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n");

        Console.WriteLine("⚠️  IMPORTANT - Keep your wallet file secure!");
        Console.WriteLine("   • Back up this file to a safe location");
        Console.WriteLine("   • Never share the private key with anyone");
        Console.WriteLine("   • If you lose this file, you lose access to your funds\n");

        Console.WriteLine("💰 Fund this address using the IntegrationNet faucet:");
        Console.WriteLine($"   https://faucet-integrationnet.constellationnetwork.io");
        Console.WriteLine($"   Address: {walletInfo.Address}\n");

        Console.WriteLine($"📋 To load this wallet later:");
        Console.WriteLine($"   dotnet run --project examples load\n");

        return walletInfo;
    }

    public static WalletInfo? LoadWallet()
    {
        if (!File.Exists(WalletFileName))
        {
            Console.WriteLine($"❌ Wallet file not found: {WalletFileName}");
            Console.WriteLine("   Run without arguments to generate a new wallet.\n");
            return null;
        }

        var json = File.ReadAllText(WalletFileName);
        var walletInfo = JsonSerializer.Deserialize<WalletInfo>(json);

        if (walletInfo == null)
        {
            Console.WriteLine("❌ Failed to load wallet file.");
            return null;
        }

        Console.WriteLine("✅ Wallet loaded successfully!\n");
        Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        Console.WriteLine($"Address:     {walletInfo.Address}");
        Console.WriteLine($"Public Key:  {walletInfo.PublicKey}");
        Console.WriteLine($"Network:     {walletInfo.Network}");
        Console.WriteLine($"Created:     {walletInfo.CreatedAt:yyyy-MM-dd HH:mm:ss} UTC");
        Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n");

        return walletInfo;
    }

    public static DagAddress GetWallet(WalletInfo walletInfo)
    {
        return DagAddress.FromPrivateKeyHex(walletInfo.PrivateKey);
    }
}
