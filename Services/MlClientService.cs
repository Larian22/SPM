using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace SPM.Services
{
    public class MlPredictionResponse
    {
        [JsonPropertyName("model")]
        public string Model { get; set; } = string.Empty;

        [JsonPropertyName("chunks_analyzed")]
        public int ChunksAnalyzed { get; set; }

        [JsonPropertyName("scores")]
        public Dictionary<string, double> Scores { get; set; } = new();
    }

    public class MlClientService
    {
        private readonly HttpClient _httpClient;

        public MlClientService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<MlPredictionResponse> PredictAsync(string text)
        {
            var payload = new { text };
            var response = await _httpClient.PostAsJsonAsync("predict", payload);

            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<MlPredictionResponse>();
            return result ?? throw new InvalidOperationException("Răspuns invalid de la serviciul ML.");
        }
    }
}