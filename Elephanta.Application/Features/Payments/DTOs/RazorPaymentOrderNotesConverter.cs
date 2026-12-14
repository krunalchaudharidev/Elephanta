using System.Text.Json;
using System.Text.Json.Serialization;

namespace Elephanta.Application.Features.Payments.DTOs;

public sealed class RazorPaymentOrderNotesConverter : JsonConverter<Dictionary<string, string?>>
{
    public override Dictionary<string, string?> Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.StartArray)
        {
            if (reader.Read() && reader.TokenType == JsonTokenType.EndArray)
            {
                return new Dictionary<string, string?>();
            }

            throw new JsonException("Razorpay notes must be an object or an empty array.");
        }

        if (reader.TokenType == JsonTokenType.StartObject)
        {
            return JsonSerializer.Deserialize<Dictionary<string, string?>>(ref reader, options)
                ?? new Dictionary<string, string?>();
        }

        throw new JsonException("Razorpay notes must be an object or an empty array.");
    }

    public override void Write(
        Utf8JsonWriter writer,
        Dictionary<string, string?> value,
        JsonSerializerOptions options)
    {
        JsonSerializer.Serialize(writer, value, options);
    }
}