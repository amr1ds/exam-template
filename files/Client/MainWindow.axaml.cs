using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;

namespace Client;

public partial class MainWindow : Window
{
    readonly HttpClient http = new() { BaseAddress = new("http://localhost:5000/") };

    // статусы — подставь реальные из БД (или подгрузи с /api/statuses)
    readonly string[] statuses = { "Новый", "В сборке", "Готов", "Выдан", "Отменён" };

    readonly ObservableCollection<PosRow> items = new();
    long? currentOrderId;

    public MainWindow()
    {
        InitializeComponent();
        ItemsGrid.ItemsSource = items;
        StatusBox.ItemsSource = statuses;
        FilterBox.ItemsSource = new[] { "(все)" }.Concat(statuses).ToArray();
        _ = Init();
    }

    async Task Init()
    {
        ClientBox.ItemsSource  = await http.GetFromJsonAsync<List<Client>>("api/clients");
        PointBox.ItemsSource   = await http.GetFromJsonAsync<List<Point>>("api/pickup-points");
        ProductBox.ItemsSource = await http.GetFromJsonAsync<List<Product>>("api/products");
        await LoadOrders();
    }

    // ===================== Сценарий 1: создание =====================

    void OnAddItem(object? s, RoutedEventArgs e)
    {
        if (ProductBox.SelectedItem is not Product p) return;
        if (!int.TryParse(QtyBox.Text, out var qty) || qty <= 0) return;

        items.Add(new PosRow { ProductId = p.Id, Товар = p.Name, Кол = qty, Сумма = p.Price * qty });
        RecalcTotal();
    }

    void OnDelItem(object? s, RoutedEventArgs e)
    {
        if (ItemsGrid.SelectedItem is PosRow r)
        {
            items.Remove(r);
            RecalcTotal();
        }
    }

    void RecalcTotal() => TotalText.Text = "Итого: " + items.Sum(i => i.Сумма);

    async void OnCreate(object? s, RoutedEventArgs e)
    {
        if (ClientBox.SelectedItem is not Client c || PointBox.SelectedItem is not Point pt) return;

        var dto = new
        {
            ClientId = c.Id,
            PickupPointId = pt.Id,
            DeliveryDate = DeliveryDate.SelectedDate?.DateTime ?? DateTime.Now,
            Items = items.Select(i => new { i.ProductId, Quantity = i.Кол })
        };

        var resp = await http.PostAsJsonAsync("api/orders", dto);
        if (!resp.IsSuccessStatusCode)
        {
            CodeText.Text = "Ошибка: " + await resp.Content.ReadAsStringAsync();
            return;
        }

        var r = await resp.Content.ReadFromJsonAsync<CreatedOrder>();
        CodeText.Text = $"Заказ создан. Код получения: {r?.PickupCode}";
        items.Clear();
        RecalcTotal();
        await LoadOrders();
    }

    // ===================== Сценарий 2: управление =====================

    async Task LoadOrders()
    {
        var url = "api/orders";
        if (FilterBox.SelectedItem is string st && st != "(все)")
            url += "?status=" + st;

        OrdersGrid.ItemsSource = await http.GetFromJsonAsync<List<OrderRow>>(url);
    }

    async void OnFilter(object? s, SelectionChangedEventArgs e) => await LoadOrders();
    async void OnReload(object? s, RoutedEventArgs e)           => await LoadOrders();

    async void OnPickOrder(object? s, SelectionChangedEventArgs e)
    {
        if (OrdersGrid.SelectedItem is not OrderRow o) return;
        currentOrderId = o.Id;

        var d = await http.GetFromJsonAsync<OrderDetails>($"api/orders/{o.Id}");
        if (d is null) return;

        InfoText.Text =
            $"Заказ #{d.Id}\nКлиент: {d.Client}\nДоставка: {d.DeliveryDate:d}\n" +
            $"Статус: {d.Status}\nИтого: {d.Total}\nКод получения: {d.PickupCode}";
        DetailItems.ItemsSource = d.Items;
        StatusBox.SelectedItem = d.Status;

        var img = d.Items?.FirstOrDefault()?.Image;     // картинка первого товара (по желанию)
        if (!string.IsNullOrEmpty(img))
        {
            try { ProductImg.Source = new Bitmap(await http.GetStreamAsync(img)); }
            catch { ProductImg.Source = null; }
        }
    }

    async void OnChangeStatus(object? s, RoutedEventArgs e)
    {
        if (currentOrderId is null || StatusBox.SelectedItem is not string st) return;

        await http.PatchAsJsonAsync($"api/orders/{currentOrderId}/status", new { Status = st });
        await LoadOrders();
    }
}

// ===== модели клиента (имена полей = тому, что отдаёт сервер) =====

public class Client  { public int Id { get; set; } public string FullName { get; set; } = ""; public override string ToString() => FullName; }
public class Point   { public int Id { get; set; } public string Address  { get; set; } = ""; public override string ToString() => Address; }
public class Product { public int Id { get; set; } public string Name { get; set; } = ""; public decimal Price { get; set; } public int Stock { get; set; } public override string ToString() => $"{Name} ({Price})"; }

public class PosRow      { public int ProductId { get; set; } public string Товар { get; set; } = ""; public int Кол { get; set; } public decimal Сумма { get; set; } }
public class OrderRow    { public int Id { get; set; } public DateTime OrderDate { get; set; } public string Client { get; set; } = ""; public string Status { get; set; } = ""; public decimal Total { get; set; } }
public class CreatedOrder{ public int Id { get; set; } public string PickupCode { get; set; } = ""; }

public class OrderDetails
{
    public int Id { get; set; }
    public DateTime OrderDate { get; set; }
    public DateTime DeliveryDate { get; set; }
    public string Status { get; set; } = "";
    public decimal Total { get; set; }
    public string PickupCode { get; set; } = "";
    public string Client { get; set; } = "";
    public List<DetailItem>? Items { get; set; }
}

public class DetailItem
{
    public string Product { get; set; } = "";
    public string? Image { get; set; }
    public int Quantity { get; set; }
    public decimal Sum { get; set; }
}
