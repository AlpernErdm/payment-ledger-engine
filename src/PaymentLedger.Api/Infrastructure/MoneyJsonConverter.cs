using System.Text.Json;
using System.Text.Json.Serialization;
using PaymentLedger.Domain.Common;

namespace PaymentLedger.Api.Infrastructure;

internal sealed class MoneyJsonConverter : JsonConverter<decimal>
{
    private static readonly decimal TwoDecimalScale = new(0, 0, 0, false, MoneyRules.DecimalPlaces);

    public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetDecimal();

    public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options) =>
        writer.WriteNumberValue(decimal.Round(value, MoneyRules.DecimalPlaces, MidpointRounding.ToEven) + TwoDecimalScale);
}
