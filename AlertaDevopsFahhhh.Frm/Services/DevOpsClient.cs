using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace AlertaDevopsFahhhh.Frm.Services;

public class WorkItemInfo
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Type { get; set; } = "";
    public string AssignedTo { get; set; } = "";
    public string BoardColumn { get; set; } = "";
    public string Url { get; set; } = "";
    public override string ToString() => $"#{Id} [{Type}] {Title}";
}

public class BoardDetails
{
    public List<string> Columns { get; set; } = new();
    public List<string> WorkItemTypes { get; set; } = new();
}

public class TeamArea
{
    public string Path { get; set; } = "";
    public bool IncludeChildren { get; set; }
}

public class DevOpsClient : IDisposable
{
    private readonly HttpClient _http;
    private readonly IAuthProvider _auth;

    public DevOpsClient(IAuthProvider auth)
    {
        _auth = auth;
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
    }

    public async Task<List<string>> GetOrganizationsAsync()
    {
        var prof = await GetJsonAsync("https://app.vssps.visualstudio.com/_apis/profile/profiles/me?api-version=7.1");
        var id = prof.RootElement.GetProperty("id").GetString()
                 ?? throw new InvalidOperationException("profile.id vazio");
        var accs = await GetJsonAsync($"https://app.vssps.visualstudio.com/_apis/accounts?memberId={id}&api-version=7.1");
        var list = new List<string>();
        foreach (var a in accs.RootElement.GetProperty("value").EnumerateArray())
            list.Add(a.GetProperty("accountName").GetString() ?? "");
        list.Sort(StringComparer.OrdinalIgnoreCase);
        return list;
    }

    public async Task<List<string>> GetProjectsAsync(string organization)
    {
        var url = $"https://dev.azure.com/{Norm(organization)}/_apis/projects?api-version=7.1&$top=500";
        using var doc = await GetJsonAsync(url);
        var list = new List<string>();
        foreach (var p in doc.RootElement.GetProperty("value").EnumerateArray())
            list.Add(p.GetProperty("name").GetString() ?? "");
        list.Sort(StringComparer.OrdinalIgnoreCase);
        return list;
    }

    public async Task<List<string>> GetTeamsAsync(string organization, string project)
    {
        var url = $"https://dev.azure.com/{Norm(organization)}/_apis/projects/{Uri.EscapeDataString(project)}/teams?api-version=7.1&$top=500";
        using var doc = await GetJsonAsync(url);
        var list = new List<string>();
        foreach (var t in doc.RootElement.GetProperty("value").EnumerateArray())
            list.Add(t.GetProperty("name").GetString() ?? "");
        list.Sort(StringComparer.OrdinalIgnoreCase);
        return list;
    }

    public async Task<List<string>> GetBoardsAsync(string organization, string project, string team)
    {
        var url = $"https://dev.azure.com/{Norm(organization)}/{Uri.EscapeDataString(project)}/{Uri.EscapeDataString(team)}/_apis/work/boards?api-version=7.1";
        using var doc = await GetJsonAsync(url);
        var list = new List<string>();
        foreach (var b in doc.RootElement.GetProperty("value").EnumerateArray())
            list.Add(b.GetProperty("name").GetString() ?? "");
        return list;
    }

    public async Task<List<string>> GetTeamMembersAsync(string organization, string project, string team)
    {
        var url = $"https://dev.azure.com/{Norm(organization)}/_apis/projects/{Uri.EscapeDataString(project)}/teams/{Uri.EscapeDataString(team)}/members?api-version=7.1&$top=500";
        using var doc = await GetJsonAsync(url);
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var m in doc.RootElement.GetProperty("value").EnumerateArray())
        {
            if (m.TryGetProperty("identity", out var id) &&
                id.TryGetProperty("displayName", out var dn) &&
                dn.ValueKind == JsonValueKind.String)
            {
                var name = dn.GetString();
                if (!string.IsNullOrWhiteSpace(name)) set.Add(name);
            }
        }
        var list = set.ToList();
        list.Sort(StringComparer.OrdinalIgnoreCase);
        return list;
    }

    public async Task<List<TeamArea>> GetTeamAreasAsync(string organization, string project, string team)
    {
        var url = $"https://dev.azure.com/{Norm(organization)}/{Uri.EscapeDataString(project)}/{Uri.EscapeDataString(team)}/_apis/work/teamsettings/teamfieldvalues?api-version=7.1";
        using var doc = await GetJsonAsync(url);
        var list = new List<TeamArea>();
        if (!doc.RootElement.TryGetProperty("values", out var values) || values.ValueKind != JsonValueKind.Array)
            return list;
        foreach (var v in values.EnumerateArray())
        {
            if (!v.TryGetProperty("value", out var pv)) continue;
            list.Add(new TeamArea
            {
                Path = pv.GetString() ?? "",
                IncludeChildren = v.TryGetProperty("includeChildren", out var inc) && inc.ValueKind == JsonValueKind.True
            });
        }
        return list;
    }

    public async Task<BoardDetails> GetBoardDetailsAsync(string organization, string project, string team, string boardName)
    {
        var url = $"https://dev.azure.com/{Norm(organization)}/{Uri.EscapeDataString(project)}/{Uri.EscapeDataString(team)}/_apis/work/boards/{Uri.EscapeDataString(boardName)}?api-version=7.1";
        using var doc = await GetJsonAsync(url);

        var result = new BoardDetails();

        if (doc.RootElement.TryGetProperty("columns", out var cols) && cols.ValueKind == JsonValueKind.Array)
        {
            foreach (var c in cols.EnumerateArray())
            {
                if (c.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String)
                    result.Columns.Add(n.GetString() ?? "");
            }
        }

        var types = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (doc.RootElement.TryGetProperty("allowedMappings", out var m) && m.ValueKind == JsonValueKind.Object)
        {
            foreach (var col in m.EnumerateObject())
            {
                if (col.Value.ValueKind != JsonValueKind.Object) continue;
                foreach (var type in col.Value.EnumerateObject())
                    types.Add(type.Name);
            }
        }
        result.WorkItemTypes = types.ToList();
        return result;
    }

    public async Task<bool> TestConnectionAsync(string organization, string project)
    {
        try
        {
            var url = $"https://dev.azure.com/{Norm(organization)}/_apis/projects/{Uri.EscapeDataString(project)}?api-version=7.1";
            using var doc = await GetJsonAsync(url);
            return true;
        }
        catch { return false; }
    }

    public async Task<List<WorkItemInfo>> GetItemsInBoardColumnsAsync(
        string organization, string project, string team,
        IEnumerable<string> columns,
        IEnumerable<string>? workItemTypes, IEnumerable<TeamArea>? teamAreas)
    {
        var org = Norm(organization);
        var wiqlUrl = $"https://dev.azure.com/{org}/{Uri.EscapeDataString(project)}/{Uri.EscapeDataString(team)}/_apis/wit/wiql?api-version=7.1";

        var colList = columns.Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => $"'{Escape(c)}'").ToList();
        if (colList.Count == 0)
            throw new ArgumentException("Nenhuma coluna selecionada.");

        var sb = new StringBuilder();
        sb.Append("SELECT [System.Id] FROM WorkItems WHERE [System.TeamProject] = @project");
        sb.Append($" AND [System.BoardColumn] IN ({string.Join(",", colList)})");

        var types = workItemTypes?.Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => $"'{Escape(t)}'").ToList();
        if (types is { Count: > 0 })
            sb.Append($" AND [System.WorkItemType] IN ({string.Join(",", types)})");

        var areas = teamAreas?.Where(a => !string.IsNullOrWhiteSpace(a.Path)).ToList();
        if (areas is { Count: > 0 })
        {
            var parts = areas.Select(a => a.IncludeChildren
                ? $"[System.AreaPath] UNDER '{Escape(a.Path)}'"
                : $"[System.AreaPath] = '{Escape(a.Path)}'");
            sb.Append($" AND ({string.Join(" OR ", parts)})");
        }

        var body = JsonSerializer.Serialize(new { query = sb.ToString() });
        using var doc = await PostJsonAsync(wiqlUrl, body);

        var ids = new List<int>();
        foreach (var it in doc.RootElement.GetProperty("workItems").EnumerateArray())
            ids.Add(it.GetProperty("id").GetInt32());
        if (ids.Count == 0) return new List<WorkItemInfo>();

        // workitemsbatch limits to 200 ids per call; chunk it.
        const int ChunkSize = 200;
        var batchUrl = $"https://dev.azure.com/{org}/_apis/wit/workitemsbatch?api-version=7.1";
        var items = new List<WorkItemInfo>(ids.Count);

        for (int i = 0; i < ids.Count; i += ChunkSize)
        {
            var chunk = ids.GetRange(i, Math.Min(ChunkSize, ids.Count - i));
            var batchBody = JsonSerializer.Serialize(new
            {
                ids = chunk,
                fields = new[] { "System.Id", "System.Title", "System.WorkItemType", "System.AssignedTo", "System.BoardColumn" }
            });
            using var batchDoc = await PostJsonAsync(batchUrl, batchBody);
            foreach (var wi in batchDoc.RootElement.GetProperty("value").EnumerateArray())
            {
                var id = wi.GetProperty("id").GetInt32();
                var f = wi.GetProperty("fields");
                items.Add(new WorkItemInfo
                {
                    Id = id,
                    Title = GetStr(f, "System.Title"),
                    Type = GetStr(f, "System.WorkItemType"),
                    AssignedTo = GetAssigned(f),
                    BoardColumn = GetStr(f, "System.BoardColumn"),
                    Url = $"https://dev.azure.com/{org}/{Uri.EscapeDataString(project)}/_workitems/edit/{id}"
                });
            }
        }
        return items;
    }

    private async Task<JsonDocument> GetJsonAsync(string url)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = await _auth.GetAuthHeaderAsync();
        req.Headers.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
        var resp = await _http.SendAsync(req);
        await EnsureSuccess(resp, url);
        return JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
    }

    private async Task<JsonDocument> PostJsonAsync(string url, string body)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Headers.Authorization = await _auth.GetAuthHeaderAsync();
        req.Headers.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
        req.Content = new StringContent(body, Encoding.UTF8, "application/json");
        var resp = await _http.SendAsync(req);
        await EnsureSuccess(resp, url);
        return JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
    }

    private static async Task EnsureSuccess(HttpResponseMessage resp, string url)
    {
        if (resp.IsSuccessStatusCode) return;
        var body = await resp.Content.ReadAsStringAsync();
        // DevOps sometimes returns a 203 HTML page when auth fails
        if ((int)resp.StatusCode == 203 || body.StartsWith("<"))
            throw new InvalidOperationException("Falha de autenticação — refaça o Login (ou verifique o PAT).");
        throw new InvalidOperationException($"HTTP {(int)resp.StatusCode} em {url}: {body}");
    }

    private static string GetStr(JsonElement fields, string name)
        => fields.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString() ?? "" : "";

    private static string GetAssigned(JsonElement fields)
    {
        if (!fields.TryGetProperty("System.AssignedTo", out var v)) return "";
        if (v.ValueKind == JsonValueKind.Object && v.TryGetProperty("displayName", out var dn))
            return dn.GetString() ?? "";
        return v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
    }

    private static string Norm(string org) => Uri.EscapeDataString(org.Trim().Trim('/'));
    private static string Escape(string s) => s.Replace("'", "''");

    public void Dispose() => _http.Dispose();
}
