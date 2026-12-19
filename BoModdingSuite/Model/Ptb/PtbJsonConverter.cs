using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace BoModdingSuite.Model.Ptb;

public class PtbJsonConverter : JsonConverter<PtbNode>
{

    public override void WriteJson(JsonWriter writer, PtbNode? value, JsonSerializer serializer)
    {
        if (value == null)
        {
            writer.WriteNull();
            return;
        }
        switch (value.Type)
        {
            case PtbNodeType.Null:
                writer.WriteNull();
                break;
            case PtbNodeType.Value:
                writer.WriteValue(value.Value);
                break;
            case PtbNodeType.Object:
                writer.WriteStartObject();
                if (value.Children == null)
                    throw new InvalidOperationException("Root node is Object, but has null children");
                foreach (var childNode in value.Children)
                {
                    if(childNode.Name != null)
                        writer.WritePropertyName(childNode.Name);
                    WriteJson(writer, childNode, serializer);
                }
                writer.WriteEndObject();
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    public override PtbNode? ReadJson(JsonReader reader, Type objectType, PtbNode? existingValue, bool hasExistingValue, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.None)
        {
            reader.Read();
        }
        var result = new PtbNode();
        if (hasExistingValue && existingValue != null)
            result = existingValue;
        if (reader.TokenType == JsonToken.Null)
        {
            result.Value = null;
            result.Type = PtbNodeType.Null;
            result.Length = 0;
            return result;
        }
        if (reader.TokenType == JsonToken.String)
        {
            result.Value = (string?)reader.Value;
            result.Type = PtbNodeType.Value;
            result.Length = ((string?)reader.Value)?.Length ?? 0;
            return result;
        }
        if (reader.TokenType is JsonToken.Integer or JsonToken.Float or JsonToken.Boolean or JsonToken.Date)
        {
            result.Value = reader.Value?.ToString();
            result.Type = PtbNodeType.Value;
            result.Length = result.Value?.Length ?? 0;
            return result;
        }
        if (reader.TokenType == JsonToken.StartObject)
        {
            result.Type = PtbNodeType.Object;
            result.Children ??= [];
            while (reader.Read() && reader.TokenType != JsonToken.EndObject)
            {
                string? propertyName = null;
                if (reader.TokenType == JsonToken.PropertyName)
                {
                    propertyName = (string?)reader.Value;
                    reader.Read();
                }
                try
                {
                    var newChildNode = ReadJson(reader, objectType, null, false, serializer) ?? new PtbNode
                    {
                        Value = null,
                        Type = PtbNodeType.Null,
                        Length = 0
                    };
                    newChildNode.Name = propertyName;

                    result.Children.Add(newChildNode);
                }
                catch (Exception e)
                {
                    Console.WriteLine("Error reading Ptb Node child with property name " + propertyName + ". Error: " + e);
                }
            }

            result.Length = result.Children.Count;
            //reader.Read();
            return result;
        }
        
        throw new NotImplementedException("Unknown root tokenType " + reader.TokenType + ", value: " + reader.Value);
    }
}