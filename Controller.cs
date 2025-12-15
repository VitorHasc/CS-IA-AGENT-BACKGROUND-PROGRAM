using System;
using System.Collections.Generic;
using System.Text;
using System.Net.Http;
using System.Threading.Tasks;
using DotNetEnv;

namespace IAmodal
{
    internal class Controller
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiUrl;
        private readonly string _apiKey;
        public Controller()
        {
            Env.Load();
            _httpClient = new HttpClient();

            _apiUrl = Environment.GetEnvironmentVariable("API_URL");
            _apiKey = Environment.GetEnvironmentVariable("API_KEY");
        }
        public async Task<string> GetDadosApiAsync()
        {
            try
            {
                string url = $"{_apiUrl}?key={_apiKey}";
                HttpResponseMessage response = await _httpClient.GetAsync(url);

                response.EnsureSuccessStatusCode();

                return await response.Content.ReadAsStringAsync();
            }
            catch (Exception e)
            {
                return $"Erro ao chamar API: {e.Message}";
            }
        }
    }

}
