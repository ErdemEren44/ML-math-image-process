using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using MLImageApp.Core;

namespace MLImageApp.UI;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private Image<Rgba32>? _original;
    private Image<Rgba32>? _current;

    public MainWindow()
    {
        InitializeComponent();
    }

    private void OnOpenImage(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Filter = "Resimler|*.png;*.jpg;*.jpeg;*.bmp;*.gif|Tümü|*.*"
        };
        if (dlg.ShowDialog() == true)
        {
            _original?.Dispose();
            _current?.Dispose();
            _original = ImageProcessor.Load(dlg.FileName);
            _current = ImageProcessor.Clone(_original);
            ShowImage(_current);
            StatusText.Text = $"Yüklendi: {_current.Width}x{_current.Height}";
        }
    }

    private void OnSaveImage(object sender, RoutedEventArgs e)
    {
        if (_current == null)
        {
            StatusText.Text = "Önce bir görüntü açın.";
            return;
        }
        var dlg = new SaveFileDialog
        {
            Filter = "PNG|*.png|JPEG|*.jpg;*.jpeg|BMP|*.bmp"
        };
        if (dlg.ShowDialog() == true)
        {
            using var fs = File.Create(dlg.FileName);
            var ext = System.IO.Path.GetExtension(dlg.FileName).ToLowerInvariant();
            if (ext == ".jpg" || ext == ".jpeg")
                _current.SaveAsJpeg(fs);
            else if (ext == ".bmp")
                _current.SaveAsBmp(fs);
            else
                _current.SaveAsPng(fs);
            StatusText.Text = "Kaydedildi.";
        }
    }

    private void OnGrayscale(object sender, RoutedEventArgs e)
    {
        if (_current == null)
        {
            StatusText.Text = "Önce bir görüntü açın.";
            return;
        }
        var result = ImageProcessor.Grayscale(_current);
        _current.Dispose();
        _current = result;
        ShowImage(_current);
        StatusText.Text = "Grayscale uygulandı.";
    }

    private void OnBlur(object sender, RoutedEventArgs e)
    {
        if (_current == null)
        {
            StatusText.Text = "Önce bir görüntü açın.";
            return;
        }
        var sigma = (float)BlurSigmaSlider.Value;
        var result = ImageProcessor.GaussianBlur(_current, sigma);
        _current.Dispose();
        _current = result;
        ShowImage(_current);
        StatusText.Text = $"Gaussian blur σ={sigma:F1}";
    }

    private void OnKMeans(object sender, RoutedEventArgs e)
    {
        if (_current == null)
        {
            StatusText.Text = "Önce bir görüntü açın.";
            return;
        }
        var k = (int)KSlider.Value;
        var result = ImageProcessor.KMeansSegment(_current, k, 10);
        _current.Dispose();
        _current = result;
        ShowImage(_current);
        StatusText.Text = $"K-Means k={k}";
    }

    private void ShowImage(Image<Rgba32>? img)
    {
        if (img == null)
        {
            ImageView.Source = null;
            return;
        }
        using var ms = new MemoryStream();
        img.SaveAsPng(ms);
        ms.Position = 0;
        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.StreamSource = ms;
        bmp.EndInit();
        bmp.Freeze();
        ImageView.Source = bmp;
    }
}
