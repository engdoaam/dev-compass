namespace DevCompass.EP07;

public sealed class SupportTicketAssistant(IAiService aiService)
{
    public Task<string> SuggestReplyAsync(string ticket, CancellationToken cancellationToken)
    {
        var request = new AiRequest("Suggest a short support reply", ticket);
        return aiService.SuggestReplyAsync(request, cancellationToken);
    }
}
