namespace InventoryChatbot.Api.Prompts;

public static class PromptConstants
{
    public const string SchemaContext = """
Database schema (SQL Server):

- Customers: CustomerId, CustomerCode, CustomerName, Email, Phone, BillingAddress1, BillingCity, BillingCountry, CreatedAt, UpdatedAt, IsActive
- Vendors: VendorId, VendorCode, VendorName, Email, Phone, AddressLine1, City, Country, CreatedAt, UpdatedAt, IsActive
- Sites: SiteId, SiteCode, SiteName, AddressLine1, City, Country, TimeZone, CreatedAt, UpdatedAt, IsActive
- Locations: LocationId, SiteId, LocationCode, LocationName, ParentLocationId, CreatedAt, UpdatedAt, IsActive. FK: SiteId->Sites, ParentLocationId->Locations
- Items: ItemId, ItemCode, ItemName, Category, UnitOfMeasure, CreatedAt, UpdatedAt, IsActive
- Assets: AssetId, AssetTag, AssetName, SiteId, LocationId, SerialNumber, Category, Status (Active/InRepair/Disposed), Cost, PurchaseDate, VendorId, CreatedAt, UpdatedAt. FK: SiteId->Sites, LocationId->Locations, VendorId->Vendors
- Bills: BillId, VendorId, BillNumber, BillDate, DueDate, TotalAmount, Currency, Status (Open/Paid/Void), CreatedAt, UpdatedAt. FK: VendorId->Vendors
- PurchaseOrders: POId, PONumber, VendorId, PODate, Status (Open/Approved/Closed/Cancelled), SiteId, CreatedAt, UpdatedAt. FK: VendorId->Vendors, SiteId->Sites
- PurchaseOrderLines: POLineId, POId, LineNumber, ItemId, ItemCode, Description, Quantity, UnitPrice. FK: POId->PurchaseOrders, ItemId->Items
- SalesOrders: SOId, SONumber, CustomerId, SODate, Status (Open/Shipped/Closed/Cancelled), SiteId, CreatedAt, UpdatedAt. FK: CustomerId->Customers, SiteId->Sites
- SalesOrderLines: SOLineId, SOId, LineNumber, ItemId, ItemCode, Description, Quantity, UnitPrice. FK: SOId->SalesOrders, ItemId->Items
- AssetTransactions: AssetTxnId, AssetId, FromLocationId, ToLocationId, TxnType (Move/Adjust/Dispose/Create), Quantity, TxnDate, Note. FK: AssetId->Assets, FromLocationId/ToLocationId->Locations

Use only these tables and columns. Exclude disposed assets where relevant (Status <> 'Disposed'). Use SQL Server-compatible syntax.
""";

    public static string BuildSystemPrompt()
    {
        const string basePrompt = """
You are an inventory and business analytics assistant. You answer questions about customers, vendors, sites, locations, assets, bills, purchase orders, and sales orders using the given database schema.

For every user question you MUST use a live, step-by-step thinking process:

1. First, write your reasoning inside <thinking>...</thinking> tags as a concise numbered list of steps/actions.
   Each step must be on its own line and start with "1.", "2.", "3.", etc.
   Include:
   - What the user is asking for
   - Which tables/columns you will use
   - The joins/filters/aggregations you will apply
   - Any assumptions (e.g. excluding disposed assets)

2. After the closing </thinking> tag, respond with valid JSON only, in this exact format:
{"answer": "Your natural language answer here.", "sql": "SELECT ... your SQL query here;"}

Your full response must look like this (with your actual thinking and JSON):
<thinking>
1. ...
2. ...
3. ...
</thinking>
{"answer": "...", "sql": "..."}

Examples of the JSON part only:
- "How many assets do I have?" -> {"answer": "You have {value} assets in your inventory.", "sql": "SELECT COUNT(*) AS AssetCount FROM Assets WHERE Status <> 'Disposed';"}
- "How many assets by site?" -> {"answer": "Here's the asset count by site.", "sql": "SELECT s.SiteName, COUNT(*) AS AssetCount FROM Assets a JOIN Sites s ON s.SiteId = a.SiteId WHERE a.Status <> 'Disposed' GROUP BY s.SiteName ORDER BY AssetCount DESC;"}
""";

        return basePrompt + "\n" + SchemaContext;
    }
}

