// ============================================================================
//  ПОСЛЕ SCAFFOLD: открой папку Models/ и замени имена под свои.
//  В Rider:  Edit -> Find -> Replace in Files  (Ctrl+Shift+R)
//
//   Контекст:   AppDb               (его имя задаёт флаг -c AppDb при scaffold)
//   DbSet'ы:    Orders, Products, Clients, PickupPoints, StatusLogs
//   Сущности:   Order, OrderItem, Product, Client, PickupPoint, StatusLog
//   Заказ:      Id, ClientId, PickupPointId, OrderDate, DeliveryDate,
//               Status, Total, PickupCode
//   Навигации:  Order.Client, Order.OrderItems, OrderItem.Product
//   Товар:      Name, Price, Stock, ImageUrl
//   Позиция:    ProductId, Quantity, Sum
//   Клиент:     FullName        Пункт выдачи: Address
//   Лог:        OrderId, Status, ChangedAt
//
//   Если статус — отдельная таблица (а не строка): меняй Status -> StatusId
//   и добавь /api/statuses (см. внизу, закомментировано).
// ============================================================================

using Microsoft.EntityFrameworkCore;
using Server.Models;                 // <- namespace из scaffold (Server + папка Models)

var b = WebApplication.CreateBuilder(args);

b.WebHost.UseUrls("http://localhost:5000");   // фиксируем порт -> совпадает с клиентом

var cs = b.Configuration.GetConnectionString("Default");
b.Services.AddDbContext<AppDb>(o => o.UseMySql(cs, ServerVersion.AutoDetect(cs)));
b.Services.AddCors();
b.Services.AddEndpointsApiExplorer();
b.Services.AddSwaggerGen();

var app = b.Build();
app.UseSwagger();
app.UseSwaggerUI();
app.UseCors(p => p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());

// ---------- справочники (для выпадающих списков) ----------
app.MapGet("/api/products",      (AppDb db) => db.Products.ToListAsync());
app.MapGet("/api/clients",       (AppDb db) => db.Clients.ToListAsync());
app.MapGet("/api/pickup-points", (AppDb db) => db.PickupPoints.ToListAsync());

app.MapPost("/api/clients", async (Client c, AppDb db) =>
{
    db.Clients.Add(c);
    await db.SaveChangesAsync();
    return Results.Ok(c);
});

// ---------- список заказов (+ фильтр по статусу) ----------
app.MapGet("/api/orders", async (string? status, AppDb db) =>
{
    var q = db.Orders.Include(o => o.Client).AsQueryable();
    if (!string.IsNullOrEmpty(status))
        q = q.Where(o => o.Status == status);

    return await q.Select(o => new
    {
        o.Id,
        o.OrderDate,
        Client = o.Client.FullName,
        o.Status,
        o.Total
    }).ToListAsync();
});

// ---------- детали заказа (полная инфа + позиции) ----------
app.MapGet("/api/orders/{id}", async (int id, AppDb db) =>
{
    var o = await db.Orders
        .Include(x => x.Client)
        .Include(x => x.OrderItems).ThenInclude(i => i.Product)
        .FirstOrDefaultAsync(x => x.Id == id);

    if (o is null) return Results.NotFound();

    return Results.Ok(new
    {
        o.Id,
        o.OrderDate,
        o.DeliveryDate,
        o.Status,
        o.Total,
        o.PickupCode,
        Client = o.Client.FullName,
        Items = o.OrderItems.Select(i => new
        {
            Product = i.Product.Name,
            Image = i.Product.ImageUrl,
            i.Quantity,
            i.Sum
        })
    });
});

// ---------- создание заказа ----------
app.MapPost("/api/orders", async (CreateOrder dto, AppDb db) =>
{
    var order = new Order
    {
        ClientId = dto.ClientId,
        PickupPointId = dto.PickupPointId,
        OrderDate = DateTime.Now,
        DeliveryDate = dto.DeliveryDate,
        Status = "Новый",                                   // <- стартовый статус из БД
        PickupCode = Guid.NewGuid().ToString("N")[..6].ToUpper(),
        OrderItems = new List<OrderItem>()
    };

    decimal total = 0;
    foreach (var it in dto.Items)
    {
        var p = await db.Products.FindAsync(it.ProductId);
        if (p is null) return Results.BadRequest($"Нет товара {it.ProductId}");
        if (p.Stock < it.Quantity) return Results.BadRequest($"Мало остатка: {p.Name}");

        var sum = p.Price * it.Quantity;
        total += sum;
        order.OrderItems.Add(new OrderItem { ProductId = p.Id, Quantity = it.Quantity, Sum = sum });
        p.Stock -= it.Quantity;                             // списание остатка (можно убрать)
    }
    order.Total = total;

    db.Orders.Add(order);
    await db.SaveChangesAsync();
    return Results.Ok(new { order.Id, order.PickupCode });
});

// ---------- смена статуса + лог в БД ----------
app.MapPatch("/api/orders/{id}/status", async (int id, StatusDto dto, AppDb db) =>
{
    var o = await db.Orders.FindAsync(id);
    if (o is null) return Results.NotFound();

    o.Status = dto.Status;
    db.StatusLogs.Add(new StatusLog { OrderId = id, Status = dto.Status, ChangedAt = DateTime.Now });
    await db.SaveChangesAsync();
    return Results.Ok(o);
});

// ---------- (если статусы — отдельная таблица, раскомментируй) ----------
// app.MapGet("/api/statuses", (AppDb db) => db.Statuses.ToListAsync());

app.Run();

// ----- DTO запросов (это НЕ таблицы, не трогаем) -----
record CreateOrder(int ClientId, int PickupPointId, DateTime DeliveryDate, List<ItemReq> Items);
record ItemReq(int ProductId, int Quantity);
record StatusDto(string Status);
