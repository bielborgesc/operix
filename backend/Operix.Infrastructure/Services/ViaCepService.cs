using System.Text.Json;
using Operix.Application.DTOs.Clients;
using Operix.Application.Interfaces;

namespace Operix.Infrastructure.Services;

public class ViaCepService(HttpClient http) : IViaCepService
{
    public async Task<AddressLookupResponse?> LookupAsync(string zipCode, CancellationToken ct = default)
    {
        var digits = new string(zipCode.Where(char.IsDigit).ToArray());
        if (digits.Length != 8) return null;

        var response = await http.GetAsync($"https://viacep.com.br/ws/{digits}/json/", ct);
        if (!response.IsSuccessStatusCode) return null;

        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        if (root.TryGetProperty("erro", out _)) return null;

        return new AddressLookupResponse(
            root.GetProperty("cep").GetString()!,
            root.GetProperty("logradouro").GetString()!,
            root.GetProperty("bairro").GetString()!,
            root.GetProperty("localidade").GetString()!,
            root.GetProperty("uf").GetString()!
        );
    }
}
