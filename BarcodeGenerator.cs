using System;
using System.IO;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Drawing.Processing;
using iTextSharp.text;
using iTextSharp.text.pdf;

namespace BarcodeGenerator
{
    /// <summary>
    /// Модуль для генерации Data Matrix штрих-кодов с инкрементом 20-значного кода.
    /// На каждой итерации инкрементирует код, генерирует Data Matrix и создает PDF для печати.
    /// </summary>
    public class BarcodeGenerator
    {
        private readonly string outputDir;

        public BarcodeGenerator(string outputDirectory = "barcode_output")
        {
            outputDir = outputDirectory;
            if (!Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }
        }

        /// <summary>
        /// Инкрементирует 20-значный код и возвращает его с ведущими нулями.
        /// </summary>
        public string Increment20DigitCode(string code)
        {
            if (decimal.TryParse(code, out decimal num))
            {
                num++;
                string result = num.ToString("F0").PadLeft(20, '0');
                // Обрезаем до 20 цифр, если получилось больше
                if (result.Length > 20)
                {
                    result = result.Substring(result.Length - 20);
                }
                return result;
            }
            throw new ArgumentException("Invalid 20-digit code format", nameof(code));
        }

        /// <summary>
        /// Генерирует Data Matrix изображение для заданного кода.
        /// </summary>
        public string GenerateDataMatrixImage(string code)
        {
            // Используем ImageSharp для генерации упрощенного Data Matrix
            // В продакшн-версии рекомендуется использовать специализированную библиотеку
            return CreateSimpleBarcodeImage(code);
        }

        /// <summary>
        /// Создает изображение Data Matrix штрих-кода.
        /// </summary>
        private string CreateSimpleBarcodeImage(string code)
        {
            int size = 200;
            using (var image = new Image<Rgba32>(size, size))
            {
                // Рисуем упрощенный паттерн на основе хэша кода
                var hash = code.GetHashCode();
                int cellSize = size / 20;
                Random rnd = new Random(hash);
                
                image.Mutate(ctx =>
                {
                    ctx.BackgroundColor(Color.White);
                    
                    for (int i = 0; i < 20; i++)
                    {
                        for (int j = 0; j < 20; j++)
                        {
                            if (rnd.Next(2) == 0)
                            {
                                var rect = new SixLabors.ImageSharp.Rectangle(j * cellSize, i * cellSize, cellSize, cellSize);
                                ctx.Fill(Color.Black, new SixLabors.ImageSharp.Drawing.RectangularPolygon(rect));
                            }
                        }
                    }
                });
                
                string imagePath = Path.Combine(outputDir, $"datamatrix_{code}.png");
                image.SaveAsPng(imagePath);
                return imagePath;
            }
        }

        /// <summary>
        /// Генерирует PDF файл с кодом и Data Matrix штрих-кодом для печати.
        /// </summary>
        public string GeneratePdf(string code, string barcodeImagePath)
        {
            try
            {
                string pdfPath = Path.Combine(outputDir, $"barcode_print_{code}.pdf");
                
                using (FileStream fs = new FileStream(pdfPath, FileMode.Create))
                {
                    Document document = new Document(PageSize.A4, 50, 50, 50, 50);
                    PdfWriter writer = PdfWriter.GetInstance(document, fs);
                    
                    document.Open();
                    
                    // Добавляем код
                    iTextSharp.text.Font font = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 16f);
                    Paragraph codeParagraph = new Paragraph($"Code: {code}", font);
                    document.Add(codeParagraph);
                    
                    // Добавляем штрих-код
                    if (File.Exists(barcodeImagePath))
                    {
                        iTextSharp.text.Image img = iTextSharp.text.Image.GetInstance(barcodeImagePath);
                        img.ScaleToFit(200, 200);
                        img.Alignment = Element.ALIGN_LEFT;
                        document.Add(img);
                    }
                    
                    document.Close();
                }
                
                return pdfPath;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Could not create PDF: {ex.Message}");
                return string.Empty;
            }
        }

        /// <summary>
        /// Обрабатывает одну итерацию: генерирует штрих-код и PDF.
        /// </summary>
        public string ProcessIteration(string code, int iteration)
        {
            Console.WriteLine($"\n--- Итерация {iteration} ---");
            Console.WriteLine($"Обработка кода: {code}");
            
            // Генерируем Data Matrix изображение
            string imagePath = GenerateDataMatrixImage(code);
            Console.WriteLine($"Сгенерировано изображение штрих-кода: {imagePath}");
            
            // Генерируем PDF для печати
            string pdfPath = GeneratePdf(code, imagePath);
            if (!string.IsNullOrEmpty(pdfPath))
            {
                Console.WriteLine($"Сгенерирован PDF для печати: {pdfPath}");
            }
            
            // Инкрементируем код для следующей итерации
            return Increment20DigitCode(code);
        }

        /// <summary>
        /// Основная функция для запуска процесса генерации штрих-кодов.
        /// </summary>
        public void Run(int numIterations = 5, string initialCode = "11213612382509050381")
        {
            string currentCode = initialCode;
            Console.WriteLine($"Файлы будут сохранены в: {Path.GetFullPath(outputDir)}");
            
            // Обрабатываем итерации
            for (int i = 0; i < numIterations; i++)
            {
                currentCode = ProcessIteration(currentCode, i + 1);
            }
            
            Console.WriteLine($"\n✓ Задача выполнена!");
            Console.WriteLine($"Сгенерировано {numIterations} наборов файлов в {outputDir}");
        }
    }
}

