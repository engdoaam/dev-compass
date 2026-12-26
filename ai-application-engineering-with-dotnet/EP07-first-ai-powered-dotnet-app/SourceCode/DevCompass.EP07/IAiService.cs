namespace DevCompass.EP07;

public interface IAiService
{
    Task<string> SuggestReplyAsync(AiRequest request, CancellationToken cancellationToken);
}

public sealed record AiRequest(string Instruction, string Message);
public sealed record AiReply(string? Text);
