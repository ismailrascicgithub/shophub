namespace ShopHub.Observability.Tracing;

public sealed class ObservabilityOptions
{
    public const string SectionName = "Observability";

    public bool TracingEnabled { get; set; } = true;

    public string OtlpEndpoint { get; set; } =
        "http://localhost:4317";

    public double SamplingRatio { get; set; } = 1.0;
}