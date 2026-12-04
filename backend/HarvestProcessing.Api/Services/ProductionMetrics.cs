namespace HarvestProcessing.Api.Services;

/// <summary>
/// Centralized business-rule calculations for cleaning efficiency, rejection rate, and harvest status.
/// </summary>
public static class ProductionMetrics
{
    public static decimal CalculatePercentage(decimal partKg, decimal processedKg)
    {
        if (processedKg <= 0m)
        {
            return 0m;
        }

        return Math.Round((partKg / processedKg) * 100m, 2, MidpointRounding.AwayFromZero);
    }

    public static string GetHarvestStatus(decimal totalKg, decimal processedKg)
    {
        if (processedKg <= 0m)
        {
            return "Pending";
        }

        return processedKg >= totalKg ? "Completed" : "PartiallyProcessed";
    }
}
