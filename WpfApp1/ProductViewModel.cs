using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using WpfApp1;

namespace WpfApp1
{
    public class ProductViewModel
    {
        public Products_ Entity { get; }

        public ProductViewModel(Products_ product)
        {
            Entity = product;
        }

        public string Article => Entity.article;
        public string CategoryName => Entity.Categories_?.category_name ?? "Без категории";
        public string ProductTypeName => Entity.Product_Types_?.product_type_name ?? "Товар";
        public string Description => Entity.description ?? "";
        public string ManufacturerName => Entity.Manufacturers_?.manufacturer_name ?? "Не указан";
        public string SupplierName => Entity.Suppliers_?.supplier_name ?? "Не указан";
        public string UnitName => Entity.Units_?.unit_name ?? "шт.";
        public double Price => Entity.price ?? 0;
        public double Discount => Entity.discount_percent ?? 0;

        public int StockQuantity
        {
            get
            {
                var stocks = Core.Context.Product_Stock_
                    .Where(s => s.article == Entity.article)
                    .ToList();
                return (int)stocks.Sum(s => s.stock_quantity ?? 0);
            }
        }

        public bool HasDiscount => Discount > 0;
        public Visibility DiscountVisibility => HasDiscount ? Visibility.Visible : Visibility.Collapsed;
        public Visibility RegularPriceVisibility => HasDiscount ? Visibility.Collapsed : Visibility.Visible;

        public string FormattedOldPrice => $"{Price:F2} руб.";
        public string FormattedFinalPrice => $"{Price * (1 - Discount / 100.0):F2} руб.";
        public string DiscountText => $"{Discount:F0}%";

        public Brush CardBackground
        {
            get
            {
                if (StockQuantity <= 0)
                    return new SolidColorBrush(Colors.LightBlue);
                if (Discount > 15)

                    return (SolidColorBrush)new BrushConverter().ConvertFrom("#2E8B57");
                return Brushes.White;
            }
        }

        public string ImagePath
        {
            get
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                if (!string.IsNullOrWhiteSpace(Entity.photo))
                {
                    string fullPath = Path.Combine(baseDir, "Resources", Entity.photo);
                    if (File.Exists(fullPath))
                        return fullPath;
                }
                return Path.Combine(baseDir, "Resources", "picture.png");
            }
        }
    }
}
