using Microsoft.Win32;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using WpfApp1;

namespace WpfApp1
{
    public partial class ProductEditWindow : Window
    {
        private readonly Products_ _editingProduct;
        private readonly MainWindow _parentWindow;
        private readonly bool _isNewProduct;
        private string _selectedSourceImagePath = null;

        public ProductEditWindow(Products_ product, MainWindow parentWindow)
        {
            InitializeComponent();
            _editingProduct = product;
            _parentWindow = parentWindow;
            _isNewProduct = (product == null);

            LoadComboBoxes();
            InitializeFormState();
        }

        private void LoadComboBoxes()
        {
            CmbProductType.ItemsSource = Core.Context.Product_Types_.ToList();
            CmbCategory.ItemsSource = Core.Context.Categories_.ToList();
            CmbManufacturer.ItemsSource = Core.Context.Manufacturers_.ToList();
            CmbSupplier.ItemsSource = Core.Context.Suppliers_.ToList();
            CmbUnit.ItemsSource = Core.Context.Units_.ToList();
        }

        private void InitializeFormState()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;

            if (_isNewProduct)
            {
                this.Title = "Добавление нового товара";
                TxtHeader.Text = "Добавление нового товара";
                // При добавлении ID скрывается и вычисляется автоматически при сохранении
                PanelId.Visibility = Visibility.Collapsed;
                SetPreviewImage(Path.Combine(baseDir, "Resources", "picture.png"));
            }
            else
            {
                this.Title = $"Редактирование товара — {_editingProduct.article}";
                TxtHeader.Text = "Редактирование товара";
                PanelId.Visibility = Visibility.Visible;
                TxtArticle.Text = _editingProduct.article;

                CmbProductType.SelectedValue = _editingProduct.product_type_id;
                CmbCategory.SelectedValue = _editingProduct.category_id;
                CmbManufacturer.SelectedValue = _editingProduct.manufacturer_id;
                CmbSupplier.SelectedValue = _editingProduct.supplier_id;
                CmbUnit.SelectedValue = _editingProduct.unit_id;

                TxtPrice.Text = (_editingProduct.price ?? 0).ToString("F2");
                TxtDiscount.Text = (_editingProduct.discount_percent ?? 0).ToString("F0");
                TxtDescription.Text = _editingProduct.description;

                int totalStock = (int)Core.Context.Product_Stock_
                    .Where(s => s.article == _editingProduct.article)
                    .ToList()
                    .Sum(s => s.stock_quantity ?? 0);
                TxtStock.Text = totalStock.ToString();

                string currentPhoto = !string.IsNullOrWhiteSpace(_editingProduct.photo)
                    ? Path.Combine(baseDir, "Resources", _editingProduct.photo)
                    : Path.Combine(baseDir, "Resources", "picture.png");

                if (!File.Exists(currentPhoto))
                    currentPhoto = Path.Combine(baseDir, "Resources", "picture.png");

                SetPreviewImage(currentPhoto);
            }
        }

        // Загрузка изображения без блокировки файла на диске
        private void SetPreviewImage(string path)
        {
            if (!File.Exists(path)) return;
            BitmapImage bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(path, UriKind.Absolute);
            bitmap.EndInit();
            ImgPreview.Source = bitmap;
        }

        private void BtnSelectPhoto_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog
            {
                Filter = "Изображения (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png",
                Title = "Выберите фотографию товара"
            };

            if (dlg.ShowDialog() == true)
            {
                _selectedSourceImagePath = dlg.FileName;
                SetPreviewImage(_selectedSourceImagePath);
            }
        }

        // Масштабирование и сохранение изображения размером 300x200 в папку приложения
        // Масштабирование и сохранение изображения размером 300x200 средствами WPF
        private string SaveResizedImage(string sourcePath, string articleCode)
        {
            string resourcesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources");
            Directory.CreateDirectory(resourcesDir);

            string newFileName = $"{articleCode}_{DateTime.Now:yyyyMMddHHmmss}.jpg";
            string destPath = Path.Combine(resourcesDir, newFileName);

            BitmapImage srcBitmap = new BitmapImage();
            srcBitmap.BeginInit();
            srcBitmap.CacheOption = BitmapCacheOption.OnLoad;
            srcBitmap.UriSource = new Uri(sourcePath, UriKind.Absolute);
            srcBitmap.EndInit();

            double scaleX = 300.0 / srcBitmap.PixelWidth;
            double scaleY = 200.0 / srcBitmap.PixelHeight;
            TransformedBitmap resizedBitmap = new TransformedBitmap(
                srcBitmap,
                new System.Windows.Media.ScaleTransform(scaleX, scaleY)
            );

            JpegBitmapEncoder encoder = new JpegBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(resizedBitmap));

            using (FileStream fs = new FileStream(destPath, FileMode.Create))
            {
                encoder.Save(fs);
            }

            return newFileName;
        }


        // Автоматическая генерация следующего ID (+1 к максимальному числовому суффиксу или количеству)
        private string GenerateNextArticleId()
        {
            int nextNumber = Core.Context.Products_.Count() + 1;
            string candidate = $"ART{nextNumber:D3}";
            while (Core.Context.Products_.Any(p => p.article == candidate))
            {
                nextNumber++;
                candidate = $"ART{nextNumber:D3}";
            }
            return candidate;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (CmbProductType.SelectedValue == null || CmbCategory.SelectedValue == null ||
                CmbManufacturer.SelectedValue == null || CmbSupplier.SelectedValue == null ||
                CmbUnit.SelectedValue == null)
            {
                MessageBox.Show("Заполните все выпадающие списки (тип товара, категория, производитель, поставщик, единица измерения).",
                    "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string normalizedPrice = TxtPrice.Text.Replace('.', ',');
            if (!double.TryParse(normalizedPrice, out double price) || price < 0)
            {
                MessageBox.Show("Некорректное значение цены.\nУкажите положительное число (допускаются сотые доли, например 2500,50).",
                    "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(TxtStock.Text.Trim(), out int stockQty) || stockQty < 0)
            {
                MessageBox.Show("Некорректное количество на складе.\nМинимальное количество не может быть отрицательным.",
                    "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!double.TryParse(TxtDiscount.Text.Replace('.', ','), out double discount) || discount < 0 || discount > 100)
            {
                MessageBox.Show("Скидка должна быть числом от 0 до 100.",
                    "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                Products_ targetProduct = _isNewProduct ? new Products_() : _editingProduct;

                if (_isNewProduct)
                {
                    targetProduct.article = GenerateNextArticleId();
                }

                targetProduct.product_type_id = (double)CmbProductType.SelectedValue;
                targetProduct.category_id = (double)CmbCategory.SelectedValue;
                targetProduct.manufacturer_id = (double)CmbManufacturer.SelectedValue;
                targetProduct.supplier_id = (double)CmbSupplier.SelectedValue;
                targetProduct.unit_id = (double)CmbUnit.SelectedValue;
                targetProduct.price = Math.Round(price, 2);
                targetProduct.discount_percent = discount;
                targetProduct.description = TxtDescription.Text.Trim();

                // Обработка загрузки/замены фото и удаления старого файла
                if (!string.IsNullOrEmpty(_selectedSourceImagePath))
                {
                    if (!_isNewProduct && !string.IsNullOrWhiteSpace(targetProduct.photo))
                    {
                        string oldPhotoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", targetProduct.photo);
                        if (File.Exists(oldPhotoPath))
                        {
                            File.Delete(oldPhotoPath);
                        }
                    }
                    targetProduct.photo = SaveResizedImage(_selectedSourceImagePath, targetProduct.article);
                }

                if (_isNewProduct)
                {
                    Core.Context.Products_.Add(targetProduct);

                    double nextStockId = Core.Context.Product_Stock_.Any()
    ? Core.Context.Product_Stock_.Max(s => s.stock_id) + 1
    : 1;

                    Core.Context.Product_Stock_.Add(new Product_Stock_
                    {
                        stock_id = nextStockId,
                        article = targetProduct.article,
                        size = 40,
                        stock_quantity = stockQty
                    });
                }
                else
                {
                    // Обновляем остаток на складе по первому размерному ряду товара
                    var stockRows = Core.Context.Product_Stock_.Where(s => s.article == targetProduct.article).ToList();
                    if (stockRows.Any())
                    {
                        stockRows[0].stock_quantity = stockQty;
                        for (int i = 1; i < stockRows.Count; i++)
                        {
                            stockRows[i].stock_quantity = 0;
                        }
                    }
                    else
                    {
                        double nextStockId = Core.Context.Product_Stock_.Any()
    ? Core.Context.Product_Stock_.Max(s => s.stock_id) + 1
    : 1;

                        Core.Context.Product_Stock_.Add(new Product_Stock_
                        {
                            stock_id = nextStockId,
                            article = targetProduct.article,
                            size = 40,
                            stock_quantity = stockQty
                        });
                    }
                }
                Core.Context.SaveChanges();
                _parentWindow.RefreshProductsList();
                MessageBox.Show("Данные товара успешно сохранены.",
                "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении данных в БД:\n{ex.Message}",
                "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
