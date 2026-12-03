using ModelContextProtocol;

public static class ProductPromptValidation
{
    // Der Reflection-Binder in SDK 2.2.0 würde bei fehlenden Pflichtargumenten
    // eine ArgumentException auslösen. Der Filter meldet Invalid Params auf dem Draht.
    public static void Configure(IMcpRequestFilterBuilder filters) =>
        filters.AddGetPromptFilter(next => (context, cancel) =>
        {
            var request = context.Params;
            if (request.Name == "compare_products")
            {
                foreach (var key in new[] { "first", "second" })
                    if (request.Arguments?.ContainsKey(key) != true)
                        throw new McpProtocolException($"Pflichtargument {key} fehlt.", McpErrorCode.InvalidParams);
            }
            return next(context, cancel);
        });
}
