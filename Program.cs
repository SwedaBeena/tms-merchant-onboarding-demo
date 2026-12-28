// TMS merchant onboarding demo — maker-checker workflow.
// Original demo code with fictional data. POST /api/requests creates a PENDING onboarding
// request (the maker); POST /api/requests/{id}/approve or /reject applies the checker's
// decision. Approved merchants appear in GET /api/merchants, ready for terminal assignment.
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

var db = new Database();
db.Seed("Cedar Café", "Sharjah", "Countertop · dual-profile", 2);
db.Seed("Harbor Books", "Dubai", "Handheld · printer", 1);

app.MapGet("/api/requests", () => db.Requests.Where(r => r.Status != "Rejected").Select(r => r.ToDto()));

app.MapPost("/api/requests", (NewRequest body) =>
{
    var errors = new List<string>();
    if (string.IsNullOrWhiteSpace(body.MerchantName)) errors.Add("Merchant name is required");
    if (string.IsNullOrWhiteSpace(body.City)) errors.Add("City is required");
    if (body.TerminalCount is < 1 or > 9) errors.Add("Terminal count must be 1-9");
    if (errors.Count > 0) return Results.BadRequest(new { errors });

    var request = db.Create(body);
    return Results.Created($"/api/requests/{request.Id}", request.ToDto());
});

app.MapPost("/api/requests/{id}/approve", (int id) => db.Decide(id, "Approved") is { } r
    ? Results.Ok(r.ToDto()) : Results.NotFound(new { message = "Request not found or already decided" }));

app.MapPost("/api/requests/{id}/reject", (int id) => db.Decide(id, "Rejected") is { } r
    ? Results.Ok(r.ToDto()) : Results.NotFound(new { message = "Request not found or already decided" }));

app.MapGet("/api/merchants", () => db.Merchants.Select(m => m.ToDto()));

app.Run();

// ---------- in-memory model (demo only - no database) ----------

record NewRequest(string MerchantName, string City, string Profile, int TerminalCount);

record RequestDto(int Id, string MerchantName, string City, string Profile, int TerminalCount, string Status, string CreatedAt);

record MerchantDto(int Id, string MerchantName, string City, int Terminals, string Status, string CreatedAt);

class Request
{
    public int Id { get; set; }
    public required string MerchantName { get; set; }
    public required string City { get; set; }
    public required string Profile { get; set; }
    public int TerminalCount { get; set; }
    public string Status { get; set; } = "Pending"; // maker submits -> checker decides
    public DateTime CreatedAt { get; set; }

    public RequestDto ToDto() => new(Id, MerchantName, City, Profile, TerminalCount, Status, CreatedAt.ToString("dd-MMM-yyyy HH:mm"));
}

class Merchant
{
    public int Id { get; set; }
    public required string MerchantName { get; set; }
    public required string City { get; set; }
    public int Terminals { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedAt { get; set; }

    public MerchantDto ToDto() => new(Id, MerchantName, City, Terminals, Status, CreatedAt.ToString("dd-MMM-yyyy HH:mm"));
}

class Database
{
    private readonly object _gate = new();
    private readonly List<Request> _requests = [];
    private readonly List<Merchant> _merchants = [];
    private int _requestId;
    private int _merchantId;

    public IEnumerable<Request> Requests { get { lock (_gate) return _requests.ToList(); } }
    public IEnumerable<Merchant> Merchants { get { lock (_gate) return _merchants.ToList(); } }

    public Request Create(NewRequest body)
    {
        lock (_gate)
        {
            var request = new Request
            {
                Id = ++_requestId,
                MerchantName = body.MerchantName.Trim(),
                City = body.City.Trim(),
                Profile = body.Profile,
                TerminalCount = body.TerminalCount,
                CreatedAt = DateTime.Now,
            };
            _requests.Add(request);
            return request;
        }
    }

    public Request? Decide(int id, string decision)
    {
        lock (_gate)
        {
            var request = _requests.FirstOrDefault(r => r.Id == id && r.Status == "Pending");
            if (request == null) return null;
            request.Status = decision;
            if (decision == "Approved")
                _merchants.Add(new Merchant
                {
                    Id = ++_merchantId,
                    MerchantName = request.MerchantName,
                    City = request.City,
                    Terminals = request.TerminalCount,
                    CreatedAt = DateTime.Now,
                });
            return request;
        }
    }

    public void Seed(string name, string city, string profile, int terminals)
    {
        lock (_gate)
        {
            var request = new Request
            {
                Id = ++_requestId, MerchantName = name, City = city, Profile = profile,
                TerminalCount = terminals, CreatedAt = DateTime.Now.AddHours(-2),
            };
            _requests.Add(request);
        }
    }
}
