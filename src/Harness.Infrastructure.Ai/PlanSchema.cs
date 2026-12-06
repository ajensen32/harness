using System.Text.Json;

namespace Harness.Infrastructure.Ai;

// The domain still validates paths, repository membership and dependency order.
internal static class PlanSchema
{
    public static readonly JsonElement Value = JsonSerializer.Deserialize<JsonElement>("""
        {
          "type": "object", "additionalProperties": false, "required": ["summary","requirements","tasks"],
          "properties": {
            "summary": {"type":"string"},
            "requirements": {"type":"array","items":{
              "type":"object","additionalProperties":false,"required":["id","text"],
              "properties":{"id":{"type":"string"},"text":{"type":"string"}}
            }},
            "tasks": {"type":"array","items":{
              "type":"object", "additionalProperties":false,
              "required":["title","scope","acceptance","repository","files","exclusions","dependsOn","changes","approach","risks","rollback","contracts","validation","fileActions","requirementIds","prerequisites"],
              "properties":{
                "title":{"type":"string"}, "scope":{"type":"string"}, "acceptance":{"type":"string"},
                "repository":{"type":"string"}, "exclusions":{"type":"string"},
                "contracts":{"type":"string"}, "validation":{"type":"array","items":{"type":"string"}},
                "fileActions":{"type":"array","items":{"type":"string","enum":["create","edit","delete"]}},
                "approach":{"type":"string"}, "risks":{"type":"string"}, "rollback":{"type":"string"},
                "changes":{"type":"array","items":{"type":"string"}},
                "files":{"type":"array","items":{"type":"string"}},
                "requirementIds":{"type":"array","items":{"type":"string"}},
                "prerequisites":{"type":"array","items":{"type":"string"}},
                "dependsOn":{"type":"array","items":{"type":"integer"}}
              }
            }}
          }
        }
        """);
}
