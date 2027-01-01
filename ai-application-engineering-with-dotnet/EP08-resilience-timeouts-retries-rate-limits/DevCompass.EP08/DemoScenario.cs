namespace DevCompass.EP08;

public enum DemoScenario
{
    Success, Recover503, Unavailable, Rate429, Rate429Budget,
    Rate429Missing, Rate429Malformed, Rate429Elapsed, Timeout,
    Cancel, CancelBackoff, Bad400, Bad401, Bad403, InvalidJson,
    EmptyText, Transport, Bad500, Bad408
}

public static class DemoScenarios
{
    public static DemoScenario? Parse(string mode) => mode switch
    {
        "success" => DemoScenario.Success,
        "recover503" => DemoScenario.Recover503,
        "unavailable" => DemoScenario.Unavailable,
        "rate429" => DemoScenario.Rate429,
        "rate429-budget" => DemoScenario.Rate429Budget,
        "rate429-missing" => DemoScenario.Rate429Missing,
        "rate429-malformed" => DemoScenario.Rate429Malformed,
        "rate429-elapsed" => DemoScenario.Rate429Elapsed,
        "timeout" => DemoScenario.Timeout,
        "cancel" => DemoScenario.Cancel,
        "cancel-backoff" => DemoScenario.CancelBackoff,
        "bad400" => DemoScenario.Bad400,
        "bad401" => DemoScenario.Bad401,
        "bad403" => DemoScenario.Bad403,
        "invalid-json" => DemoScenario.InvalidJson,
        "empty-text" => DemoScenario.EmptyText,
        "transport" => DemoScenario.Transport,
        "bad500" => DemoScenario.Bad500,
        "bad408" => DemoScenario.Bad408,
        _ => null
    };
}
