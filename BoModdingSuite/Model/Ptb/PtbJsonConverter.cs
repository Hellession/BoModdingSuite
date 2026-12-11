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

    public override PtbNode? ReadJson(JsonReader reader, Type objectType, PtbNode? existingValue, bool hasExistingValue,
        JsonSerializer serializer)
    {
        throw new NotImplementedException();
    }
}