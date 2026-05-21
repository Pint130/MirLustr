using MirLustr;
using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace MirLustr
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Role { get; set; }
        public bool IsActive { get; set; }
        public DateTime? LastLogin { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class Product
    {
        public int Id { get; set; }
        public string Article { get; set; }
        public string Name { get; set; }
        public string Brand { get; set; }
        public string Category { get; set; }
        public string SubCategory { get; set; }
        public decimal Price { get; set; }
        public decimal? PurchasePrice { get; set; }
        public int Stock { get; set; }
        public int MinStock { get; set; }
        public string Unit { get; set; }
        public string Description { get; set; }
        public string Specifications { get; set; }
        public string ImageUrl { get; set; }
        public bool IsActive { get; set; }
        public decimal Profit => Price - (PurchasePrice ?? 0);
        public decimal ProfitPercent => PurchasePrice.HasValue && PurchasePrice > 0 ? (Profit / PurchasePrice.Value) * 100 : 0;
    }

    public class SaleItem
    {
        public int Id { get; set; }
        public int SaleId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string ProductArticle { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Discount { get; set; }
        public decimal TotalPrice { get; set; }
    }

    public class CartItem
    {
        public Product Product { get; set; }
        public int Quantity { get; set; }
        public decimal TotalPrice => Product.Price * Quantity;
    }

    public class Category
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int? ParentId { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
        public List<Category> SubCategories { get; set; } = new List<Category>();
    }

    public class Supplier
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string ContactPerson { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public bool IsActive { get; set; }
    }

    public class Supply
    {
        public int Id { get; set; }
        public string SupplyNumber { get; set; }
        public int SupplierId { get; set; }
        public string SupplierName { get; set; }
        public DateTime SupplyDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; }
        public string Notes { get; set; }
        public List<SupplyItem> Items { get; set; } = new List<SupplyItem>();
    }

    public class SupplyItem
    {
        public int Id { get; set; }
        public int SupplyId { get; set; }
        public int ProductId { get; set; }
        public string Article { get; set; }
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public decimal TotalPrice { get; set; }
    }

    public class SupplyItemDetail
    {
        public int Id { get; set; }
        public int SupplyId { get; set; }
        public int ProductId { get; set; }
        public string Article { get; set; }
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public decimal TotalPrice { get; set; }
    }

    public class Return
    {
        public int Id { get; set; }
        public string ReturnNumber { get; set; }
        public int? SaleId { get; set; }
        public string SaleNumber { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public string Reason { get; set; }
        public DateTime ReturnDate { get; set; }
        public string Status { get; set; }
    }

    public class DashboardStats
    {
        public int TotalProducts { get; set; }
        public int LowStockProducts { get; set; }
        public int TotalSalesToday { get; set; }
        public decimal RevenueToday { get; set; }
        public int TotalSalesMonth { get; set; }
        public decimal RevenueMonth { get; set; }
        public int TotalCustomers { get; set; }
        public decimal AverageCheck { get; set; }
    }
    public class DiscountWindowModel
    {
        public decimal DiscountPercent { get; set; }
    }

    public class AddStockModel
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public decimal TotalAmount => Quantity * PurchasePrice;
    }
}
public class ReceiptItem
{
    public string Name { get; set; }
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Total { get; set; }
}

// Обновите класс Sale, добавьте поле Items
public class Sale
{
    public int Id { get; set; }
    public string SaleNumber { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; }
    public string CustomerName { get; set; }
    public string CustomerPhone { get; set; }
    public string CustomerEmail { get; set; }
    public DateTime SaleDate { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalAmount { get; set; }
    public string PaymentMethod { get; set; }
    public string PaymentStatus { get; set; }
    public string Status { get; set; }
    public string Notes { get; set; }
    public List<SaleItem> Items { get; set; } = new List<SaleItem>();
}

public class SupplyHistoryItem
{
    public int Id { get; set; }
    public string SupplyNumber { get; set; }
    public int SupplierId { get; set; }
    public string SupplierName { get; set; }
    public string SuppliersList { get; set; }
    public DateTime SupplyDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; }
    public string Notes { get; set; }
    public int ItemsCount { get; set; }
}
public class Brand
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string Country { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public int ProductCount { get; set; }
}

public class MovementItem
{
    public string SaleNumber { get; set; }
    public string CustomerName { get; set; }
    public DateTime SaleDate { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public string SellerName { get; set; }
}
public class MovementItemFull
{
    public string OperationType { get; set; }
    public string DocumentNumber { get; set; }
    public DateTime OperationDate { get; set; }
    public string Counterparty { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public string Employee { get; set; }
    public Brush OperationColor { get; set; }  // ← добавить это
}