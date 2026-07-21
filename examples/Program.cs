using System;
using System.Threading.Tasks;
using VerifyAnyEmail;

// Minimal end-to-end example. Set VAE_API_KEY in your environment first:
//   PowerShell:  $env:VAE_API_KEY = "vae_..."
//   bash:        export VAE_API_KEY=vae_...
//
// This file is excluded from the library build (see VerifyAnyEmail.csproj). To run it,
// copy it into its own console project that references the VerifyAnyEmail package/project.

internal static class Program
{
    private static async Task Main()
    {
        var apiKey = Environment.GetEnvironmentVariable("VAE_API_KEY");
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            Console.Error.WriteLine("Set VAE_API_KEY to run this example.");
            return;
        }

        using var client = new VerifyAnyEmailClient(apiKey);

        // 1) Verify a single address. Test addresses cost 0 credits.
        var result = await client.VerifyAsync("deliverable@test.verifyany.email");
        Console.WriteLine($"{result.Email} -> {result.Status} (score {result.Score}, safeToSend={result.SafeToSend})");
        Console.WriteLine($"  disposable={result.Checks.Disposable} roleBased={result.Checks.RoleBased} catchAll={result.Checks.CatchAll}");
        if (result.Suggestion != null)
            Console.WriteLine($"  did you mean: {result.Suggestion}");

        // 2) Submit a batch and poll for completion.
        var batch = await client.VerifyBatchAsync(
            new[] { "deliverable@test.verifyany.email", "undeliverable@test.verifyany.email" },
            new BatchOptions { Name = "example-run" });
        Console.WriteLine($"Batch {batch.Id} queued: {batch.Status} ({batch.Total} emails)");

        while (true)
        {
            var status = await client.GetBatchAsync(batch.Id);
            Console.WriteLine($"  status={status.Status} processed={status.Processed}/{status.Total}");
            if (status.Status == "completed" || status.Status == "failed")
                break;
            await Task.Delay(TimeSpan.FromSeconds(2));
        }

        var page = await client.GetBatchResultsAsync(batch.Id, page: 1, pageSize: 100);
        Console.WriteLine($"Results: {page.Total} total");
        foreach (var row in page.Results)
            Console.WriteLine($"  {row.Email}: {row.Status} ({row.Score})");

        // 3) Verify an incoming webhook signature (server-side).
        var rawBody = "{\"event\":\"batch.completed\"}";
        var header = "sha256=<hmac from X-VAE-Signature header>";
        var secret = Environment.GetEnvironmentVariable("VAE_WEBHOOK_SECRET") ?? "whsec_example";
        var valid = VerifyAnyEmailClient.VerifyWebhookSignature(rawBody, header, secret);
        Console.WriteLine($"Webhook signature valid: {valid}");
    }
}
