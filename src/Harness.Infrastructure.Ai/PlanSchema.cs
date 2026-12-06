using System.Text.Json;

namespace Harness.Infrastructure.Ai;

// The domain still validates paths, repository membership and dependency order.
internal static class PlanSchema
{
    public static readonly JsonElement Value = JsonSerializer.Deserialize<JsonElement>("""
        {
          "type": "object", "additionalProperties": false, "required": ["summary","tasks"],
          "properties": {
            "summary": {"type":"string"},
            "tasks": {"type":"array","items":{
              "type":"object", "additionalProperties":false,
              "required":["title","scope","acceptance","repository","files","exclusions","dependsOn"],
              "properties":{
                "title":{"type":"string"}, "scope":{"type":"string"}, "acceptance":{"type":"string"},
                "repository":{"type":"string"}, "exclusions":{"type":"string"},
                "files":{"type":"array","items":{"type":"string"}},
                "dependsOn":{"type":"array","items":{"type":"integer"}}
              }
            }}
          }
        }
        """);
}
