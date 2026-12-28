# TMS merchant onboarding — concept demo

A small ASP.NET Core (minimal API) demo of the **maker-checker onboarding workflow** used in terminal management systems: a maker submits a merchant onboarding request (merchant details, terminal profile, number of terminals), it waits as *Pending*, and a checker approves or rejects it. Approved merchants appear in the merchants list, ready for terminal assignment and parameter download.

```bash
dotnet run
# open http://localhost:5xxx (the console prints the URL)
```

Then use the page, or the API directly:

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/requests` | onboarding requests (pending and decided) |
| POST | `/api/requests` | the **maker** submits: `{ merchantName, city, profile, terminalCount }` |
| POST | `/api/requests/{id}/approve` | the **checker** approves → merchant created |
| POST | `/api/requests/{id}/reject` | the checker rejects |
| GET | `/api/merchants` | approved merchants |

**Demo scope:** in-memory store (data resets on restart), basic validation, fictional sample data. This is original code written to illustrate the workflow category — it is not an employer system, contains no client data, and is not connected to any live service.
