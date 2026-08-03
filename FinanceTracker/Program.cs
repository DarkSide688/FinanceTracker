using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Supabase;
using Supabase.Gotrue;
using FinanceTracker.Models;
using FinanceTracker.Services;

// Явно указываем C#, какой User использовать по умолчанию (устраняем конфликт)
using User = FinanceTracker.Models.User;

namespace FinanceTracker
{
    class Program
    {
        static User currentUser;
        static Supabase.Client supabase;
        static Supabase.Client adminSupabase;

        // Заглушки вместо приватных ключей
        static string url = "https://YOUR_PROJECT_ID.supabase.co";
        static string key = "YOUR_ANON_KEY_HERE";
        static string serviceRoleKey = "YOUR_SERVICE_ROLE_KEY_HERE";

        static string GetEmailFromUsername(string userName)
        {
            using var sha256 = SHA256.Create();
            byte[] bytes = Encoding.UTF8.GetBytes(userName.Trim().ToLower());
            byte[] hashBytes = sha256.ComputeHash(bytes);
            string hashHex = BitConverter.ToString(hashBytes).Replace("-", "").ToLower().Substring(0, 16);

            return $"user_{hashHex}@example.com";
        }

        static AdminClient GetAdminAuthClient()
        {
            var adminOptions = new ClientOptions
            {
                Url = $"{url}/auth/v1",
                Headers = new Dictionary<string, string>
                {
                    { "apikey", serviceRoleKey },
                    { "Authorization", $"Bearer {serviceRoleKey}" }
                }
            };

            return new AdminClient(serviceRoleKey, adminOptions);
        }

        static async Task Main(string[] args)
        {
            var options = new SupabaseOptions { AutoConnectRealtime = false };
            supabase = new Supabase.Client(url, key, options);
            await supabase.InitializeAsync();

            var adminOptions = new SupabaseOptions
            {
                AutoConnectRealtime = false,
                Headers = new Dictionary<string, string>
                {
                    { "apikey", serviceRoleKey },
                    { "Authorization", $"Bearer {serviceRoleKey}" }
                }
            };

            adminSupabase = new Supabase.Client(url, serviceRoleKey, adminOptions);
            await adminSupabase.InitializeAsync();

            List<Income> myIncomes = new List<Income>();

            while (currentUser == null)
            {
                Console.Clear();
                Console.WriteLine("=== Добро пожаловать! ===");
                Console.WriteLine("1. Войти в систему");
                Console.WriteLine("2. Зарегистрироваться");
                Console.WriteLine("3. Выход");
                Console.Write("Выберите действие: ");

                string startChoice = Console.ReadLine();

                switch (startChoice)
                {
                    case "1":
                        await LoginAsync();
                        break;
                    case "2":
                        await RegisterAsync();
                        break;
                    case "3":
                        Console.WriteLine("Выход! До свидания...");
                        return;
                    default:
                        Console.WriteLine("Неверный ввод! Нажмите любую клавишу...");
                        Console.ReadKey();
                        break;
                }
            }

            while (true)
            {
                ShowMenu();
                string inputUser = Console.ReadLine();

                switch (inputUser.ToLower())
                {
                    case "1":
                        await AddIncomesAsync(myIncomes);
                        break;

                    case "2":
                    case "выход":
                        Console.WriteLine("Выход!");
                        return;

                    case "3":
                        ShowList(myIncomes);
                        break;

                    case "4":
                        ShowTotal(myIncomes);
                        break;

                    case "5":
                        ShowDelete(myIncomes);
                        break;

                    case "6":
                        Console.WriteLine("\n=== ВЫБОР ОБЛАКА ===");
                        Console.WriteLine("1 — Скачать личную комнату");
                        Console.WriteLine("2 — Скачать семейную комнату");
                        Console.Write("Выберите вариант: ");

                        string cloudChoice = Console.ReadLine();
                        string downloadSecret = cloudChoice == "2" ? GetFamilyCodeInput() : currentUser.Password;

                        await DownloadAndShowCloudDataAsync(downloadSecret);
                        break;

                    case "7" when currentUser.Role == "Admin":
                        await OpenAdminPanelAsync();
                        break;

                    default:
                        Console.WriteLine("Что-то пошло не так....Неверный ввод!!!");
                        break;
                }
            }
        }

        static string GetFamilyCodeInput()
        {
            Console.Write("Введите семейный секретный код: ");
            return Console.ReadLine();
        }

        static void ShowMenu()
        {
            Console.Clear();
            Console.WriteLine($"=== МЕНЮ [{currentUser.Role}] ===");
            Console.WriteLine("1 — Добавить расход");
            Console.WriteLine("2 — Выход");
            Console.WriteLine("3 — Весь список");
            Console.WriteLine("4 — Общая сумма");
            Console.WriteLine("5 — Удалить элемент");
            Console.WriteLine("6 — Скачать и показать данные из облака");

            if (currentUser.Role == "Admin")
            {
                Console.WriteLine("7 — Панель администратора");
            }

            Console.Write("\nВыберите действие: ");
        }

        static void ShowList(List<Income> incomes)
        {
            Console.WriteLine("\nСписок всего:");
            foreach (var item in incomes)
            {
                Console.WriteLine($"{item.Name} : {item.Amount}");
            }

            Console.WriteLine("\nНажмите любую клавишу для продолжения...");
            Console.ReadKey();
        }

        static void ShowTotal(List<Income> incomes)
        {
            decimal total = 0;
            foreach (var item in incomes)
            {
                total += item.Amount;
            }
            Console.WriteLine($"\nОбщая сумма: {total}");
            Console.WriteLine("\nНажмите любую клавишу для продолжения...");
            Console.ReadKey();
        }

        static void ShowDelete(List<Income> myIncomes)
        {
            if (myIncomes.Count == 0)
            {
                Console.WriteLine("\n[!] Список трат пуст! Нечего удалять.");
                Console.WriteLine("\nНажмите любую клавишу для продолжения...");
                Console.ReadKey();
                return;
            }

            for (int i = 0; i < myIncomes.Count; i++)
            {
                Console.WriteLine($"{i + 1}. {myIncomes[i].Name} : {myIncomes[i].Amount} руб.");
            }

            Console.Write("Выберите номер для удаления: ");
            string inputIndex = Console.ReadLine();

            if (int.TryParse(inputIndex, out int userIndex) && userIndex >= 1 && userIndex <= myIncomes.Count)
            {
                myIncomes.RemoveAt(userIndex - 1);
                Console.WriteLine("Элемент успешно удалён!");
            }
            else
            {
                Console.WriteLine("Ввод неверный!");
            }

            Console.WriteLine("\nНажмите любую клавишу для продолжения...");
            Console.ReadKey();
        }

        static async Task AddIncomesAsync(List<Income> myIncomes)
        {
            Console.Write("Имя траты: ");
            string inputName = Console.ReadLine();

            Console.Write("Сумма траты: ");
            decimal amount;
            string inputAmount = Console.ReadLine();

            while (!decimal.TryParse(inputAmount, out amount))
            {
                Console.WriteLine("Ошибка! Тут должно быть число. Повторите ввод");
                Console.Write("Сумма траты: ");
                inputAmount = Console.ReadLine();
            }

            Console.Write("Постоянная трата? (Да/Нет): ");
            bool isRegular = Console.ReadLine() == "Да";

            Console.WriteLine("\n=== КУДА СОХРАНЯЕМ? ===");
            Console.WriteLine("1 — Личная комната (шифруем личным паролем)");
            Console.WriteLine("2 — Семейная комната (шифруем семейным секретным кодом)");
            Console.Write("Выберите вариант: ");
            string typeChoice = Console.ReadLine();

            string secretPhrase = typeChoice == "2" ? GetFamilyCodeInput() : currentUser.Password;

            Income myNewIncome = new Income(myIncomes.Count + 1, inputName, amount, isRegular, "Без категорий", currentUser);
            myIncomes.Add(myNewIncome);

            string plainJson = JsonSerializer.Serialize(myNewIncome);

            byte[] key = CryptoService.GetFamilyKey(secretPhrase);
            byte[] encryptedBytes = CryptoService.Encrypt(plainJson, key, out byte[] iv);

            EncryptedTransactionDto dto = new EncryptedTransactionDto
            {
                UserId = currentUser.Id,
                EncryptedData = Convert.ToBase64String(encryptedBytes),
                Iv = Convert.ToBase64String(iv),
                CreatedAt = DateTime.UtcNow
            };

            var options = new JsonSerializerOptions { WriteIndented = true };
            string jsonPayload = JsonSerializer.Serialize(dto, options);

            Console.WriteLine("\nОтправляем данные на сервер...");
            await NetworkService.SendTransactionAsync(jsonPayload);

            Console.WriteLine("\nТрата успешно зашифрована и отправлена в облако!");
            Console.WriteLine("Нажмите любую клавишу для продолжения...");
            Console.ReadKey();
        }

        static async Task RegisterAsync()
        {
            Console.Clear();
            Console.WriteLine("=== РЕГИСТРАЦИЯ ===");
            Console.Write("Введите имя пользователя: ");
            string userName = Console.ReadLine();
            string email = GetEmailFromUsername(userName);

            Console.Write("Введите пароль: ");
            string password = Console.ReadLine();

            Console.Write("Повторите пароль: ");
            string confirmPassword = Console.ReadLine();

            if (password != confirmPassword)
            {
                Console.WriteLine("\n[!] Ошибка! Пароли не совпадают!");
                Console.ReadKey();
                return;
            }

            try
            {
                string role = "User";
                var options = new SignUpOptions
                {
                    Data = new Dictionary<string, object> { { "role", role } }
                };

                var session = await supabase.Auth.SignUp(email, password, options);

                if (session?.User != null)
                {
                    currentUser = new User(session.User.Id, userName, password);
                    Console.WriteLine($"\nУспешно! Добро пожаловать, {userName}!");
                }
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("user_already_exists"))
                {
                    Console.WriteLine($"\n[!] Пользователь «{userName}» уже зарегистрирован!");
                    Console.WriteLine("Перейдите в меню и выберите «1. Войти в систему».");
                }
                else
                {
                    Console.WriteLine($"\n[!] Ошибка регистрации: {ex.Message}");
                }
            }

            Console.WriteLine("\nНажмите любую клавишу для продолжения...");
            Console.ReadKey();
        }

        static async Task LoginAsync()
        {
            Console.Clear();
            Console.WriteLine("=== ВХОД В СИСТЕМУ ===");

            Console.Write("Введите имя: ");
            string userName = Console.ReadLine();
            string email = GetEmailFromUsername(userName);

            Console.Write("Введите пароль: ");
            string password = Console.ReadLine();

            try
            {
                var session = await supabase.Auth.SignIn(email, password);

                if (session?.User != null)
                {
                    string role = "User";
                    if (session.User.UserMetadata != null && session.User.UserMetadata.ContainsKey("role"))
                    {
                        role = session.User.UserMetadata["role"]?.ToString() ?? "User";
                    }

                    currentUser = new User(session.User.Id, userName, password, role: role);
                    Console.WriteLine($"\nУспешный вход! Вы вошли как [{role}]: {userName}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\nОшибка входа: Неверное имя или пароль! ({ex.Message})");
            }

            Console.ReadKey();
        }

        static async Task DownloadAndShowCloudDataAsync(string secretPhrase)
        {
            Console.Clear();
            Console.WriteLine("Скачиваем данные из облака...");

            string cloudData = await NetworkService.GetTransactionsAsync();
            DecryptAndShowCloudData(cloudData, secretPhrase);

            Console.WriteLine("\nНажмите любую клавишу для продолжения...");
            Console.ReadKey();
        }

        static void DecryptAndShowCloudData(string jsonResponse, string secretPhrase)
        {
            if (string.IsNullOrEmpty(jsonResponse) || jsonResponse == "[]")
            {
                Console.WriteLine("\n[ИНФО]: Облако абсолютно пустое!");
                return;
            }

            using JsonDocument doc = JsonDocument.Parse(jsonResponse);
            JsonElement root = doc.RootElement;

            var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            int decryptedCount = 0;

            foreach (JsonElement element in root.EnumerateArray())
            {
                if (!element.TryGetProperty("encrypted_payload", out JsonElement payloadElement))
                {
                    continue;
                }

                string innerJson = payloadElement.ValueKind == JsonValueKind.String
                    ? payloadElement.GetString()
                    : payloadElement.GetRawText();

                if (string.IsNullOrEmpty(innerJson))
                {
                    continue;
                }

                try
                {
                    EncryptedTransactionDto dto = JsonSerializer.Deserialize<EncryptedTransactionDto>(innerJson, jsonOptions);

                    if (dto == null || string.IsNullOrEmpty(dto.EncryptedData) || string.IsNullOrEmpty(dto.Iv))
                    {
                        continue;
                    }

                    byte[] encryptedData = Convert.FromBase64String(dto.EncryptedData);
                    byte[] iv = Convert.FromBase64String(dto.Iv);
                    byte[] key = CryptoService.GetFamilyKey(secretPhrase);

                    string plainJson = CryptoService.Decrypt(encryptedData, key, iv);
                    Income income = JsonSerializer.Deserialize<Income>(plainJson, jsonOptions);

                    if (income != null)
                    {
                        Console.WriteLine($"\n[ТРАТА]: {income.Name} — {income.Amount} руб. (Категория: {income.Category}, Дата: {income.Date})");
                        decryptedCount++;
                    }
                }
                catch
                {
                    // Игнорируем записи с чужими ключами
                }
            }

            if (decryptedCount == 0)
            {
                Console.WriteLine("\n[ИНФО]: Записей для этого ключа не найдено.");
            }
        }

        static async Task OpenAdminPanelAsync()
        {
            if (currentUser == null || currentUser.Role != "Admin")
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("\n[!] Ошибка доступа! У вас нет прав администратора.");
                Console.ResetColor();
                Console.ReadKey();
                return;
            }

            while (true)
            {
                Console.Clear();
                Console.WriteLine("=== ПАНЕЛЬ АДМИНИСТРАТОРА ===");
                Console.WriteLine("1 — Посмотреть всех пользователей");
                Console.WriteLine("2 — Изменить роль пользователя");
                Console.WriteLine("3 — Удалить пользователя");
                Console.WriteLine("4 — Изменить пароль пользователю");
                Console.WriteLine("0 — Назад в главное меню");
                Console.Write("\nВыберите действие: ");

                string choice = Console.ReadLine();

                switch (choice)
                {
                    case "1":
                        await ShowAllUsersAsync();
                        break;

                    case "2":
                        Console.Clear();
                        Console.WriteLine("=== ИЗМЕНЕНИЕ РОЛИ ПОЛЬЗОВАТЕЛЯ ===");
                        Console.Write("Введите ID пользователя (GUID): ");
                        string inputId = Console.ReadLine().Trim();

                        Console.Write("Введите новую роль (Admin или User): ");
                        string rawRole = Console.ReadLine().Trim();

                        string normalizedRole = rawRole.Equals("admin", StringComparison.OrdinalIgnoreCase) ? "Admin" : "User";
                        await ChangeUserRoleAsync(inputId, normalizedRole);
                        break;

                    case "3":
                        Console.Clear();
                        Console.WriteLine("=== УДАЛЕНИЕ ПОЛЬЗОВАТЕЛЯ ===");
                        Console.Write("Введите ID пользователя (GUID) для удаления: ");
                        string idToDelete = Console.ReadLine().Trim();

                        if (string.IsNullOrWhiteSpace(idToDelete))
                        {
                            Console.WriteLine("\n[!] Ошибка: ID не может быть пустым!");
                            Console.ReadKey();
                            break;
                        }

                        Console.Write($"\n[ПРЕДУПРЕЖДЕНИЕ] Вы уверены, что хотите удалить пользователя {idToDelete}? (да/нет): ");
                        string confirmation = Console.ReadLine().Trim().ToLower();

                        if (confirmation == "да" || confirmation == "da" || confirmation == "y" || confirmation == "yes")
                        {
                            await DeleteUserAsync(idToDelete);
                        }
                        else
                        {
                            Console.WriteLine("\n[-] Операция удаления отменена.");
                            Console.ReadKey();
                        }
                        break;

                    case "4":
                        Console.Clear();
                        Console.WriteLine("=== СБРОС ПАРОЛЯ ПОЛЬЗОВАТЕЛЯ ===");
                        Console.Write("Введите ID пользователя (GUID): ");
                        string targetId = Console.ReadLine().Trim();

                        Console.Write("Введите новый пароль: ");
                        string newPass = Console.ReadLine().Trim();

                        if (string.IsNullOrWhiteSpace(targetId) || string.IsNullOrWhiteSpace(newPass))
                        {
                            Console.WriteLine("\n[!] Ошибка: ID и пароль не могут быть пустыми!");
                            Console.ReadKey();
                            break;
                        }

                        await ResetUserPasswordAsync(targetId, newPass);
                        break;

                    case "0":
                        return;

                    default:
                        Console.WriteLine("\nНеверный ввод! Нажмите любую клавишу...");
                        Console.ReadKey();
                        break;
                }
            }
        }

        static async Task ShowAllUsersAsync()
        {
            Console.Clear();
            Console.WriteLine("=== СПИСОК ПОЛЬЗОВАТЕЛЕЙ В СИСТЕМЕ ===\n");

            try
            {
                var adminAuth = GetAdminAuthClient();
                var userResponse = await adminAuth.ListUsers();

                if (userResponse == null || userResponse.Users == null || userResponse.Users.Count == 0)
                {
                    Console.WriteLine("Пользователей нет!");
                }
                else
                {
                    int index = 1;
                    foreach (var user in userResponse.Users)
                    {
                        string role = "User";
                        if (user.UserMetadata != null && user.UserMetadata.ContainsKey("role"))
                        {
                            role = user.UserMetadata["role"]?.ToString() ?? "User";
                        }

                        Console.WriteLine($"{index}. Email: {user.Email} | Роль: [{role}] | ID: {user.Id}");
                        index++;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[!] Ошибка при получении списка: {ex.Message}");
            }

            Console.WriteLine("\nНажмите любую клавишу для возврата в меню админа...");
            Console.ReadKey();
        }

        static async Task ChangeUserRoleAsync(string userId, string newRole)
        {
            Console.Clear();
            Console.WriteLine("=== СМЕНА РОЛИ ПОЛЬЗОВАТЕЛЯ ===");

            try
            {
                var adminAuth = GetAdminAuthClient();
                var attributes = new AdminUserAttributes
                {
                    UserMetadata = new Dictionary<string, object> { { "role", newRole } }
                };

                var updatedUser = await adminAuth.UpdateUserById(userId, attributes);

                if (updatedUser != null)
                {
                    Console.WriteLine($"\n[+] Успех! Роль пользователя {updatedUser.Email} изменена на: [{newRole}]");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[!] Ошибка при изменении роли: {ex.Message}");
            }

            Console.WriteLine("\nНажмите любую клавишу для продолжения...");
            Console.ReadKey();
        }

        static async Task DeleteUserAsync(string userId)
        {
            Console.Clear();
            Console.WriteLine("=== УДАЛЕНИЕ ПОЛЬЗОВАТЕЛЯ ===");

            try
            {
                var adminAuth = GetAdminAuthClient();
                await adminAuth.DeleteUser(userId);

                Console.WriteLine($"\n[+] Успех! Пользователь с ID [{userId}] был удален из базы данных.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[!] Ошибка при удалении пользователя: {ex.Message}");
            }

            Console.WriteLine("\nНажмите любую клавишу для продолжения...");
            Console.ReadKey();
        }

        static async Task ResetUserPasswordAsync(string userId, string newPassword)
        {
            Console.Clear();
            Console.WriteLine("=== СБРОС ПАРОЛЯ ПОЛЬЗОВАТЕЛЯ ===");

            try
            {
                var adminAuth = GetAdminAuthClient();
                var attributes = new AdminUserAttributes { Password = newPassword };

                var updatedUser = await adminAuth.UpdateUserById(userId, attributes);

                if (updatedUser != null)
                {
                    Console.WriteLine($"\n[+] Успех! Новый пароль для {updatedUser.Email} успешно установлен.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[!] Ошибка при сбросе пароля: {ex.Message}");
            }

            Console.WriteLine("\nНажмите любую клавишу для продолжения...");
            Console.ReadKey();
        }
    }
}