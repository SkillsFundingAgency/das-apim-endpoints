using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SFA.DAS.MsaBrokerage.InnerApi.Responses;

public class ApplicationStatusJsonConverter : JsonConverter<string>
{
    private static readonly string[] Names = ["Draft", "Submitted", "Withdrawn", "Successful", "UnSuccessful", "Expired"];

    public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.String => reader.GetString(),
            JsonTokenType.Number when reader.TryGetInt32(out var value) && value >= 0 && value < Names.Length => Names[value],
            _ => null
        };
    }

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value);
    }
}
