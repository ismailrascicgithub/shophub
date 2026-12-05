using System.Diagnostics;
using Serilog.Core;
using Serilog.Events;

namespace ShopHub.Observability.Logging;

public sealed class ActivityEnricher : ILogEventEnricher
{
    public void Enrich(
        LogEvent logEvent,
        ILogEventPropertyFactory propertyFactory)
    {
        var activity = Activity.Current;

        if (activity is null ||
            activity.IdFormat != ActivityIdFormat.W3C)
        {
            return;
        }

        logEvent.AddPropertyIfAbsent(
            propertyFactory.CreateProperty(
                "TraceId",
                activity.TraceId.ToHexString()));

        logEvent.AddPropertyIfAbsent(
            propertyFactory.CreateProperty(
                "SpanId",
                activity.SpanId.ToHexString()));
    }
}