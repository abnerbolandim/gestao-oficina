using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Oficina.Api.Contracts;

namespace Oficina.Api.Tests;

public static class Json
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task<T> Read<T>(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Options))!;

    public static Task<ProblemDetails> Problem(this HttpResponseMessage response) => response.Read<ProblemDetails>();
}

public static class TestData
{
    private const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    public static string Cpf()
    {
        while (true)
        {
            var digits = Enumerable.Range(0, 9).Select(_ => Random.Shared.Next(10)).ToList();
            if (digits.Distinct().Count() == 1)
                continue;

            digits.Add(CheckDigit(digits));
            digits.Add(CheckDigit(digits));
            return string.Concat(digits);
        }
    }

    public static string Plate() => string.Concat(
        Letter(), Letter(), Letter(),
        Random.Shared.Next(10), Letter(),
        Random.Shared.Next(10), Random.Shared.Next(10));

    public static string Sku() => $"T-{Guid.NewGuid():N}"[..12];

    public static async Task<CustomerResponse> CreateCustomer(this HttpClient client, string name = "Cliente Teste")
    {
        var response = await client.PostAsJsonAsync("/api/customers", new CreateCustomerRequest(name, Cpf(), "19998765432", null));
        response.EnsureSuccessStatusCode();
        return await response.Read<CustomerResponse>();
    }

    public static async Task<VehicleResponse> CreateVehicle(this HttpClient client, Guid customerId)
    {
        var response = await client.PostAsJsonAsync("/api/vehicles", new CreateVehicleRequest(customerId, Plate(), "Fiat", "Uno", 2012));
        response.EnsureSuccessStatusCode();
        return await response.Read<VehicleResponse>();
    }

    public static async Task<PartResponse> CreatePart(this HttpClient client, decimal price, int stock)
    {
        var response = await client.PostAsJsonAsync("/api/parts", new CreatePartRequest("Óleo 5W30 1L", Sku(), price, stock));
        response.EnsureSuccessStatusCode();
        return await response.Read<PartResponse>();
    }

    private static char Letter() => Letters[Random.Shared.Next(Letters.Length)];

    private static int CheckDigit(List<int> digits)
    {
        var length = digits.Count;
        var sum = digits.Select((digit, i) => digit * (length + 1 - i)).Sum();
        var rest = sum * 10 % 11;
        return rest == 10 ? 0 : rest;
    }
}
