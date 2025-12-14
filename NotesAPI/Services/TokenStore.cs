using System.Collections.Concurrent;

namespace NotesApi.Services
{
    // Bardzo prosty magazyn tokenów w pamięci: token -> userId
    public static class TokenStore
    {
        private static readonly ConcurrentDictionary<string, int> _tokens = new();

        public static string IssueToken(int userId)
        {
            // losowy token, np. "f3c7d3a4b5..."
            var token = Guid.NewGuid().ToString("N");
            _tokens[token] = userId;
            return token;
        }

        public static int? GetUserIdFromHeader(string? authHeader)
        {
            if (string.IsNullOrWhiteSpace(authHeader))
                return null;

            var token = authHeader.Trim();

            // "Bearer xxx"
            if (token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                token = token.Substring("Bearer ".Length).Trim();
            else
                token = token.Trim();

            // obcięcie cudzysłowów, gdyby były
            if (token.StartsWith("\"") && token.EndsWith("\"") && token.Length > 1)
                token = token.Substring(1, token.Length - 2);

            return _tokens.TryGetValue(token, out var userId) ? userId : (int?)null;
        }
    }
}