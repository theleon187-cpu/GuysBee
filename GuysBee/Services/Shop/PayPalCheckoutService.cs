using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace GuysBee.Services.Shop;

public record PayPalOrderCreated(string Id);
public record PayPalCaptureResult(bool Success, string? CaptureId, decimal? Amount, string? Currency, string? Error);

public class PayPalCheckoutService
{
    private readonly IHttpClientFactory _factory;
    private readonly IntegrationSettings _settings;

    public PayPalCheckoutService(IHttpClientFactory factory, IntegrationSettings settings)
    {
        _factory = factory;
        _settings = settings;
    }

    public async Task<PayPalOrderCreated?> CreateAsync(string orderNumber, decimal amount, CancellationToken ct)
    {
        var settings = await _settings.GetPayPalAsync();
        if (!settings.Enabled || !settings.IsConfigured) return null;
        var token = await TokenAsync(settings, ct);
        if (token is null) return null;

        using var request = new HttpRequestMessage(HttpMethod.Post, settings.ApiBaseUrl + "/v2/checkout/orders");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent(settingsOrder(orderNumber, amount, settings));
        using var response = await _factory.CreateClient("integrations").SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) return null;
        using var json = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(ct));
        return json.RootElement.TryGetProperty("id", out var id) ? new PayPalOrderCreated(id.GetString()!) : null;
    }

    public async Task<PayPalCaptureResult> CaptureAsync(string paypalOrderId, CancellationToken ct)
    {
        var settings = await _settings.GetPayPalAsync();
        if (!settings.Enabled || !settings.IsConfigured) return new(false, null, null, null, "Le paiement PayPal n’est pas configuré.");
        var token = await TokenAsync(settings, ct);
        if (token is null) return new(false, null, null, null, "Connexion à PayPal impossible.");

        using var request = new HttpRequestMessage(HttpMethod.Post, settings.ApiBaseUrl + $"/v2/checkout/orders/{Uri.EscapeDataString(paypalOrderId)}/capture");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent(new { });
        using var response = await _factory.CreateClient("integrations").SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode) return new(false, null, null, null, "Le paiement n’a pas été confirmé par PayPal.");

        using var json = JsonDocument.Parse(body);
        var root = json.RootElement;
        var status = root.GetProperty("status").GetString();
        var capture = root.GetProperty("purchase_units")[0].GetProperty("payments").GetProperty("captures")[0];
        var amount = capture.GetProperty("amount");
        var amountValue = decimal.Parse(amount.GetProperty("value").GetString()!, CultureInfo.InvariantCulture);
        var currency = amount.GetProperty("currency_code").GetString();
        return new(status == "COMPLETED", capture.GetProperty("id").GetString(), amountValue, currency, status == "COMPLETED" ? null : "Paiement non terminé.");
    }

    private static object settingsOrder(string orderNumber, decimal amount, PayPalSettings settings) => new
    {
        intent = "CAPTURE",
        purchase_units = new[]
        {
            new { reference_id = orderNumber, custom_id = orderNumber, description = settings.PaymentDescription, amount = new { currency_code = settings.Currency, value = amount.ToString("0.00", CultureInfo.InvariantCulture) } }
        },
        application_context = new { brand_name = settings.BrandName, user_action = "PAY_NOW", shipping_preference = "NO_SHIPPING" }
    };

    private async Task<string?> TokenAsync(PayPalSettings settings, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, settings.ApiBaseUrl + "/v1/oauth2/token");
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(settings.ClientId + ":" + settings.Secret));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials" });
        using var response = await _factory.CreateClient("integrations").SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) return null;
        using var json = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(ct));
        return json.RootElement.TryGetProperty("access_token", out var token) ? token.GetString() : null;
    }

    private static JsonContent JsonContent(object value) => System.Net.Http.Json.JsonContent.Create(value);
}
