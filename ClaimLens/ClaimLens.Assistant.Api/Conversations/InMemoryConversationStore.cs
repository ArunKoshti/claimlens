using Microsoft.Agents.AI;
using Microsoft.Extensions.Caching.Memory;

namespace ClaimLens.Assistant.Api.Conversations
{
    public class InMemoryConversationStore(IMemoryCache cache) : IConversationStore
    {
        public Task<AgentSession?> GetAsync(Guid id, CancellationToken ct)
        {
            AgentSession? session = null;
            try
            {
                cache.TryGetValue(GetKey(id), out session);
                return Task.FromResult<AgentSession?>(session);
            }
            catch (Exception)
            {
                return Task.FromResult<AgentSession?>(session);
            }
        }

        public Task SaveAsync(Guid id, AgentSession session, CancellationToken ct)
        {
            try
            {
                cache.Set<AgentSession>(GetKey(id), session, new MemoryCacheEntryOptions()
                {
                    SlidingExpiration = TimeSpan.FromMinutes(30)
                });
            }
            catch (Exception)
            {
                //DO NOTHING
            }

            return Task.CompletedTask;
        }

        private string GetKey(Guid id)
        {
            return $"conversation:{id}";
        }


    }
}
