using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;

namespace FinanceTracker.Services
{
    public static class NetworkService
    {
        // Вместо реального URL и ключа здесь стоят безопасные заглушки
        private static readonly string ServerUrl = "https://YOUR_PROJECT_ID.supabase.co/rest/v1/Transactions";
        private static readonly string AnonKey = "YOUR_ANON_KEY_HERE";
        private static readonly HttpClient client = new HttpClient();

        public static async Task<bool> SendTransactionAsync(string jsonPayload)
        {
            try
            {
                client.DefaultRequestHeaders.Clear();
                client.DefaultRequestHeaders.Add("apikey", AnonKey);
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", AnonKey);

                string bodyJson = $"{{\"encrypted_payload\": {jsonPayload}}}";
                var dbContent = new StringContent(bodyJson, Encoding.UTF8, "application/json");

                HttpResponseMessage response = await client.PostAsync(ServerUrl, dbContent);

                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine("[ОБЛАКО]: Данные успешно улетели в Supabase и надежно сохранены!");
                    return true;
                }

                string errorDetails = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[ОШИБКА СЕРВЕРА]: Код {response.StatusCode}. Ответ: {errorDetails}");
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ОШИБКА СЕТИ]: Не удалось связаться с облаком. {ex.Message}");
                return false;
            }
        }

        public static async Task<string> GetTransactionsAsync()
        {
            try
            {
                client.DefaultRequestHeaders.Clear();
                client.DefaultRequestHeaders.Add("apikey", AnonKey);
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", AnonKey);

                HttpResponseMessage response = await client.GetAsync(ServerUrl);

                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadAsStringAsync();
                }

                string errorDetails = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[ОШИБКА СЕРВЕРА]: код {response.StatusCode}. Ответ: {errorDetails}");
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ОШИБКА СЕТИ]: Не удалось получить данные из облака. {ex.Message}");
                return null;
            }
        }
    }
}