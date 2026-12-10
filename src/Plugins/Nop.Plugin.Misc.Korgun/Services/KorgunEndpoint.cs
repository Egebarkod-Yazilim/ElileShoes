namespace Nop.Plugin.Misc.Korgun.Services;

public sealed record KorgunEndpoint(string Operation, string Group, string Method, string Path, string[] Parameters,
    string[] RequiredParameters, bool HasBody, string BodySchema, string BodyTemplateJson);
