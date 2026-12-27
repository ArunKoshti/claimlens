using Microsoft.Agents.AI;

namespace ClaimLens.Assistant.Api.Conversations
{
    public interface IConversationStore
    {
        Task<AgentSession?> GetAsync(Guid id, CancellationToken ct);
        Task SaveAsync(Guid id, AgentSession session, CancellationToken ct);
    }
}
