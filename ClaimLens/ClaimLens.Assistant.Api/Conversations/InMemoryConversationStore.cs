using Microsoft.Agents.AI;
using Microsoft.Extensions.Caching.Memory;

namespace ClaimLens.Assistant.Api.Conversations
{
    public class InMemoryConversationStore(IMemoryCache cache) : IConversationStore
    {
        public Task<AgentSession?> GetAsync(Guid id, CancellationToken ct)
        {
            cache.TryGetValue(GetKey(id), out AgentSession? session);
            return Task.FromResult<AgentSession?>(session);
        }

        public Task SaveAsync(Guid id, AgentSession session, CancellationToken ct)
        {
            cache.Set<AgentSession>(GetKey(id), session, new MemoryCacheEntryOptions()
            {
                SlidingExpiration = TimeSpan.FromMinutes(30)
            });
            return Task.CompletedTask;
        }

        private string GetKey(Guid id)
        {
            return $"conversation:{id}";
        }
    }
}
