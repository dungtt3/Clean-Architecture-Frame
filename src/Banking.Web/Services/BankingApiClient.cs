using System.Net;
using System.Text.Json;
using Banking.Web.Models;

namespace Banking.Web.Services;

public class ApiException : Exception
{
    public HttpStatusCode StatusCode { get; }

    public ApiException(HttpStatusCode statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }
}

public class BankingApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;

    public BankingApiClient(HttpClient http)
    {
        _http = http;
    }

    // Auth
    public Task<AuthResult> LoginAsync(string email, string password, CancellationToken ct = default) =>
        PostAsync<AuthResult>("api/auth/login", new { email, password }, ct);

    public Task<AuthResult> RegisterAsync(string email, string password, string fullName, CancellationToken ct = default) =>
        PostAsync<AuthResult>("api/auth/register", new { email, password, fullName }, ct);

    // Accounts
    public Task<List<AccountDto>> GetAccountsAsync(CancellationToken ct = default) =>
        GetAsync<List<AccountDto>>("api/accounts", ct);

    public Task<AccountDto> GetAccountAsync(Guid id, CancellationToken ct = default) =>
        GetAsync<AccountDto>($"api/accounts/{id}", ct);

    public Task<AccountDto> OpenAccountAsync(string currency, CancellationToken ct = default) =>
        PostAsync<AccountDto>("api/accounts", new { currency }, ct);

    public Task<AccountDto> DepositAsync(Guid id, decimal amount, string? description, CancellationToken ct = default) =>
        PostAsync<AccountDto>($"api/accounts/{id}/deposit", new { amount, description }, ct);

    public Task<AccountDto> WithdrawAsync(Guid id, decimal amount, string? description, CancellationToken ct = default) =>
        PostAsync<AccountDto>($"api/accounts/{id}/withdraw", new { amount, description }, ct);

    public Task<TransferResult> TransferAsync(
        Guid fromAccountId, string toAccountNumber, decimal amount, string? description, CancellationToken ct = default) =>
        PostAsync<TransferResult>($"api/accounts/{fromAccountId}/transfer", new { toAccountNumber, amount, description }, ct);

    public Task<List<TransactionDto>> GetTransactionsAsync(Guid accountId, int page = 1, int pageSize = 20, CancellationToken ct = default) =>
        GetAsync<List<TransactionDto>>($"api/accounts/{accountId}/transactions?page={page}&pageSize={pageSize}", ct);

    // Customer profile (MongoDB)
    public async Task<CustomerProfileDto?> GetProfileAsync(CancellationToken ct = default)
    {
        try
        {
            return await GetAsync<CustomerProfileDto>("api/customers/me/profile", ct);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public Task<CustomerProfileDto> SaveProfileAsync(ProfileViewModel profile, CancellationToken ct = default) =>
        PutAsync<CustomerProfileDto>("api/customers/me/profile", new
        {
            fullName = profile.FullName,
            phoneNumber = profile.PhoneNumber,
            street = profile.Street,
            city = profile.City,
            country = profile.Country
        }, ct);

    // Reports (ClickHouse)
    public Task<TransactionStatsDto> GetTransactionStatsAsync(int days = 30, CancellationToken ct = default) =>
        GetAsync<TransactionStatsDto>($"api/reports/transaction-stats?days={days}", ct);

    private async Task<T> GetAsync<T>(string uri, CancellationToken ct)
    {
        var response = await _http.GetAsync(uri, ct);
        return await ReadAsync<T>(response, ct);
    }

    private async Task<T> PostAsync<T>(string uri, object body, CancellationToken ct)
    {
        var response = await _http.PostAsJsonAsync(uri, body, JsonOptions, ct);
        return await ReadAsync<T>(response, ct);
    }

    private async Task<T> PutAsync<T>(string uri, object body, CancellationToken ct)
    {
        var response = await _http.PutAsJsonAsync(uri, body, JsonOptions, ct);
        return await ReadAsync<T>(response, ct);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
            return result ?? throw new ApiException(response.StatusCode, "Empty response from API.");
        }

        var message = await ExtractProblemDetailAsync(response, ct);
        throw new ApiException(response.StatusCode, message);
    }

    private static async Task<string> ExtractProblemDetailAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            var json = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                var messages = errors.EnumerateObject()
                    .SelectMany(p => p.Value.EnumerateArray().Select(v => v.GetString()))
                    .Where(m => !string.IsNullOrEmpty(m));
                return string.Join(" ", messages!);
            }

            if (root.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
            {
                return detail.GetString()!;
            }

            if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
            {
                return title.GetString()!;
            }
        }
        catch (JsonException)
        {
            // fall through to the generic message
        }

        return $"API request failed with status {(int)response.StatusCode}.";
    }
}
