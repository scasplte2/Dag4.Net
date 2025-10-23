using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Dag4.Net;

namespace Dag4.Net.Examples;

/// <summary>
/// Transaction history response from block explorer.
/// </summary>
public class TransactionHistoryResponse
{
    [JsonPropertyName("data")]
    public TransactionData[]? Data { get; set; }
}

public class TransactionData
{
    [JsonPropertyName("hash")]
    public string? Hash { get; set; }

    [JsonPropertyName("ordinal")]
    public long Ordinal { get; set; }

    [JsonPropertyName("source")]
    public string? Source { get; set; }

    [JsonPropertyName("destination")]
    public string? Destination { get; set; }

    [JsonPropertyName("amount")]
    public long Amount { get; set; }

    [JsonPropertyName("fee")]
    public long Fee { get; set; }
}

/// <summary>
/// API response for address last accepted transaction reference.
/// </summary>
public class LastTransactionResponse
{
    [JsonPropertyName("address")]
    public string Address { get; set; } = "";

    [JsonPropertyName("prevHash")]
    public string PrevHash { get; set; } = "";

    [JsonPropertyName("ordinal")]
    public long Ordinal { get; set; }

    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = "";
}

/// <summary>
/// API response for address balance.
/// </summary>
public class AddressBalanceResponse
{
    [JsonPropertyName("data")]
    public AddressBalanceData? Data { get; set; }
}

public class AddressBalanceData
{
    [JsonPropertyName("balance")]
    public long Balance { get; set; }

    [JsonPropertyName("ordinal")]
    public long Ordinal { get; set; }

    [JsonPropertyName("address")]
    public string Address { get; set; } = "";
}

/// <summary>
/// End-to-end example: Send a DAG token transaction on IntegrationNet.
/// </summary>
public class SendTransaction
{
    private const string IntegrationNetL0 = "https://l0-lb-integrationnet.constellationnetwork.io";
    private const string IntegrationNetL1 = "https://l1-lb-integrationnet.constellationnetwork.io";
    private const string IntegrationNetBE = "https://be-integrationnet.constellationnetwork.io";
    private static readonly HttpClient httpClient = new HttpClient();

    public static async Task Main(string[] args)
    {
        Console.WriteLine("=== Dag4.Net Send Transaction ===\n");

        try
        {
            // 1. Load wallet
            var walletInfo = WalletManager.LoadWallet();
            if (walletInfo == null)
            {
                Console.WriteLine("Please generate a wallet first.");
                return;
            }

            var wallet = WalletManager.GetWallet(walletInfo);
            var fromAddress = walletInfo.Address;

            // 2. Check balance
            Console.WriteLine("📊 Checking balance...");
            var balance = await GetAddressBalance(fromAddress);
            if (balance == null)
            {
                Console.WriteLine("❌ Failed to fetch balance. Is the address funded?");
                return;
            }

            var balanceDag = balance.Balance / 100_000_000m;
            Console.WriteLine($"   Balance: {balanceDag:F8} DAG (ordinal: {balance.Ordinal})\n");

            if (balance.Balance == 0)
            {
                Console.WriteLine("❌ Address has zero balance. Please fund it first:");
                Console.WriteLine($"   https://faucet-integrationnet.constellationnetwork.io");
                Console.WriteLine($"   Address: {fromAddress}\n");
                return;
            }

            // 3. Get transaction parameters
            string toAddress;
            if (args.Length > 0)
            {
                toAddress = args[0];
            }
            else
            {
                Console.Write("Enter destination address: ");
                toAddress = Console.ReadLine() ?? "";
            }

            if (string.IsNullOrWhiteSpace(toAddress))
            {
                Console.WriteLine("❌ Invalid destination address.");
                return;
            }

            decimal amount;
            if (args.Length > 1 && decimal.TryParse(args[1], out amount))
            {
                // Amount provided via command line
            }
            else
            {
                Console.Write("Enter amount to send (DAG): ");
                if (!decimal.TryParse(Console.ReadLine(), out amount))
                {
                    Console.WriteLine("❌ Invalid amount.");
                    return;
                }
            }

            if (amount <= 0 || amount * 100_000_000m > balance.Balance)
            {
                Console.WriteLine($"❌ Invalid amount. Must be > 0 and ≤ {balanceDag:F8} DAG");
                return;
            }

            // 4. Get last transaction reference
            Console.WriteLine("\n📋 Fetching last transaction reference...");
            var lastRef = await GetLastTransactionReference(fromAddress);
            if (lastRef == null)
            {
                Console.WriteLine($"❌ Failed to get last transaction reference from API");
                return;
            }

            if (string.IsNullOrEmpty(lastRef.PrevHash))
            {
                Console.WriteLine($"   This is the first transaction from this address");
                Console.WriteLine($"   Using empty last reference (prevHash=\"\", ordinal=0)\n");
            }
            else
            {
                Console.WriteLine($"   Previous hash: {lastRef.PrevHash}");
                Console.WriteLine($"   Ordinal: {lastRef.Ordinal}\n");
            }

            var parentRef = new TransactionReference
            {
                Hash = lastRef.PrevHash,
                Ordinal = lastRef.Ordinal
            };

            // 5. Prepare transaction
            Console.WriteLine("🔨 Preparing transaction...");
            var transaction = DagAddress.PrepareTransaction(
                source: fromAddress,
                destination: toAddress,
                amount: amount,
                parent: parentRef,
                fee: 0m
            );

            Console.WriteLine($"   Source: {fromAddress}");
            Console.WriteLine($"   Destination: {toAddress}");
            Console.WriteLine($"   Amount: {amount} DAG ({transaction.Value.Amount} datoshi)");
            Console.WriteLine($"   Salt: {transaction.Value.Salt}\n");

            // 6. Sign transaction
            Console.WriteLine("✍️  Signing transaction...");
            var signedTx = wallet.SignTransaction(transaction);

            Console.WriteLine($"   Public Key ID: {signedTx.Proofs[0].Id[..16]}...");
            Console.WriteLine($"   Signature: {signedTx.Proofs[0].Signature[..32]}...\n");

            // 7. Serialize transaction
            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            };

            var txJson = JsonSerializer.Serialize(signedTx, options);

            Console.WriteLine("📤 Transaction JSON:");
            Console.WriteLine(JsonSerializer.Serialize(signedTx, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                WriteIndented = true
            }));
            Console.WriteLine();

            // 8. Submit transaction
            Console.Write("Submit transaction to network? (y/n): ");
            var confirm = Console.ReadLine()?.ToLower();

            if (confirm == "y" || confirm == "yes")
            {
                Console.WriteLine("\n📡 Submitting transaction to network...");
                var txHash = await PostTransaction(signedTx);

                if (!string.IsNullOrEmpty(txHash))
                {
                    Console.WriteLine($"✅ Transaction submitted successfully!");
                    Console.WriteLine($"   Transaction hash: {txHash}\n");
                    Console.WriteLine($"   Track your transaction:");
                    Console.WriteLine($"   {IntegrationNetBE}/transactions/{txHash}\n");
                }
                else
                {
                    Console.WriteLine("❌ Transaction submission failed.");
                }
            }
            else
            {
                Console.WriteLine("\n❌ Transaction cancelled.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n❌ Error: {ex.Message}");
            Console.WriteLine($"   {ex.GetType().Name}");
        }
    }

    private static async Task<AddressBalanceData?> GetAddressBalance(string address)
    {
        try
        {
            var url = $"{IntegrationNetBE}/addresses/{address}/balance";
            var response = await httpClient.GetStringAsync(url);
            var result = JsonSerializer.Deserialize<AddressBalanceResponse>(response);
            return result?.Data;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"   Error fetching balance: {ex.Message}");
            return null;
        }
    }

    private static async Task<LastTransactionResponse?> GetLastTransactionReference(string address)
    {
        try
        {
            // Get the most recent SENT transaction from block explorer
            var url = $"{IntegrationNetBE}/addresses/{address}/transactions/sent?limit=1";
            var response = await httpClient.GetStringAsync(url);
            var result = JsonSerializer.Deserialize<TransactionHistoryResponse>(response);

            if (result?.Data == null || result.Data.Length == 0)
            {
                // No previous sent transactions - this is the first one from this address
                // Use empty hash (64 zeros) with ordinal 0, matching Hash.empty from tessellation
                return new LastTransactionResponse
                {
                    Address = address,
                    PrevHash = "0000000000000000000000000000000000000000000000000000000000000000",
                    Ordinal = 0,
                    Success = true,
                    Message = "First transaction from this address"
                };
            }

            var lastTx = result.Data[0];

            // For subsequent transactions, use the hash and ordinal of the last sent transaction
            return new LastTransactionResponse
            {
                Address = address,
                PrevHash = lastTx.Hash ?? "",
                Ordinal = lastTx.Ordinal,
                Success = true,
                Message = "Last transaction reference found"
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"   Error fetching last tx ref: {ex.Message}");
            return null;
        }
    }

    private static async Task<string?> PostTransaction(SignedTransaction transaction)
    {
        try
        {
            // Transaction is already in the correct format for L1 API
            var url = $"{IntegrationNetL1}/transactions";
            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            };

            var json = JsonSerializer.Serialize(transaction, options);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync(url, content);
            var responseText = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                // Parse the response which should be {"hash": "..."}
                var result = JsonSerializer.Deserialize<JsonElement>(responseText);
                if (result.TryGetProperty("hash", out var hashProp))
                {
                    return hashProp.GetString();
                }
                return responseText.Trim('"');
            }
            else
            {
                Console.WriteLine($"   HTTP {(int)response.StatusCode}: {responseText}");
                return null;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"   Error posting transaction: {ex.Message}");
            return null;
        }
    }
}
