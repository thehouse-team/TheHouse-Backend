using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace TheHouse.IntegrationTests;

// NV-28 T04 (M-BE-100): registro opcional de qué endpoints ejecutan las
// pruebas. Solo se activa con la variable de entorno ENDPOINT_HITS (ruta de un
// archivo). Escucha el DiagnosticListener de ASP.NET Core, así que no cambia
// la API ni las fábricas de prueba. Al terminar escribe una línea por
// combinación de método, plantilla de ruta y código HTTP. El reporte lo arma
// `scripts/tests/endpoint_coverage.py`.
internal static class EndpointCoverageRecorder
{
    private static readonly ConcurrentDictionary<string, byte> Hits = new(StringComparer.Ordinal);

    public static string? Target { get; } = Environment.GetEnvironmentVariable("ENDPOINT_HITS");

    [ModuleInitializer]
    internal static void Start()
    {
        if (string.IsNullOrWhiteSpace(Target))
        {
            return;
        }

        DiagnosticListener.AllListeners.Subscribe(new Observer<DiagnosticListener>(listener =>
        {
            if (listener.Name == "Microsoft.AspNetCore")
            {
                listener.Subscribe(new Observer<KeyValuePair<string, object?>>(Record));
            }
        }));
        AppDomain.CurrentDomain.ProcessExit += (_, _) => File.WriteAllLines(Target, Hits.Keys.Order(StringComparer.Ordinal));
    }

    private static void Record(KeyValuePair<string, object?> pair)
    {
        if (pair.Key == "Microsoft.AspNetCore.Hosting.HttpRequestIn.Stop"
            && pair.Value is HttpContext context
            && context.GetEndpoint() is RouteEndpoint endpoint)
        {
            Hits.TryAdd($"{context.Request.Method} {endpoint.RoutePattern.RawText} {context.Response.StatusCode}", 0);
        }
    }

    private sealed class Observer<T>(Action<T> next) : IObserver<T>
    {
        public void OnCompleted()
        {
        }

        public void OnError(Exception error)
        {
        }

        public void OnNext(T value) => next(value);
    }
}

public sealed class EndpointCoverageReportTests
{
    // Con ENDPOINT_HITS también deja el OpenAPI junto al registro, para que el
    // script compare contra la lista completa de endpoints.
    [Fact]
    public async Task Openapi_lists_every_endpoint_for_the_coverage_report()
    {
        using var factory = new FoundationFactory();
        using var client = factory.CreateHttpsClient();
        var openApi = await client.GetStringAsync("/openapi/v1.json");
        using var document = System.Text.Json.JsonDocument.Parse(openApi);
        Assert.True(document.RootElement.GetProperty("paths").EnumerateObject().Any());

        if (!string.IsNullOrWhiteSpace(EndpointCoverageRecorder.Target))
        {
            await File.WriteAllTextAsync(EndpointCoverageRecorder.Target + ".openapi.json", openApi);
        }
    }
}
