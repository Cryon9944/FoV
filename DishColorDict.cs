using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using Newtonsoft.Json;

namespace CVI
{
    public class DishColorDict : Dictionary<string, Color>
    {
        private readonly string _jsonFilePath;

        public DishColorDict(string jsonFilePath) : base(StringComparer.OrdinalIgnoreCase)
        {
            _jsonFilePath = jsonFilePath ?? throw new ArgumentNullException(nameof(jsonFilePath));

            if (File.Exists(_jsonFilePath))
            {
                LoadFromJson();
            }
            else
            {
                throw new FileNotFoundException($"нет файла {_jsonFilePath}");
            }
        }

        private void LoadFromJson()
        {
            try
            {
                string jsonContent = File.ReadAllText(_jsonFilePath);
                var hexColors = JsonConvert.DeserializeObject<Dictionary<string, string>>(jsonContent);

                base.Clear();

                foreach (var pair in hexColors)
                {
                    base.Add(pair.Key, HexToColor(pair.Value));
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка загрузки из файла {_jsonFilePath}: {ex.Message}", ex);
            }
        }
        private Color HexToColor(string hexColor)
        {
            hexColor = hexColor.TrimStart('#');

            if (hexColor.Length == 6)
            {
                byte r = Convert.ToByte(hexColor.Substring(0, 2), 16);
                byte g = Convert.ToByte(hexColor.Substring(2, 2), 16);
                byte b = Convert.ToByte(hexColor.Substring(4, 2), 16);

                return Color.FromArgb(r, g, b);
            }

            throw new ArgumentException($"Неверный формат hex цвета: {hexColor}");
        }
    }
}
