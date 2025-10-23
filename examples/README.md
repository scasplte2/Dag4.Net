# Dag4.Net Examples

Example programs demonstrating how to use Dag4.Net for wallet management and transaction submission on Constellation Network.

## Quick Start

### 1. Generate a Wallet

Create a new wallet and save it to `dag-wallet.json`:

```bash
cd examples
dotnet run
```

This will:
- Generate a new random private key
- Create the corresponding DAG address
- Save wallet info to `dag-wallet.json`
- Display the address for funding

**⚠️ Important**: Back up the `dag-wallet.json` file securely! If you lose it, you lose access to your funds.

### 2. Fund Your Wallet

Use the IntegrationNet faucet to fund your new address:

1. Visit: https://faucet-integrationnet.constellationnetwork.io
2. Enter your DAG address (shown after wallet generation)
3. Request test tokens

Wait a few moments for the transaction to be processed.

### 3. Send a Transaction

Send DAG tokens to another address:

```bash
# Interactive mode (prompts for destination and amount)
dotnet run send

# Command-line mode
dotnet run send DAG88888... 1.5
```

This will:
- Load your wallet from `dag-wallet.json`
- Check your balance
- Fetch the last transaction reference
- Prepare and sign the transaction
- Display transaction details
- Ask for confirmation before submitting

## Commands

### Generate Wallet
```bash
dotnet run                 # Generate new wallet
dotnet run load            # Load and display existing wallet
```

### Send Transaction
```bash
dotnet run send                      # Interactive mode
dotnet run send <address> <amount>   # Direct send
```

**Examples:**
```bash
# Generate wallet
dotnet run

# Load wallet
dotnet run load

# Send transaction interactively
dotnet run send

# Send 10.5 DAG to an address
dotnet run send DAG1234... 10.5
```

## Network Endpoints

The examples use IntegrationNet by default:

- **Block Explorer**: https://be-integrationnet.constellationnetwork.io
- **L0 Load Balancer**: https://l0-lb-integrationnet.constellationnetwork.io
- **Faucet**: https://faucet-integrationnet.constellationnetwork.io

## Wallet File Format

The `dag-wallet.json` file contains:

```json
{
  "Address": "DAG...",
  "PublicKey": "...",
  "PrivateKey": "...",
  "Network": "integrationnet",
  "CreatedAt": "2025-01-01T00:00:00Z"
}
```

**Keep this file secure and backed up!**

## Command Reference

```bash
dotnet run                        # Generate new wallet
dotnet run load                   # Load existing wallet
dotnet run send                   # Send transaction (interactive)
dotnet run send <address> <amt>   # Send transaction (direct)
dotnet run help                   # Show help
```

## Troubleshooting

### "Wallet file not found"
Run `dotnet run` to generate a new wallet first.

### "Address has zero balance"
Fund your address using the faucet (see step 2 above).

### "Failed to get last transaction reference"
- Ensure the address is funded (even a small amount)
- Check network connectivity
- Verify you're using the correct network

### Transaction submission failed
- Check that you have sufficient balance
- Verify the destination address is valid
- Ensure the last transaction reference is current

## Learn More

See the main [Dag4.Net README](../README.md) for API documentation and more examples.
