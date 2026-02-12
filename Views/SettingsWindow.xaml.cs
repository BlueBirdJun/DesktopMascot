using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using DesktopMascot.Models;
using Microsoft.Win32;

namespace DesktopMascot.Views;

/// <summary>
/// Settings window for character name, owner name, speed, scale, and character image
/// </summary>
public partial class SettingsWindow : Window
{
    private readonly AppSettings _settings;
    private List<string> _imageFiles = new();
    private bool _isLoadingImages;

    /// <summary>
    /// Fired when the user saves settings successfully
    /// </summary>
    public event Action<AppSettings>? SettingsSaved;

    public SettingsWindow(AppSettings settings)
    {
        InitializeComponent();
        _settings = settings;

        // Populate UI from settings
        TxtCharacterName.Text = _settings.CharacterName;
        TxtOwnerName.Text = _settings.OwnerName;
        SliderSpeed.Value = _settings.MoveSpeed;
        SliderScale.Value = _settings.CharacterScale;

        UpdateSpeedText();
        UpdateScaleText();

        SliderSpeed.ValueChanged += (_, _) => UpdateSpeedText();
        SliderScale.ValueChanged += (_, _) => UpdateScaleText();

        // Load available character images
        LoadImageList();
    }

    private void LoadImageList()
    {
        _isLoadingImages = true;
        try
        {
            _imageFiles = AppSettings.GetAvailableCharacterImages();

            CmbCharacterImage.Items.Clear();
            foreach (var file in _imageFiles)
            {
                // Display friendly name (remove "user:" prefix for display)
                var displayName = file.StartsWith("user:") ? file.Substring(5) + " (Custom)" : file;
                CmbCharacterImage.Items.Add(displayName);
            }

            // Select current image
            var currentFile = _settings.CharacterImageFile;
            var index = _imageFiles.IndexOf(currentFile);
            if (index >= 0)
            {
                CmbCharacterImage.SelectedIndex = index;
            }
            else if (_imageFiles.Count > 0)
            {
                CmbCharacterImage.SelectedIndex = 0;
            }

            // Show preview of current selection
            UpdatePreview();
        }
        catch
        {
            // Non-critical
        }
        finally
        {
            _isLoadingImages = false;
        }
    }

    private void CmbCharacterImage_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_isLoadingImages) return;
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        try
        {
            var selectedIndex = CmbCharacterImage.SelectedIndex;
            if (selectedIndex < 0 || selectedIndex >= _imageFiles.Count) return;

            var fileName = _imageFiles[selectedIndex];
            var fullPath = AppSettings.GetCharacterImagePath(fileName);

            if (File.Exists(fullPath))
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(fullPath);
                bitmap.DecodePixelHeight = 160; // Small preview size for performance
                bitmap.EndInit();
                bitmap.Freeze();
                ImgPreview.Source = bitmap;
            }
            else
            {
                ImgPreview.Source = null;
            }
        }
        catch
        {
            ImgPreview.Source = null;
        }
    }

    private void BtnAddImage_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new OpenFileDialog
            {
                Title = "Select Character Image",
                Filter = "Image Files|*.png;*.jpg;*.jpeg|PNG Files|*.png|JPEG Files|*.jpg;*.jpeg",
                Multiselect = false
            };

            if (dialog.ShowDialog() == true)
            {
                var sourceFile = dialog.FileName;
                var destFileName = Path.GetFileName(sourceFile);

                // Copy to Assets folder next to the exe
                var appDir = AppDomain.CurrentDomain.BaseDirectory;
                var assetsDir = Path.Combine(appDir, "Assets");
                Directory.CreateDirectory(assetsDir);

                var destPath = Path.Combine(assetsDir, destFileName);

                // If file already exists, ask to overwrite
                if (File.Exists(destPath) && destPath != sourceFile)
                {
                    var result = MessageBox.Show(
                        $"'{destFileName}' already exists in Assets.\nOverwrite?",
                        "File Exists",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);
                    if (result != MessageBoxResult.Yes) return;
                }

                if (destPath != sourceFile)
                    File.Copy(sourceFile, destPath, overwrite: true);

                // Reload and select the new image
                LoadImageList();

                var newIndex = _imageFiles.IndexOf(destFileName);
                if (newIndex >= 0)
                    CmbCharacterImage.SelectedIndex = newIndex;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to add image: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void UpdateSpeedText()
    {
        TxtSpeedValue.Text = $"{SliderSpeed.Value:F1}x";
    }

    private void UpdateScaleText()
    {
        TxtScaleValue.Text = $"{SliderScale.Value:F1}x";
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        try
        {
            if (e.ClickCount == 1)
                DragMove();
        }
        catch
        {
            // DragMove can throw if window is not visible
        }
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        var charName = TxtCharacterName.Text.Trim();
        var ownerName = TxtOwnerName.Text.Trim();

        if (string.IsNullOrEmpty(charName))
        {
            TxtCharacterName.Focus();
            return;
        }
        if (string.IsNullOrEmpty(ownerName))
        {
            TxtOwnerName.Focus();
            return;
        }

        _settings.CharacterName = charName;
        _settings.OwnerName = ownerName;
        _settings.MoveSpeed = SliderSpeed.Value;
        _settings.CharacterScale = SliderScale.Value;

        // Save selected character image
        var selectedIndex = CmbCharacterImage.SelectedIndex;
        if (selectedIndex >= 0 && selectedIndex < _imageFiles.Count)
        {
            _settings.CharacterImageFile = _imageFiles[selectedIndex];
        }

        _settings.Save();
        SettingsSaved?.Invoke(_settings);
        Close();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
